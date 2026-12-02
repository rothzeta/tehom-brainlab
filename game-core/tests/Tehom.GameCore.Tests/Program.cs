using System.Text.Json.Nodes;
using System.Diagnostics;
using Tehom.GameCore;
using Core = Tehom.GameCore.GameCore;

// Dependency-free executable contract suite: a failure exits nonzero. The frozen
// TypeScript corpus is external evidence, never an input to the rules themselves.
var failures = 0; var passed = 0;
var root = args.Length > 0 ? Path.GetFullPath(args[0]) : FindRepository();
var prototype = Path.Combine(root, "poc-002-component-combat");
var contentPath = Path.Combine(root, "game-core/content/combat-content.v1.json");
var source = File.ReadAllText(contentPath);
var parityFiles = Directory.GetFiles(Path.Combine(prototype, "fixtures/parity"), "*.json").Order(StringComparer.Ordinal).ToArray();
var hostileFiles = Directory.GetFiles(Path.Combine(prototype, "fixtures/hostile"), "*.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToArray();
foreach (var file in parityFiles) Test("parity " + Path.GetFileName(file), () =>
{
    var record = Records.Parse(File.ReadAllText(file)); var before = GameJson.Serialize(record);
    var replay = Records.Replay(record);
    Assert(replay.Ok, $"{replay.Kind} at command {replay.CommandIndex}: {replay.Message}");
    Assert(GameJson.Serialize(record) == before, "Replay mutated its record input");
    // Also verify factory declaration/state parity independently from replay's
    // complete-state input. Every frozen initial state in this corpus is fresh.
    var run = record.InitialState.Run;
    var party = run["party"]!.AsArray().Select(x => x!.GetValue<string>()).ToArray();
    var fresh = run["kind"]!.GetValue<string>() == "fight"
        ? Core.CreateFight(record.Content, new(run["encounterId"]!.GetValue<string>(), party, run["start"]!.GetValue<string>()))
        : Core.CreateGauntlet(record.Content, new(party));
    Assert(GameJson.Equal(fresh, record.InitialState), "Factory state differs from frozen initial state");
});
foreach (var file in hostileFiles) Test("hostile " + Path.GetRelativePath(prototype, file), () =>
{
    try
    {
        var replay = Records.Replay(Records.Parse(File.ReadAllText(file)));
        Assert(!replay.Ok, "Hostile record accepted");
        Assert(Path.GetFileName(file) == "rejected-command.json" && replay.Kind == "rejected-command" && replay.Message == "stale-revision", "Malformed record reached replay rather than validation");
    }
    catch (FormatException) { }
});
Test("standalone content preserves the frozen v1 content", () => Assert(GameJson.Equal(JsonNode.Parse(source), JsonNode.Parse(File.ReadAllText(Path.Combine(prototype, "content/combat-content.v1.json")))), "Content copy drifted"));

Test("all party/encounter/start factories use configured pools and roster order", () =>
{
    var c = Fixture();
    foreach (var e in c.Encounters) foreach (var start in c.Starts) for (var mask = 1; mask < 8; mask++)
    {
        var ids = c.Brood.Where((_, i) => (mask & 1 << i) != 0).Select(b => b.Id).ToArray();
        var s = Core.CreateFight(c, new(e.Id, ids.Reverse().ToArray(), start.Id));
        Assert(s.Party.Select(b => b.Id).SequenceEqual(ids), "Roster order changed");
        foreach (var b in s.Party)
        {
            var d = c.Brood.Single(x => x.Id == b.Id);
            Assert(b.Hp == (start.Kind == "half-hp" ? (d.MaxHp + 1) / 2 : d.MaxHp), "Start HP ignored content");
            Assert(b.Revelation == (start.Kind == "below-cap" ? d.RevelationCap - start.RevelationGap : 0), "Start Revelation ignored content");
        }
        Assert(s.Enemies.Select(x => x.DefinitionId).SequenceEqual(e.Enemies), "Encounter composition changed");
    }
    Throws(() => Core.CreateFight(c, new("guard", new[] { "ugallu", "ugallu" })), "Invalid party");
    Throws(() => Core.CreateFight(c, new("guard", Array.Empty<string>())), "Invalid party");
});
Test("rejection precedence and atomic input handling", () =>
{
    var c = Fixture(); var s = Fight(c); var target = Commands.Part(s.Enemies[0].Id, "body");
    foreach (var json in new[] { "null", "{}", "[]", "{\"kind\":\"endPhase\",\"expectedRevision\":\"0\"}", "{\"kind\":\"endPhase\",\"expectedRevision\":0,\"extra\":0}", "{\"kind\":\"act\",\"expectedRevision\":0,\"actor\":\"ugallu\",\"action\":\"claw\",\"target\":9}" }) Reject(c, s, JsonNode.Parse(json), "invalid-command");
    Reject(c, s, Commands.Act(1, "missing", "missing", null), "stale-revision");
    s.Phase = "victory"; Reject(c, s, Commands.Act(0, "missing", "missing", null), "wrong-phase"); s.Phase = "player";
    Reject(c, s, Commands.Act(0, "missing", "missing", null), "unknown-actor");
    s.Party[0].Hp = 0; Reject(c, s, Commands.Act(0, "ugallu", "missing", null), "actor-dead"); s.Party[0].Hp = s.Party[0].MaxHp;
    s.Party[0].Acted = true; Reject(c, s, Commands.Act(0, "ugallu", "missing", null), "already-acted"); s.Party[0].Acted = false;
    Reject(c, s, Commands.Act(0, "ugallu", "missing", null), "unknown-action");
    Reject(c, s, Commands.Act(0, "ugallu", "talon", target), "action-unavailable");
    s.SalveUses = 0; Reject(c, s, Commands.Act(0, "ugallu", "salve", null), "no-item-uses");
    Reject(c, s, Commands.Act(0, "ugallu", "claw", Commands.Brood("unknown")), "illegal-target");
    var cmd = Commands.Act(0, "ugallu", "claw", target); var before = GameJson.Serialize(s); var commandBefore = GameJson.Serialize(cmd);
    var r = Core.ApplyCommand(c, s, cmd); Assert(r.Ok && r.State.Revision == 1, "Accepted command must increment revision once");
    Assert(GameJson.Serialize(s) == before && GameJson.Serialize(cmd) == commandBefore, "Accepted command mutated its inputs");
    Reject(c, r.State, cmd, "stale-revision");
});
Test("previews, legal actions and commits agree without input mutation", () =>
{
    var c = Fixture(); var s = Fight(c, "guard-scribe"); var before = GameJson.Serialize(s);
    foreach (var action in Core.LegalActions(c, s))
    {
        var preview = Core.PreviewCommand(c, s, action.Command); var commit = Core.ApplyCommand(c, s, action.Command);
        Assert(commit.Ok && GameJson.Equal(preview.State, commit.State) && GameJson.Equal(preview.Events, commit.Events), "Preview/commit disagreement");
        if (preview.Forecast is not null) Assert(GameJson.Equal(preview.Forecast, Core.ApplyCommand(c, commit.State, Commands.EndPhase(commit.State.Revision))), "Forecast differs from real endPhase");
        if (action.Command["kind"]!.GetValue<string>() == "endPhase") Assert(preview.Forecast is null, "endPhase must not forecast another endPhase");
    }
    Assert(GameJson.Serialize(s) == before, "Preview or legal enumeration mutated state");
});
Test("configured damage, overkill, armor and ledger track actual pool removal", () =>
{
    var c = Fixture(); var s = Fight(c); var p = s.Enemies[0].Parts.Single(p => p.Id == "weapon-arm"); p.Pool = 1;
    var r = Core.ApplyCommand(c, s, Commands.Act(0, "ugallu", "rend", Commands.Part(s.Enemies[0].Id, p.Id)));
    Assert(r.Ok && r.State.Ledger[0].Current["ugallu"] == 1, "Ledger must count actual removed pool");
    Assert(r.State.Enemies[0].Parts.Single(p => p.Kind == "body").Pool == s.Enemies[0].Parts.Single(p => p.Kind == "body").Pool, "Component overkill spilled into body");
    Assert(r.State.Intents.Single(i => i.Kind == "strike").Status == "cancelled", "Destroyed source failed to cancel intent");
    var tuned = GameJson.Clone(c); tuned.Actions.Single(a => a.Id == "claw").Effect["amount"] = 23;
    var rt = Core.ApplyCommand(tuned, s, Commands.Act(0, "ugallu", "claw", Commands.Part(s.Enemies[0].Id, "body")));
    Assert(rt.Ok && s.Enemies[0].Parts[0].Pool - rt.State.Enemies[0].Parts[0].Pool == 17, "Configured damage must subtract configured armor");
});
Test("Envenom applies poison at zero damage and real endPhase ticks then decays", () =>
{
    var c = Fixture(); var s = Fight(c); var enemy = s.Enemies[0];
    var r = Core.ApplyCommand(c, s, Commands.Act(0, "girtablilu", "envenom", Commands.Part(enemy.Id, "body")));
    Assert(r.Ok && r.State.Enemies[0].Poison == 5 && r.State.Enemies[0].Parts[0].Pool == enemy.Parts[0].Pool, "Zero-damage Envenom lost its effects");
    var ended = Core.ApplyCommand(c, r.State, Commands.EndPhase(r.State.Revision));
    Assert(ended.Ok && ended.State.Enemies[0].Poison == 4 && enemy.Parts[0].Pool - ended.State.Enemies[0].Parts[0].Pool == 5, "Poison tick/decay order changed");
});
Test("record export snapshots inputs and reports first divergence", () =>
{
    var c = Fixture(); var initial = Fight(c); var cmd = Commands.Act(0, "ugallu", "guard"); var result = Core.ApplyCommand(c, initial, cmd);
    var record = Records.Create(c, initial, new[] { new RecordedCommand(cmd, result.State.Revision, result.Events) }, result.State);
    Assert(Records.Replay(record).Ok, "Fresh export does not replay");
    var changed = GameJson.Clone(record); changed.Commands[0].Events.Clear();
    var events = Records.Replay(changed); Assert(!events.Ok && events.Kind == "events" && events.CommandIndex == 0, "Missing first event divergence");
    changed = GameJson.Clone(record); changed.Commands[0] = changed.Commands[0] with { Revision = 9 };
    var revision = Records.Replay(changed); Assert(!revision.Ok && revision.Kind == "revision" && revision.CommandIndex == 0, "Missing revision divergence");
    changed = GameJson.Clone(record); changed.FinalState.SalveUses++;
    var final = Records.Replay(changed); Assert(!final.Ok && final.Kind == "final-state" && final.CommandIndex == 1, "Missing final-state divergence");
    initial.Party[0].Hp--; result.Events.Clear(); cmd["actor"] = "missing";
    Assert(Records.Replay(record).Ok, "Export aliases caller state, command or events");
});
Test("record parser rejects oversized UTF-8 and invalid wire shapes", () =>
{
    Throws(() => Records.Parse(new string(' ', Records.MaxRecordBytes + 1)), "byte limit");
    Throws(() => Records.Parse(new string('é', Records.MaxRecordBytes / 2 + 1)), "byte limit");
    Throws(() => Records.Parse("{"), null);
    var record = JsonNode.Parse(File.ReadAllText(parityFiles[0]))!;
    record["commands"]![0]!["extra"] = true; Throws(() => Records.Parse(record), "unknown field");
    var bad = JsonNode.Parse(source)!; bad["brood"]![0]!["maxHp"] = -1; Throws(() => ContentLoader.Load(bad), "integer");
    bad = JsonNode.Parse(source)!; bad["actions"]![0]!["effect"]!["amount"] = 0.25; Throws(() => ContentLoader.Load(bad), "integer");
});
Test("derived arithmetic bounds reject overflow using exact wide arithmetic", () =>
{
    var c = Fixture();
    c.Actions.Single(a => a.Id == "rupture-venom").Effect["multiplier"] = int.MaxValue;
    Throws(() => ContentLoader.Load(GameJson.ToNode(c)!), "B2 poison");
    c = Fixture(); c.Forms[0].DurationRounds = 0; Throws(() => ContentLoader.Load(GameJson.ToNode(c)!), "B6");
    c = Fixture(); c.Brood[0].RevelationCap = 0; Throws(() => ContentLoader.Load(GameJson.ToNode(c)!), "B7");
    c = Fixture(); c.Starts.Single(x => x.Id == "primed").RevelationGap = 0; Throws(() => ContentLoader.Load(GameJson.ToNode(c)!), "B7");
});
Test("portable limits reject only actual overflowing transitions atomically", () =>
{
    var c = Fixture(); var s = Fight(c); s.Revision = int.MaxValue;
    Reject(c, s, Commands.Act(s.Revision, "ugallu", "guard"), "limit-reached");
    Assert(Core.LegalActions(c, s).Count == 0, "Legal actions advertised a revision overflow");
    s.Revision = 0; s.Round = int.MaxValue; s.Intents = [];
    Reject(c, s, Commands.EndPhase(0), "limit-reached");
    Assert(Core.ApplyCommand(c, s, Commands.Act(0, "ugallu", "guard")).Ok, "Round-scoped action at limit should remain legal");
    s.Party[0].Revelation = s.Party[0].RevelationCap - 3;
    Reject(c, s, Commands.Act(0, "ugallu", "rend", Commands.Part(s.Enemies[0].Id, "weapon-arm")), "limit-reached");
    var legal = Core.LegalActions(c, s);
    Assert(legal.All(a => Core.ApplyCommand(c, s, a.Command).Ok), "Near-limit legal action failed commit");
});
Test("JSON integer spellings retain wire parity", () =>
{
    var record = Records.Parse(File.ReadAllText(parityFiles[0]));
    var json = GameJson.Serialize(record).Replace("\"round\":1,", "\"round\":1.0,", StringComparison.Ordinal);
    Assert(Records.Replay(Records.Parse(json)).Ok, "Integral decimal JSON must remain an integer");
    var alternate = JsonNode.Parse(GameJson.Serialize(record))!;
    ChangeIntegers(alternate);
    Assert(Records.Replay(Records.Parse(alternate)).Ok, "Integral decimal spellings in commands, events and content must preserve replay parity");
    var left = JsonNode.Parse("{\"a\":1,\"b\":[2,3]}");
    Assert(GameJson.Equal(left, JsonNode.Parse("{\"b\":[2.0,3e0],\"a\":1.0}")), "Key order and numeric spelling must be irrelevant");
    Assert(!GameJson.Equal(left, JsonNode.Parse("{\"a\":1,\"b\":[3,2]}")) && !GameJson.Equal(left, JsonNode.Parse("{\"a\":\"1\",\"b\":[2,3]}")), "Array order and scalar types must remain contractual");
    var c = Fixture(); var s = Fight(c);
    Assert(Core.ApplyCommand(c, s, JsonNode.Parse("{\"kind\":\"endPhase\",\"expectedRevision\":0e0}")).Ok, "Integral exponent revision rejected");
});
Test("overflowing form expiry is rejected even when victory immediately clears it", () =>
{
    var c = Fixture(); var s = Fight(c); s.Round = int.MaxValue;
    s.Party.Single(b => b.Id == "anzu").Revelation = 16;
    s.Enemies[0].Parts.Single(p => p.Kind == "body").Pool = 1;
    Reject(c, s, Commands.Act(0, "anzu", "stolen-bolt", Commands.Part(s.Enemies[0].Id, "body")), "limit-reached");
});
Test("replay consumes complete non-factory initial snapshots", () =>
{
    var c = Fixture(); var first = Core.ApplyCommand(c, Fight(c), Commands.Act(0, "ugallu", "guard"));
    var record = Records.Create(c, first.State, Array.Empty<RecordedCommand>(), first.State);
    Assert(Records.Replay(record).Ok && record.InitialState.Revision == 1 && record.InitialState.Party[0].Acted, "Replay reconstructed initial state from defaults");
});
Test("CLI replay success and usage exit codes", () =>
{
    var result = Cli("replay", Path.Combine(prototype, "fixtures/parity/gauntlet-win-trio-v1.json"));
    Assert(result.Exit == 0 && result.Output.Contains("\"outcome\":\"victory\"", StringComparison.Ordinal), "CLI did not replay gauntlet: " + result.Error);
    Assert(Cli().Exit == 2, "Bad CLI usage must exit 2");
    Assert(Cli("replay", Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json")).Exit == 1, "Missing replay must exit 1");
});
Test("CLI rejects hostile records and bounded malformed UTF-8 inputs", () =>
{
    foreach (var file in hostileFiles) Assert(Cli("replay", file).Exit == 1, "CLI accepted hostile input: " + file);
    var path = Path.Combine(Path.GetTempPath(), "tehom-core-test-" + Guid.NewGuid() + ".json");
    try
    {
        File.WriteAllBytes(path, new byte[] { 0xC3, 0x28 }); Assert(Cli("replay", path).Exit == 1, "CLI accepted malformed UTF-8");
        using (var stream = File.Create(path)) stream.SetLength(Records.MaxRecordBytes + 1L);
        var result = Cli("replay", path); Assert(result.Exit == 1 && result.Error.Contains("byte limit", StringComparison.Ordinal), "CLI failed to cap replay input");
    }
    finally { File.Delete(path); }
});
Test("terminal play exports the actual accepted attempt", () =>
{
    var path = Path.Combine(Path.GetTempPath(), "tehom-core-play-" + Guid.NewGuid() + ".json");
    try
    {
        // First legal action is explicit End Phase; save the resulting round.
        var result = CliInput("preview 1\n1\nsave " + path + "\nquit\n", "play", contentPath, "guard", "ugallu");
        Assert(result.Exit == 0 && File.Exists(path), "Terminal play did not export: " + result.Error);
        var record = Records.Parse(File.ReadAllText(path));
        Assert(record.Commands.Count == 1 && record.FinalState.Revision == 1 && Records.Replay(record).Ok, "Export lost or added commands");
    }
    finally { File.Delete(path); }
});

Console.WriteLine($"{passed} passed, {failures} failed; {parityFiles.Length} frozen parity records, {hostileFiles.Length} hostile records.");
return failures == 0 ? 0 : 1;

void Test(string name, Action test)
{
    try { test(); passed++; Console.WriteLine("PASS " + name); }
    catch (Exception e) { failures++; Console.Error.WriteLine("FAIL " + name + ": " + e); }
}
void Assert(bool condition, string message) { if (!condition) throw new Exception(message); }
void Throws(Action action, string? fragment)
{
    try { action(); }
    catch (Exception e) when (e is FormatException or System.Text.Json.JsonException or ArgumentException)
    { Assert(fragment is null || e.Message.Contains(fragment, StringComparison.OrdinalIgnoreCase), "Wrong error: " + e.Message); return; }
    throw new Exception("Expected validation error");
}
void Reject(Content c, BattleState s, JsonNode? command, string code)
{
    var before = GameJson.Serialize(s); var result = Core.ApplyCommand(c, s, command);
    Assert(!result.Ok && result.Error?.Code == code && result.Events.Count == 0, $"Expected {code}, got {GameJson.Serialize(result)}");
    Assert(ReferenceEquals(result.State, s) && GameJson.Serialize(s) == before, "Rejection was not atomic");
}
BattleState Fight(Content c, string encounter = "guard") => Core.CreateFight(c, new(encounter, new[] { "ugallu", "girtablilu", "anzu" }));
Content Fixture()
{
    var c = ContentLoader.Load(source); c.ContentVersion = "dotnet-contract-test"; c.FightSalveUses = 5;
    for (var i = 0; i < c.Brood.Count; i++) { c.Brood[i].MaxHp = 99 - i * 14; c.Brood[i].RevelationCap = 19; }
    foreach (var a in c.Actions)
    {
        a.RevelationCost = a.Id is "rend" or "rupture-venom" or "stolen-bolt" ? 3 : a.Id == "revoke" ? 5 : 0;
        var e = a.Effect; var kind = e["kind"]!.GetValue<string>();
        if (kind == "damage") { e["amount"] = 9; e["componentAmount"] = 13; }
        if (a.Id == "rend") { e["amount"] = 5; e["componentAmount"] = 19; }
        if (kind == "hold") { e["physicalReduction"] = 4; e["retaliation"] = 11; }
        if (kind == "envenom") { e["amount"] = 4; e["poisonGain"] = 5; e["poisonCap"] = 13; e["weakenedReduction"] = 5; }
        if (kind == "heal") e["amount"] = 17;
        if (kind == "rupture-venom") e["multiplier"] = 4;
    }
    foreach (var f in c.Forms)
    {
        f.DurationRounds = 3;
        foreach (var m in f.Modifiers) if (m.ContainsKey("amount")) m["amount"] = m["kind"]!.GetValue<string>() switch { "poison-set" => 13, "bolt-amount" => 21, "venom-multiplier" => 5, "round-hp-loss" => 4, _ => 3 };
    }
    foreach (var e in c.Enemies)
    {
        foreach (var p in e.Parts) { p.Pool = p.Kind == "body" ? 121 : 31; p.Armor = 6; }
        foreach (var i in e.Intents)
        {
            i.Amount = i.Kind == "inscribe" ? 0 : 11; i.Ward = i.Kind == "inscribe" ? 4 : 0;
            if (i.Schedule["kind"]!.GetValue<string>() == "modulo") { i.Schedule["divisor"] = 4; i.Schedule["remainder"] = i.Kind == "clamp" ? 1 : i.Kind == "saw" ? 2 : 0; }
            foreach (var r in i.Riders) { if (r["kind"]!.GetValue<string>() == "revelation") r["amount"] = 5; else r["durationRounds"] = 3; }
            foreach (var m in i.Modifiers) m["amount"] = 9;
        }
    }
    c.Starts.Single(s => s.Id == "primed").RevelationGap = 3; c.Gauntlets[0].SalveUses = 5;
    return ContentLoader.Load(GameJson.ToNode(c)!);
}
static string FindRepository()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        if (Directory.Exists(Path.Combine(dir.FullName, "poc-002-component-combat"))) return dir.FullName;
    throw new DirectoryNotFoundException("Pass the Brainlab repository root as the first argument to locate the frozen parity corpus.");
}
static void ChangeIntegers(JsonNode node)
{
    if (node is JsonObject o)
    {
        foreach (var pair in o.ToArray())
        {
            if (pair.Value is JsonValue && long.TryParse(pair.Value.ToJsonString(), out var n)) o[pair.Key] = JsonNode.Parse(n + ".0");
            else if (pair.Value is not null) ChangeIntegers(pair.Value);
        }
    }
    else if (node is JsonArray a)
    {
        for (var i = 0; i < a.Count; i++)
        {
            if (a[i] is JsonValue && long.TryParse(a[i]!.ToJsonString(), out var n)) a[i] = JsonNode.Parse(n + ".0");
            else if (a[i] is not null) ChangeIntegers(a[i]!);
        }
    }
}
(int Exit, string Output, string Error) Cli(params string[] arguments) => CliInput("", arguments);
(int Exit, string Output, string Error) CliInput(string input, params string[] arguments)
{
    var configuration = Directory.GetParent(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar))!.Name;
    var targetFramework = new DirectoryInfo(AppContext.BaseDirectory).Name;
    var dll = Path.Combine(root, "game-core/src/Tehom.GameCore.Cli/bin", configuration, targetFramework, "Tehom.GameCore.Cli.dll");
    var info = new ProcessStartInfo("dotnet") { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
    info.ArgumentList.Add(dll); foreach (var arg in arguments) info.ArgumentList.Add(arg);
    using var process = Process.Start(info)!;
    var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
    process.StandardInput.Write(input); process.StandardInput.Close();
    if (!process.WaitForExit(30000)) { process.Kill(true); throw new Exception("CLI timed out"); }
    return (process.ExitCode, stdout.GetAwaiter().GetResult(), stderr.GetAwaiter().GetResult());
}
