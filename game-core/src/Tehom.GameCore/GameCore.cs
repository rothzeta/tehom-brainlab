using System.Text.Json.Nodes;

namespace Tehom.GameCore;

/// <summary>Deterministic combat rules. No rendering, I/O, clock or random dependencies.</summary>
public static partial class GameCore
{
    internal static readonly string[] Roster = ["ugallu", "girtablilu", "anzu"];
    internal static readonly string[] StatusKeys = ["guard", "hold", "pinned", "clamped"];
    public static IReadOnlyList<string> RejectionCodes { get; } = Array.AsReadOnly(new[] { "invalid-command", "stale-revision", "wrong-phase", "unknown-actor", "actor-dead", "already-acted", "unknown-action", "action-unavailable", "no-item-uses", "illegal-target", "limit-reached" });
    static Dictionary<string, long> EmptyLedger() => Roster.ToDictionary(id => id, _ => 0L, StringComparer.Ordinal);
    internal static PartState Body(EnemyState e) => e.Parts.Single(p => p.Kind == "body");
    internal static bool Alive(EnemyState e) => Body(e).Pool > 0;
    static PartState? PartOf(EnemyState e, string id) => e.Parts.Find(p => p.Id == id);
    static IEnumerable<JsonObject> Modifiers(Content c, BroodState b) => c.Forms.Find(f => f.Id == b.Transformation?.Id)?.Modifiers ?? [];
    static JsonObject? Modifier(Content c, BroodState b, string kind) => Modifiers(c, b).FirstOrDefault(m => m.Kind() == kind);
    static JsonObject? HoldEffect(Content c) => c.Actions.Find(a => a.Effect.Kind() == "hold")?.Effect;
    static void Emit<T>(List<JsonObject> events, T value) => events.Add(GameJson.Object(value));
    static void Removed(List<JsonObject> events, JsonObject target, string status, string reason) => Emit(events, new { kind = "status-removed", target, status, reason });
    static void Applied(List<JsonObject> events, JsonObject target, string status, long amount, long? untilRound, JsonObject? source = null) => Emit(events, new { kind = "status-applied", target, status, amount, untilRound, source });
    static JsonObject BlankDamage(long raw, string damageType) => GameJson.Object(new { raw, damageType, armor = 0, ward = 0, weakened = 0, rupture = 0, guard = 0, hold = 0, applied = 0 });

    static JsonObject ChooseTarget(BattleState s, EnemyState e, IntentDefinition d)
    {
        var living = s.Party.Where(b => b.Hp > 0).ToList();
        BroodState HighestHp() => living.MaxBy(b => b.Hp)!;
        BroodState LowestHp() => living.MinBy(b => b.Hp)!;
        switch (d.Targeting)
        {
            case "all-brood": return GameJson.Object(new { allBrood = true });
            case "first-other-enemy": return Commands.Enemy(s.Enemies.Find(x => x.Id != e.Id && Alive(x))?.Id ?? e.Id);
            case "lowest-hp": return Commands.Brood(LowestHp().Id);
            case "highest-revelation-untransformed": return Commands.Brood(living.Where(b => b.Transformation is null).MaxBy(b => b.Revelation)?.Id ?? LowestHp().Id);
            case "highest-revelation-then-lowest-hp": return Commands.Brood(living.Aggregate((a, b) => b.Revelation > a.Revelation || b.Revelation == a.Revelation && b.Hp < a.Hp ? b : a).Id);
            case "clamped-else-highest-hp": return Commands.Brood((living.Find(b => b.Statuses.Clamped is not null) ?? HighestHp()).Id);
            case "ledger-then-highest-hp":
                var previous = s.Ledger.Find(l => l.Enemy == e.Id)?.Previous ?? EmptyLedger();
                return Commands.Brood(living.Aggregate((a, b) => previous[b.Id] > previous[a.Id] || previous[b.Id] == previous[a.Id] && b.Hp > a.Hp ? b : a).Id);
            default: throw new InvalidOperationException("Unknown targeting rule");
        }
    }
    static void Declare(Content c, BattleState s, List<JsonObject> events)
    {
        s.Intents = [];
        Emit(events, new { kind = "round-started", round = s.Round });
        foreach (var e in s.Enemies.Where(Alive)) foreach (var d in c.Enemies.Single(x => x.Id == e.DefinitionId).Intents)
        {
            var schedule = d.Schedule;
            if (PartOf(e, d.SourcePart)?.Pool is not > 0 || schedule.Kind() == "modulo" && (s.Round % schedule.N("divisor") == schedule.N("remainder")) != schedule.B("matches")) continue;
            var intent = new DeclaredIntent { Id = $"r{s.Round}.{e.Id}.{d.Kind}", Enemy = e.Id, SourcePart = d.SourcePart, Kind = d.Kind,
                Target = ChooseTarget(s, e, d), DamageType = d.DamageType, Amount = d.Amount, Modifiers = GameJson.Clone(d.Modifiers), Riders = GameJson.Clone(d.Riders), Ward = d.Ward };
            s.Intents.Add(intent);
            Emit(events, new { kind = "intent-declared", intent });
            if (d.Kind == "inscribe" && intent.Target.ContainsKey("enemy"))
            {
                var target = s.Enemies.Single(x => x.Id == intent.Target.S("enemy"));
                target.Wards.Add(new Ward { SourceEnemy = e.Id, SourcePart = d.SourcePart, Intent = intent.Id, Amount = d.Ward, UntilRound = s.Round });
                Applied(events, Commands.Enemy(target.Id), "ward", d.Ward, s.Round, Commands.Part(e.Id, d.SourcePart));
            }
        }
    }
    static BattleState BuildFight(Content c, JsonObject run, int fightIndex, long revision, long salveUses, List<CarriedBrood>? carry = null, List<JsonObject>? events = null)
    {
        carry ??= []; events ??= [];
        var ids = run.Strings("party");
        if (ids.Count is < 1 or > 3 || ids.Distinct(StringComparer.Ordinal).Count() != ids.Count || ids.Any(id => !c.Brood.Any(b => b.Id == id))) throw new ArgumentException("Invalid party");
        var start = c.Starts.Find(x => x.Id == run.S("start"));
        var encounter = c.Encounters.Find(x => x.Id == run.Strings("encounters")[fightIndex]);
        if (start is null || encounter is null) throw new ArgumentException("Unknown encounter or start");
        var party = Roster.Where(ids.Contains).Select(id =>
        {
            var d = c.Brood.Single(b => b.Id == id); var carried = carry.Find(b => b.Id == id);
            return new BroodState { Id = id, Hp = carried?.Hp ?? (start.Kind == "half-hp" ? (d.MaxHp + 1) / 2 : d.MaxHp), MaxHp = d.MaxHp,
                Revelation = carried?.Revelation ?? (start.Kind == "below-cap" ? Math.Max(0, d.RevelationCap - start.RevelationGap) : 0), RevelationCap = d.RevelationCap };
        }).ToList();
        var enemies = encounter.Enemies.Select((id, i) => new EnemyState { Id = $"{id}#{i + 1}", DefinitionId = id,
            Parts = c.Enemies.Single(e => e.Id == id).Parts.Select(p => new PartState { Id = p.Id, Kind = p.Kind, Pool = p.Pool, MaxPool = p.Pool, Armor = p.Armor, Living = p.Living, ShieldedBy = p.ShieldedBy }).ToList() }).ToList();
        var descriptor = (JsonObject)run.DeepClone(); descriptor["party"] = GameJson.ToNode(party.Select(b => b.Id).ToList());
        var s = new BattleState { Round = 1, Revision = revision, Party = party, Enemies = enemies, SalveUses = salveUses,
            Ledger = enemies.Where(e => e.DefinitionId == "celestial-guard").Select(e => new LedgerEntry { Enemy = e.Id, Current = EmptyLedger(), Previous = EmptyLedger() }).ToList(),
            Run = descriptor, FightIndex = fightIndex, Carried = GameJson.Clone(carry) };
        Declare(c, s, events); return s;
    }
    public static BattleState CreateFight(Content c, FightOptions options) => BuildFight(c, GameJson.Object(new { kind = "fight", encounterId = options.EncounterId, party = options.Party, start = options.Start, encounters = new[] { options.EncounterId } }), 0, 0, c.FightSalveUses);
    public static BattleState CreateGauntlet(Content c, GauntletOptions options)
    {
        var g = c.Gauntlets.Find(g => g.Id == "gauntlet-v1") ?? throw new ArgumentException("Missing gauntlet-v1");
        return BuildFight(c, GameJson.Object(new { kind = "gauntlet", gauntletId = g.Id, encounters = g.Encounters, party = options.Party, start = g.Start }), 0, 0, g.SalveUses);
    }
    public static JsonObject? ParseCommand(JsonNode? value)
    {
        if (value is not JsonObject v || !Validation.IsInteger(v["expectedRevision"])) return null;
        if (v["kind"] is not JsonValue k || !k.TryGetValue<string>(out var kind)) return null;
        if (kind is "endPhase" or "continue") return v.Count == 2 ? (JsonObject)v.DeepClone() : null;
        if (kind != "act" || v.Count != 5 || !v.ContainsKey("target") || !IsText(v["actor"]) || !IsText(v["action"])) return null;
        if (v["target"] is not null)
        {
            if (v["target"] is not JsonObject t) return null;
            if (!(t.Count == 1 && t.All(x => x.Key is "enemy" or "intent" or "brood" && IsText(x.Value))) && !(t.Count == 2 && IsText(t["enemy"]) && IsText(t["part"]))) return null;
        }
        return (JsonObject)v.DeepClone();
    }
    static bool IsText(JsonNode? node) => node is JsonValue j && j.TryGetValue<string>(out _);
    static bool ValidTarget(Content c, BattleState s, BroodState b, ActionDefinition a, JsonObject? t)
    {
        if (a.Target == "none") return t is null;
        if (t is null) return false;
        if (a.Target == "brood")
        {
            if (!t.ContainsKey("brood")) return false;
            var recipient = s.Party.Find(x => x.Id == t.S("brood"));
            return recipient is not null && recipient.Hp > 0 && (a.Effect.Kind() == "heal" ? recipient.Hp < recipient.MaxHp : recipient.Statuses.Pinned is null);
        }
        if (a.Target == "intent")
        {
            if (!t.ContainsKey("intent")) return false;
            var i = s.Intents.Find(x => x.Id == t.S("intent")); var enemy = s.Enemies.Find(x => x.Id == i?.Enemy);
            return i is not null && i.Status == "pending" && enemy is not null && Alive(enemy) && PartOf(enemy, i.SourcePart)?.Pool > 0 && (PartOf(enemy, i.SourcePart)!.Kind == "component" || Modifier(c, b, "revoke-any-source") is not null);
        }
        if (!t.ContainsKey("enemy")) return false;
        var e = s.Enemies.Find(x => x.Id == t.S("enemy"));
        if (e is null || !Alive(e)) return false;
        if (a.Target == "poisoned-enemy") return !t.ContainsKey("part") && e.Poison > 0;
        if (!t.ContainsKey("part")) return false;
        var p = PartOf(e, t.S("part"));
        return p is not null && p.Pool > 0 && (p.ShieldedBy is null || PartOf(e, p.ShieldedBy)?.Pool is not > 0) && (a.Target != "component" || p.Kind == "component");
    }
    static string? Rejection(Content c, BattleState s, JsonObject cmd)
    {
        if (cmd.N("expectedRevision") != s.Revision) return "stale-revision";
        if (s.Phase != (cmd.Kind() == "continue" ? "between-fights" : "player")) return "wrong-phase";
        if (cmd.Kind() != "act") return null;
        var b = s.Party.Find(b => b.Id == cmd.S("actor"));
        if (b is null) return "unknown-actor";
        if (b.Hp <= 0) return "actor-dead";
        if (b.Acted) return "already-acted";
        var a = c.Actions.Find(a => a.Id == cmd.S("action"));
        if (a is null) return "unknown-action";
        if (!c.Brood.Single(x => x.Id == b.Id).Actions.Contains(a.Id) || Modifiers(c, b).Any(m => m.Kind() == "block-actions" && m.Strings("actions").Contains(a.Id)) || b.Statuses.Pinned is not null && a.Effect.Kind() is "hold" or "guard") return "action-unavailable";
        if (a.Effect.Kind() == "heal" && s.SalveUses <= 0) return "no-item-uses";
        return ValidTarget(c, s, b, a, cmd["target"] as JsonObject) ? null : "illegal-target";
    }
    public static CommandResult ApplyCommand(Content c, BattleState state, JsonNode? value)
    {
        var parsed = ParseCommand(value);
        var code = parsed is null ? "invalid-command" : Rejection(c, state, parsed);
        if (code is not null) return new(false, state, [], new(code));
        var cmd = parsed!;
        var s = GameJson.Clone(state); var events = new List<JsonObject>(); s.Revision++;
        if (cmd.Kind() == "act") Act(c, s, cmd, events);
        else if (cmd.Kind() == "continue")
        {
            Emit(events, new { kind = "fight-continued", encounterId = s.Run.Strings("encounters")[s.FightIndex + 1], fightIndex = s.FightIndex + 1 });
            s = BuildFight(c, s.Run, s.FightIndex + 1, s.Revision, s.SalveUses, s.Carried, events);
        }
        else
        {
            foreach (var b in s.Party.Where(b => b.Hp > 0)) b.Acted = true;
            foreach (var i in s.Intents) { ResolveIntent(c, s, i, events); if (s.Phase != "player") break; }
            if (s.Phase == "player") EndRound(c, s, events);
        }
        var expiryExceeded = events.Any(e => e.Kind() == "transformation-started" ? e["transformation"]!.N("untilRound") > int.MaxValue : e.Kind() == "status-applied" && e["untilRound"] is not null && e.N("untilRound") > int.MaxValue);
        if (s.Revision > int.MaxValue || s.Round > int.MaxValue || expiryExceeded) return new(false, state, [], new("limit-reached"));
        return new(true, s, events);
    }
    public static List<LegalAction> LegalActions(Content c, BattleState s)
    {
        var headroom = int.MaxValue - s.Round;
        var nearLimit = s.Revision >= int.MaxValue || headroom < 1 || c.Forms.Any(f => f.DurationRounds - 1 > headroom) || c.Enemies.Any(e => e.Intents.Any(i => i.Riders.Any(r => r.Kind() != "revelation" && r.N("durationRounds") - 1 > headroom)));
        var candidates = new List<JsonObject> { Commands.EndPhase(s.Revision), Commands.Continue(s.Revision) };
        var targets = new List<JsonObject?> { null };
        targets.AddRange(s.Party.Select(b => Commands.Brood(b.Id))); targets.AddRange(s.Intents.Select(i => Commands.Intent(i.Id)));
        foreach (var e in s.Enemies) { targets.Add(Commands.Enemy(e.Id)); targets.AddRange(e.Parts.Select(p => Commands.Part(e.Id, p.Id))); }
        foreach (var b in s.Party) foreach (var a in c.Actions) foreach (var t in targets) candidates.Add(Commands.Act(s.Revision, b.Id, a.Id, t));
        return candidates.Where(cmd => Rejection(c, s, cmd) is null && (!nearLimit || ApplyCommand(c, s, cmd).Ok))
            .Select(cmd => new LegalAction(cmd, cmd.Kind() == "act" ? c.Actions.Single(a => a.Id == cmd.S("action")).Name : cmd.Kind())).ToList();
    }
    public static Preview PreviewCommand(Content c, BattleState live, JsonNode? command)
    {
        var result = ApplyCommand(c, GameJson.Clone(live), command); var state = result.State;
        var deltas = new StateDelta(state.Party.Select(b => new BroodDelta(b.Id, b.Hp - live.Party.Single(x => x.Id == b.Id).Hp, b.Revelation - live.Party.Single(x => x.Id == b.Id).Revelation)).ToList(),
            state.Enemies.SelectMany(e => e.Parts.Select(p => new PartDelta(Commands.Part(e.Id, p.Id), p.Pool - (live.Enemies.Find(x => x.Id == e.Id)?.Parts.Find(x => x.Id == p.Id)?.Pool ?? p.Pool)))).ToList(), state.SalveUses - live.SalveUses);
        var endsPhase = command is JsonObject o && o["kind"] is JsonValue j && j.TryGetValue<string>(out var k) && k == "endPhase";
        return new(result, state, result.Events, deltas, state.Phase == "player" && !endsPhase ? ApplyCommand(c, state, Commands.EndPhase(state.Revision)) : null);
    }
}
