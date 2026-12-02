using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using static Tehom.GameCore.ContentLoader;

namespace Tehom.GameCore;

public static class Records
{
    public const int MaxRecordBytes = 8 * 1024 * 1024;
    public static CombatRecord Parse(string json)
    {
        Require(Encoding.UTF8.GetByteCount(json) <= MaxRecordBytes, "record", $"input exceeds {MaxRecordBytes} byte limit");
        return Parse(JsonNode.Parse(json) ?? throw new FormatException("Expected record"));
    }
    public static CombatRecord Parse(JsonNode json)
    {
        Validation.RecordShape(json, "record");
        var r = GameJson.Read<CombatRecord>(json);
        Require(r.ContentVersion == r.Content.ContentVersion, "contentVersion", "does not match embedded content");
        Require(r.BuildRevision == "unknown" || Regex.IsMatch(r.BuildRevision, "^[0-9a-f]{7,40}$", RegexOptions.CultureInvariant), "buildRevision", "expected commit or unknown");
        StateInvariants(r.Content, r.InitialState, "initialState"); StateInvariants(r.Content, r.FinalState, "finalState");
        Require(GameJson.Equal(r.Run, r.InitialState.Run) && GameJson.Equal(r.Run, r.FinalState.Run), "run", "descriptor mismatch");
        var run = r.InitialState.Run;
        var allowance = run.Kind() == "fight" ? r.Content.FightSalveUses : r.Content.Gauntlets.Single(g => g.Id == run.S("gauntletId")).SalveUses;
        Require(r.InitialState.SalveUses <= allowance, "initialState", "Salve uses exceed content allowance");
        return r;
    }
    public static CombatRecord Create(Content content, BattleState initialState, IEnumerable<RecordedCommand> commands, BattleState finalState, string buildRevision = "unknown") =>
        Parse(GameJson.ToNode(new CombatRecord { ContentVersion = content.ContentVersion, BuildRevision = buildRevision, Content = content, Run = initialState.Run, InitialState = initialState, Commands = commands.ToList(), FinalState = finalState })!);

    public static ReplayResult Replay(CombatRecord record)
    {
        var r = Parse(GameJson.ToNode(record)!); var s = r.InitialState; var events = 0;
        for (var index = 0; index < r.Commands.Count; index++)
        {
            var step = r.Commands[index]; var result = GameCore.ApplyCommand(r.Content, s, step.Command);
            if (!result.Ok) return new(false, CommandIndex: index, Kind: "rejected-command", Message: result.Error!.Code);
            if (!GameJson.Equal(result.Events, step.Events)) return new(false, CommandIndex: index, Kind: "events", Message: "Event divergence");
            if (result.State.Revision != step.Revision) return new(false, CommandIndex: index, Kind: "revision", Message: "Revision divergence");
            s = result.State; events += result.Events.Count;
        }
        if (!GameJson.Equal(s, r.FinalState)) return new(false, CommandIndex: r.Commands.Count, Kind: "final-state", Message: "Final state divergence");
        return new(true, s, r.Commands.Count, events, s.Phase);
    }

    static void StateInvariants(Content c, BattleState s, string path)
    {
        void Check(bool condition, string why) => Require(condition, path, why);
        var envenoms = c.Actions.Where(a => a.Effect.Kind() == "envenom").Select(a => a.Effect).ToList();
        var poisonCap = envenoms.Select(e => e.N("poisonCap")).Concat(c.Forms.SelectMany(f => f.Modifiers).Where(m => m.Kind() == "poison-set").Select(m => m.N("amount"))).DefaultIfEmpty(0).Max();
        var ids = s.Party.Select(b => b.Id).ToList();
        Check(ids.Count > 0 && ids.Distinct(StringComparer.Ordinal).Count() == ids.Count && ids.SequenceEqual(GameCore.Roster.Where(ids.Contains)), "invalid party order or membership");
        Check(s.Round >= 1 && s.FightIndex < s.Run.Strings("encounters").Count && s.Run.Strings("party").SequenceEqual(ids), "invalid run position or party");
        if (s.Run.Kind() == "fight") Check(s.Run.Strings("encounters").SequenceEqual(new[] { s.Run.S("encounterId") }), "invalid fight descriptor");
        else
        {
            var g = c.Gauntlets.Find(g => g.Id == s.Run.S("gauntletId"));
            Check(g is not null && s.Run.Strings("encounters").SequenceEqual(g.Encounters) && s.Run.S("start") == g.Start, "invalid gauntlet descriptor");
        }
        foreach (var b in s.Party)
        {
            var d = c.Brood.Find(x => x.Id == b.Id);
            Check(d is not null && b.Hp <= b.MaxHp && b.MaxHp == d.MaxHp && b.RevelationCap == d.RevelationCap && b.Revelation <= b.RevelationCap && b.PendingCrossing is null, "invalid Brood pools or pending crossing");
            Check(b.Hp == 0 || (b.Transformation is not null ? b.Revelation == b.RevelationCap : b.Revelation < b.RevelationCap), "impossible Revelation/transformation invariant");
            if (b.Transformation is { } f)
            {
                Check(b.Hp > 0 && f.Id == $"{b.Id}-{f.Kind}" && c.Forms.Any(x => x.Id == f.Id), "invalid transformation");
                Check(f.UntilRound >= s.Round, "expired transformation");
                Check(f.UntilRound - s.Round < c.Forms.Single(x => x.Id == f.Id).DurationRounds, "transformation duration exceeds content bound");
            }
            if (b.Statuses.Hold is { } hold) Check(b.Id == "ugallu" && ids.Contains(hold.S("target")), "invalid Hold target");
            foreach (var status in GameCore.StatusKeys.Select(k => b.Statuses[k]).Where(x => x is not null)) Check(b.Hp > 0 && status!.N("untilRound") >= s.Round, "invalid status on dead Brood or expired status");
            foreach (var status in new[] { b.Statuses.Guard, b.Statuses.Hold }.Where(x => x is not null)) Check(status!.N("untilRound") == s.Round, "invalid round-scoped status expiry");
        }
        var encounter = c.Encounters.Find(e => e.Id == s.Run.Strings("encounters")[s.FightIndex]);
        Check(encounter is not null && s.Enemies.Select(e => e.Id).SequenceEqual(encounter.Enemies.Select((id, i) => $"{id}#{i + 1}")), "enemy instances do not match encounter");
        Check(s.Enemies.Select(e => e.Id).Distinct(StringComparer.Ordinal).Count() == s.Enemies.Count, "duplicate enemy instance");
        foreach (var e in s.Enemies)
        {
            var d = c.Enemies.Find(x => x.Id == e.DefinitionId);
            Check(d is not null && e.Id.StartsWith($"{e.DefinitionId}#", StringComparison.Ordinal) && e.Parts.Select(x => x.Id).SequenceEqual(d.Parts.Select(x => x.Id)), "unknown enemy or parts");
            Check(e.Poison <= poisonCap, "poison exceeds content cap");
            if (e.Weakened is { } w) Check(w.N("untilRound") == s.Round && envenoms.Any(effect => effect.N("weakenedReduction") == w.N("amount")), "invalid Weakened amount or expiry");
            foreach (var part in e.Parts)
            {
                var def = d!.Parts.Single(x => x.Id == part.Id);
                Check(part.Pool <= part.MaxPool && part.MaxPool == def.Pool && part.Kind == def.Kind && part.Armor == def.Armor && part.Living == def.Living && part.ShieldedBy == def.ShieldedBy, "invalid part pool or definition");
            }
        }
        bool SourcePart(string id, string part) => s.Enemies.Find(e => e.Id == id)?.Parts.Any(p => p.Id == part) == true;
        foreach (var b in s.Party) foreach (var kind in new[] { "pinned", "clamped" }) if (b.Statuses[kind] is { } restraint)
        {
            Check(SourcePart(restraint.S("enemy"), restraint.S("part")) && restraint.N("untilRound") >= s.Round, "invalid restraint source or expiry");
            var source = s.Enemies.Single(e => e.Id == restraint.S("enemy"));
            var durations = c.Enemies.Single(e => e.Id == source.DefinitionId).Intents.Where(i => i.SourcePart == restraint.S("part")).SelectMany(i => i.Riders).Where(r => r.Kind() == kind).Select(r => r.N("durationRounds"));
            Check(durations.Any(duration => restraint.N("untilRound") - s.Round < duration), "restraint duration exceeds content bound");
        }
        Check(s.Intents.Select(i => i.Id).Distinct(StringComparer.Ordinal).Count() == s.Intents.Count, "duplicate intent ID");
        foreach (var i in s.Intents)
        {
            var e = s.Enemies.Find(e => e.Id == i.Enemy);
            var d = e is null ? null : c.Enemies.Single(x => x.Id == e.DefinitionId).Intents.Find(x => x.Kind == i.Kind && x.SourcePart == i.SourcePart);
            Check(i.Id == $"r{s.Round}.{i.Enemy}.{i.Kind}" && d is not null, "invalid intent source or ID");
            Check(i.Amount == d!.Amount && i.DamageType == d.DamageType && i.Ward == d.Ward && GameJson.Equal(i.Modifiers, d.Modifiers) && GameJson.Equal(i.Riders, d.Riders), "intent differs from embedded definition");
            var t = i.Target;
            Check(d.Targeting == "all-brood" ? t.ContainsKey("allBrood") : d.Targeting == "first-other-enemy" ? t.ContainsKey("enemy") : t.ContainsKey("brood"), "intent target shape contradicts embedded targeting rule");
            Check((!t.ContainsKey("brood") || ids.Contains(t.S("brood"))) && (!t.ContainsKey("enemy") || s.Enemies.Any(x => x.Id == t.S("enemy"))), "invalid intent target");
        }
        foreach (var e in s.Enemies) foreach (var w in e.Wards)
            Check(SourcePart(w.SourceEnemy, w.SourcePart) && s.Intents.Any(i => i.Id == w.Intent && i.Enemy == w.SourceEnemy && i.SourcePart == w.SourcePart && i.Kind == "inscribe" && i.Status is "pending" or "resolved" && i.Target.ContainsKey("enemy") && i.Target.S("enemy") == e.Id && i.Ward == w.Amount) && w.UntilRound == s.Round, "invalid Ward source");
        Check(s.Ledger.Select(l => l.Enemy).SequenceEqual(s.Enemies.Where(e => e.DefinitionId == "celestial-guard").Select(e => e.Id)), "invalid ledger enemies");
        foreach (var l in s.Ledger)
        {
            var removedPools = s.Enemies.Single(e => e.Id == l.Enemy).Parts.Sum(p => p.MaxPool - p.Pool);
            Check(l.Current.Values.Concat(l.Previous.Values).Sum() <= removedPools, "ledger exceeds removed pools");
        }
        if (s.Carried.Count > 0)
        {
            Check(s.Carried.Select(b => b.Id).SequenceEqual(ids), "invalid carried party");
            foreach (var b in s.Carried)
            {
                var d = c.Brood.Single(d => d.Id == b.Id);
                Check(b.Hp <= d.MaxHp && b.Revelation <= d.RevelationCap && (b.Hp == 0 || b.Revelation < d.RevelationCap), "invalid carried pools");
            }
        }
        var expectedPhase = !s.Party.Any(b => b.Hp > 0) ? "defeat" : s.Enemies.Any(GameCore.Alive) ? "player" : s.Run.Kind() == "gauntlet" && s.FightIndex + 1 < s.Run.Strings("encounters").Count ? "between-fights" : "victory";
        Check(s.Phase == expectedPhase, "impossible phase/outcome");
        if (s.Phase is "between-fights" or "victory") Check(s.Party.All(b => b.Transformation is null) && GameJson.Equal(s.Carried, s.Party.Select(b => new CarriedBrood(b.Id, b.Hp, b.Revelation)).ToList()), "invalid victory reset or carried state");
        else if (s.FightIndex > 0) Check(s.Carried.Count == s.Party.Count, "missing carried state");
    }
}
