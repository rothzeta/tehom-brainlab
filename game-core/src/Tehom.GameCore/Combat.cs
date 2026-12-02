using System.Text.Json.Nodes;

namespace Tehom.GameCore;

public static partial class GameCore
{
    static void EndForm(BroodState b, string reason, List<JsonObject> events)
    {
        if (b.Transformation is null) return;
        var form = b.Transformation.Id; b.Transformation = null;
        if (reason != "death") b.Revelation = b.RevelationCap / 2;
        Emit(events, new { kind = "transformation-ended", brood = b.Id, form, reason, revelation = b.Revelation });
    }
    static void BroodDeath(BroodState b, List<JsonObject> events)
    {
        Emit(events, new { kind = "brood-died", brood = b.Id });
        foreach (var key in StatusKeys) if (b.Statuses[key] is not null)
        {
            b.Statuses[key] = null; Removed(events, Commands.Brood(b.Id), key, "brood-died");
        }
        b.PendingCrossing = null; EndForm(b, "death", events);
    }
    static void LoseHp(BroodState b, JsonObject damage, JsonObject source, List<JsonObject> events)
    {
        var applied = Math.Min(b.Hp, Math.Max(0, damage.N("raw") - damage.N("weakened") + damage.N("rupture") - damage.N("guard") - damage.N("hold")));
        damage["applied"] = applied; b.Hp -= applied;
        Emit(events, new { kind = "brood-damaged", brood = b.Id, source, damage, remaining = b.Hp });
        if (b.Hp == 0) BroodDeath(b, events);
    }
    static void Gain(BroodState b, long n, JsonObject source, List<JsonObject> events)
    {
        if (n == 0) return;
        if (b.Transformation is not null)
        {
            var actual = Math.Min(b.Hp, n); b.Hp -= actual;
            Emit(events, new { kind = "revelation-burned", brood = b.Id, amount = n, applied = actual, remainingHp = b.Hp, source });
            if (b.Hp == 0) BroodDeath(b, events);
        }
        else
        {
            var before = b.Revelation; b.Revelation = Math.Min(b.RevelationCap, before + n);
            Emit(events, new { kind = "revelation-gained", brood = b.Id, amount = b.Revelation - before, revelation = b.Revelation, source });
            if (before < b.RevelationCap && b.Revelation == b.RevelationCap) b.PendingCrossing = source.Kind() == "action" ? "rapture" : "rupture";
        }
    }
    static void StartForms(Content c, BattleState s, List<JsonObject> events)
    {
        foreach (var b in s.Party)
        {
            if (b.PendingCrossing is not null && b.Hp > 0)
            {
                var f = c.Forms.Single(f => f.Brood == b.Id && f.Kind == b.PendingCrossing);
                b.Transformation = new Transformation { Id = f.Id, Kind = f.Kind, UntilRound = s.Round + f.DurationRounds - 1 };
                Emit(events, new { kind = "transformation-started", brood = b.Id, transformation = b.Transformation });
            }
            b.PendingCrossing = null;
        }
    }
    static bool Outcome(BattleState s, List<JsonObject> events)
    {
        var result = s.Party.All(b => b.Hp == 0) ? "defeat" : s.Enemies.All(e => !Alive(e)) ? "victory" : null;
        if (result is null) return false;
        if (result == "victory")
        {
            foreach (var b in s.Party) EndForm(b, "victory", events);
            s.Carried = s.Party.Select(b => new CarriedBrood(b.Id, b.Hp, b.Revelation)).ToList();
        }
        s.Phase = result == "victory" && s.Run.Kind() == "gauntlet" && s.FightIndex + 1 < s.Run.Strings("encounters").Count ? "between-fights" : result;
        Emit(events, new { kind = "combat-ended", outcome = result, fightIndex = s.FightIndex }); return true;
    }
    static void Cancel(DeclaredIntent i, string reason, List<JsonObject> events)
    {
        if (i.Status != "pending") return;
        i.Status = reason == "revoked" ? "revoked" : "cancelled"; i.CancellationReason = reason;
        Emit(events, new { kind = "intent-cancelled", intent = i.Id, reason });
    }
    static void RemoveWards(BattleState s, Func<Ward, EnemyState, bool> predicate, string reason, List<JsonObject> events)
    {
        foreach (var e in s.Enemies)
        {
            var before = e.Wards.Count; e.Wards = e.Wards.Where(w => !predicate(w, e)).ToList();
            if (before > 0 && e.Wards.Count == 0) Removed(events, Commands.Enemy(e.Id), "ward", reason);
        }
    }
    static void Destroy(BattleState s, EnemyState e, PartState p, List<JsonObject> events)
    {
        Emit(events, new { kind = "part-destroyed", target = Commands.Part(e.Id, p.Id) });
        var died = p.Kind == "body";
        if (died) Emit(events, new { kind = "enemy-died", enemy = e.Id });
        foreach (var i in s.Intents.Where(i => i.Enemy == e.Id && (died || i.SourcePart == p.Id))) Cancel(i, died ? "enemy-died" : "source-destroyed", events);
        var reason = died ? "enemy-died" : "source-destroyed";
        RemoveWards(s, (w, recipient) => w.SourceEnemy == e.Id && (died || w.SourcePart == p.Id) || died && recipient.Id == e.Id, reason, events);
        foreach (var b in s.Party) foreach (var key in new[] { "pinned", "clamped" })
        {
            var restraint = b.Statuses[key];
            if (restraint is not null && restraint.S("enemy") == e.Id && (died || restraint.S("part") == p.Id))
            { b.Statuses[key] = null; Removed(events, Commands.Brood(b.Id), key, reason); }
        }
        if (died)
        {
            if (e.Poison > 0) { e.Poison = 0; Removed(events, Commands.Enemy(e.Id), "poison", "enemy-died"); }
            if (e.Weakened is not null) { e.Weakened = null; Removed(events, Commands.Enemy(e.Id), "weakened", "enemy-died"); }
        }
    }
    static JsonObject HitPart(BattleState s, EnemyState e, PartState p, long raw, string type, bool ignoreArmor, JsonObject source, List<JsonObject> events)
    {
        var d = BlankDamage(raw, type);
        d["armor"] = type == "physical" && !ignoreArmor ? p.Armor : 0;
        d["ward"] = type == "poison" ? 0 : e.Wards.Select(w => w.Amount).DefaultIfEmpty(0).Max();
        var applied = Math.Min(p.Pool, Math.Max(0, Math.Max(0, raw - d.N("armor")) - d.N("ward")));
        d["applied"] = applied; p.Pool -= applied;
        Emit(events, new { kind = "part-damaged", target = Commands.Part(e.Id, p.Id), source, damage = d, remaining = p.Pool });
        if (source.Kind() is "action" or "retaliation")
        {
            var l = s.Ledger.Find(l => l.Enemy == e.Id); if (l is not null) l.Current[source.S("actor")] += applied;
        }
        if (p.Pool == 0) Destroy(s, e, p, events);
        return d;
    }
    static void Act(Content c, BattleState s, JsonObject cmd, List<JsonObject> events)
    {
        var b = s.Party.Single(b => b.Id == cmd.S("actor"));
        var a = c.Actions.Single(a => a.Id == cmd.S("action")); var effect = a.Effect;
        b.Acted = true;
        Emit(events, new { kind = "action-used", actor = b.Id, action = a.Id, target = cmd["target"] });
        var source = GameJson.Object(new { kind = "action", actor = b.Id, action = a.Id });
        var t = cmd["target"] as JsonObject;
        switch (effect.Kind())
        {
            case "damage": case "envenom":
            {
                var e = s.Enemies.Single(e => e.Id == t!.S("enemy")); var p = PartOf(e, t!.S("part"))!;
                var raw = effect.Kind() == "damage" && p.Kind == "component" ? effect.N("componentAmount") : effect.N("amount");
                var ignore = effect.Kind() == "damage" && p.Kind == "component" && effect.B("ignoreComponentArmor");
                foreach (var m in Modifiers(c, b))
                {
                    if (m.Kind() == "attack-bonus" && m.Strings("actions").Contains(a.Id)) { raw += m.N("amount"); ignore |= m.B("ignoreArmor"); }
                    if (m.Kind() == "bolt-amount" && a.Id == "stolen-bolt") raw = m.N("amount");
                }
                HitPart(s, e, p, raw, effect.Kind() == "damage" ? effect.S("damageType") : "physical", ignore, source, events);
                if (effect.Kind() == "envenom" && p.Living && Alive(e))
                {
                    e.Poison = Modifier(c, b, "poison-set")?.N("amount") ?? Math.Min(effect.N("poisonCap"), e.Poison + effect.N("poisonGain"));
                    Applied(events, Commands.Enemy(e.Id), "poison", e.Poison, null);
                    e.Weakened = GameJson.Object(new { amount = effect.N("weakenedReduction"), untilRound = s.Round });
                    Applied(events, Commands.Enemy(e.Id), "weakened", effect.N("weakenedReduction"), s.Round);
                }
                break;
            }
            case "rupture-venom":
            {
                var e = s.Enemies.Single(e => e.Id == t!.S("enemy"));
                var raw = e.Poison * (Modifier(c, b, "venom-multiplier")?.N("amount") ?? effect.N("multiplier"));
                HitPart(s, e, Body(e), raw, "poison", true, source, events);
                if (e.Poison > 0) { e.Poison = 0; Removed(events, Commands.Enemy(e.Id), "poison", "consumed"); }
                break;
            }
            case "revoke":
            {
                var i = s.Intents.Single(i => i.Id == t!.S("intent")); Cancel(i, "revoked", events);
                RemoveWards(s, (w, _) => w.Intent == i.Id, "revoked", events); break;
            }
            case "guard": b.Statuses.Guard = GameJson.Object(new { untilRound = s.Round }); Applied(events, Commands.Brood(b.Id), "guard", 0, s.Round); break;
            case "hold": b.Statuses.Hold = GameJson.Object(new { target = t!.S("brood"), untilRound = s.Round }); Applied(events, Commands.Brood(b.Id), "hold", effect.N("physicalReduction"), s.Round); break;
            case "heal":
            {
                var recipient = s.Party.Single(x => x.Id == t!.S("brood"));
                var amount = Math.Min(effect.N("amount"), recipient.MaxHp - recipient.Hp); recipient.Hp += amount; s.SalveUses--;
                Emit(events, new { kind = "brood-healed", brood = recipient.Id, actor = b.Id, amount, remaining = recipient.Hp });
                Emit(events, new { kind = "item-used", actor = b.Id, item = "salve", target = recipient.Id, usesRemaining = s.SalveUses }); break;
            }
        }
        Gain(b, a.RevelationCost, GameJson.Object(new { kind = "action", action = a.Id }), events);
        StartForms(c, s, events); Outcome(s, events);
    }
    static void ResolveIntent(Content c, BattleState s, DeclaredIntent i, List<JsonObject> events)
    {
        var e = s.Enemies.Single(e => e.Id == i.Enemy); var p = PartOf(e, i.SourcePart)!;
        string? reason = null;
        if (i.Status != "pending") reason = i.Status == "revoked" ? "revoked" : "cancelled";
        else if (!Alive(e)) reason = "enemy-died";
        else if (p.Pool == 0) reason = "source-destroyed";
        else if (i.Target.ContainsKey("brood") && !s.Party.Any(b => b.Id == i.Target.S("brood") && b.Hp > 0)) reason = "target-dead";
        else if (i.Target.ContainsKey("enemy") && !s.Enemies.Any(x => x.Id == i.Target.S("enemy") && Alive(x))) reason = "target-dead";
        if (reason is not null)
        {
            if (i.Status == "pending") i.Status = "skipped";
            Emit(events, new { kind = "intent-skipped", intent = i.Id, reason }); return;
        }
        if (i.Target.ContainsKey("enemy")) { i.Status = "resolved"; Emit(events, new { kind = "intent-resolved", intent = i.Id }); return; }
        var holder = s.Party.Find(b => b.Id == "ugallu" && b.Hp > 0 && b.Statuses.Hold is not null);
        List<BroodState> recipients;
        if (i.Target.ContainsKey("allBrood")) recipients = s.Party.Where(b => b.Hp > 0).ToList();
        else
        {
            var declared = s.Party.Single(b => b.Id == i.Target.S("brood"));
            var redirected = holder is not null && holder != declared && holder.Statuses.Hold!.S("target") == declared.Id;
            if (redirected) Emit(events, new { kind = "intent-redirected", intent = i.Id, from = declared.Id, to = holder!.Id });
            recipients = [redirected ? holder! : declared];
        }
        var retaliate = false;
        foreach (var b in recipients)
        {
            var d = BlankDamage(i.Amount, i.DamageType);
            foreach (var m in i.Modifiers) if (m.Kind() == "part-intact-bonus" ? PartOf(e, m.S("part"))?.Pool > 0 : b.Statuses.Clamped is not null) d["raw"] = d.N("raw") + m.N("amount");
            d["weakened"] = i.DamageType == "physical" ? e.Weakened?.N("amount") ?? 0 : 0;
            d["rupture"] = Modifier(c, b, "incoming-bonus")?.N("amount") ?? 0;
            var before = Math.Max(0, d.N("raw") - d.N("weakened") + d.N("rupture")); var hold = HoldEffect(c);
            if (b.Statuses.Guard is not null) d["guard"] = before / 2;
            else if (b.Statuses.Hold is not null && i.DamageType == "physical" && hold is not null) d["hold"] = Math.Min(before, hold.N("physicalReduction"));
            LoseHp(b, d, GameJson.Object(new { kind = "intent", intent = i.Id }), events);
            if (b == holder && b.Hp > 0 && d.N("applied") > 0) retaliate = true;
            if (i.Kind == "saw" && b.Statuses.Clamped is not null) { b.Statuses.Clamped = null; Removed(events, Commands.Brood(b.Id), "clamped", "consumed"); }
        }
        // All damage precedes riders. Status riders precede Revelation gains.
        foreach (var b in recipients.Where(b => b.Hp > 0))
        {
            foreach (var r in i.Riders.Where(r => r.Kind() != "revelation"))
            {
                var untilRound = s.Round + r.N("durationRounds") - 1;
                b.Statuses[r.Kind()] = GameJson.Object(new { enemy = e.Id, part = p.Id, untilRound });
                Applied(events, Commands.Brood(b.Id), r.Kind(), 0, untilRound, Commands.Part(e.Id, p.Id));
            }
            foreach (var r in i.Riders.Where(r => r.Kind() == "revelation")) Gain(b, r.N("amount"), GameJson.Object(new { kind = "intent", intent = i.Id }), events);
        }
        i.Status = "resolved"; Emit(events, new { kind = "intent-resolved", intent = i.Id });
        var holdEffect = HoldEffect(c);
        if (retaliate && holder is not null && holder.Hp > 0 && holder.Statuses.Hold is not null && Alive(e) && p.Pool > 0 && holdEffect is not null)
        {
            var damage = HitPart(s, e, p, holdEffect.N("retaliation"), "physical", false, GameJson.Object(new { kind = "retaliation", actor = holder.Id, intent = i.Id }), events);
            Emit(events, new { kind = "retaliated", actor = holder.Id, intent = i.Id, target = Commands.Part(e.Id, p.Id), damage });
        }
        StartForms(c, s, events); Outcome(s, events);
    }
    static void EndRound(Content c, BattleState s, List<JsonObject> events)
    {
        // Poison and form HP loss are one unit: simultaneous defeat wins ties.
        foreach (var e in s.Enemies.Where(Alive).ToList()) if (e.Poison > 0)
        {
            var amount = e.Poison; var remainingPoison = Math.Max(0, amount - 1); e.Poison = remainingPoison;
            Emit(events, new { kind = "poison-ticked", enemy = e.Id, amount, remainingPoison });
            HitPart(s, e, Body(e), amount, "poison", true, GameJson.Object(new { kind = "poison", enemy = e.Id }), events);
            if (remainingPoison == 0 && Alive(e)) Removed(events, Commands.Enemy(e.Id), "poison", "expired");
        }
        foreach (var b in s.Party.Where(b => b.Hp > 0).ToList())
        {
            var loss = Modifier(c, b, "round-hp-loss");
            if (loss is not null && b.Transformation is not null) LoseHp(b, BlankDamage(loss.N("amount"), "magical"), GameJson.Object(new { kind = "form", brood = b.Id, form = b.Transformation.Id }), events);
        }
        if (Outcome(s, events)) return;
        foreach (var b in s.Party) foreach (var key in StatusKeys) if (b.Statuses[key] is { } status && status.N("untilRound") <= s.Round)
        { b.Statuses[key] = null; Removed(events, Commands.Brood(b.Id), key, "expired"); }
        foreach (var e in s.Enemies) if (e.Weakened is not null && e.Weakened.N("untilRound") <= s.Round) { e.Weakened = null; Removed(events, Commands.Enemy(e.Id), "weakened", "expired"); }
        RemoveWards(s, (w, _) => w.UntilRound <= s.Round, "expired", events);
        foreach (var b in s.Party) if (b.Transformation is not null && b.Transformation.UntilRound <= s.Round) EndForm(b, "expired", events);
        foreach (var l in s.Ledger) { l.Previous = new(l.Current, StringComparer.Ordinal); l.Current = EmptyLedger(); }
        s.Round++; foreach (var b in s.Party) b.Acted = false; Declare(c, s, events);
    }
}
