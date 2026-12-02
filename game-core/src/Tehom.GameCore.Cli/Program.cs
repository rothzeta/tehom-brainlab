using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tehom.GameCore;
using Core = Tehom.GameCore.GameCore;

try
{
    if (args.Length == 2 && args[0] == "replay")
    {
        var result = Records.Replay(Records.Parse(ReadBounded(args[1])));
        if (!result.Ok)
        {
            Console.Error.WriteLine(GameJson.Serialize(new { ok = false, result.CommandIndex, result.Kind, result.Message })); return 1;
        }
        Console.WriteLine(GameJson.Serialize(new { ok = true, result.Commands, result.Events, result.Outcome })); return 0;
    }
    if (args.Length >= 2 && args[0] is "fight" or "gauntlet" or "play" or "play-gauntlet")
    {
        var content = ContentLoader.Load(File.ReadAllText(args[1]));
        var gauntlet = args[0] is "gauntlet" or "play-gauntlet";
        if (gauntlet ? args.Length != 3 : args.Length is < 4 or > 5) return Usage();
        var party = args[gauntlet ? 2 : 3].Split(',');
        var state = gauntlet ? Core.CreateGauntlet(content, new(party)) : Core.CreateFight(content, new(args[2], party, args.Length == 5 ? args[4] : "fresh"));
        if (args[0] is "fight" or "gauntlet") { Console.WriteLine(GameJson.Serialize(state)); return 0; }
        var initial = GameJson.Clone(state); var steps = new List<RecordedCommand>();
        while (true)
        {
            Console.WriteLine($"\nFight {state.FightIndex + 1}, round {state.Round}, revision {state.Revision}: {state.Phase}; Salves {state.SalveUses}");
            foreach (var b in state.Party) Console.WriteLine($"  {b.Id}: HP {b.Hp}/{b.MaxHp}, Revelation {b.Revelation}/{b.RevelationCap}{(b.Acted ? " (acted)" : "")}{(b.Transformation is null ? "" : " " + b.Transformation.Id)}");
            foreach (var e in state.Enemies) Console.WriteLine($"  {e.Id}: {string.Join(", ", e.Parts.Select(p => $"{p.Id}={p.Pool}"))}; poison {e.Poison}");
            foreach (var i in state.Intents.Where(i => i.Status == "pending")) Console.WriteLine($"  Intent {i.Id} -> {GameJson.Serialize(i.Target)}");
            var legal = Core.LegalActions(content, state);
            for (var i = 0; i < legal.Count; i++) Console.WriteLine($"  {i + 1}: {GameJson.Serialize(legal[i].Command)}");
            Console.WriteLine("Enter action number, 'preview N', 'save PATH', or 'quit':");
            var line = Console.ReadLine();
            if (line is null || line == "quit") return 0;
            if (line.StartsWith("save ", StringComparison.Ordinal))
            {
                File.WriteAllText(line[5..], GameJson.Serialize(Records.Create(content, initial, steps, state)));
                Console.WriteLine("Record saved."); continue;
            }
            var preview = line.StartsWith("preview ", StringComparison.Ordinal);
            if (!int.TryParse(preview ? line[8..] : line, out var choice) || choice < 1 || choice > legal.Count) { Console.WriteLine("Invalid choice."); continue; }
            var command = legal[choice - 1].Command;
            if (preview) { Console.WriteLine(GameJson.Serialize(Core.PreviewCommand(content, state, command))); continue; }
            var result = Core.ApplyCommand(content, state, command);
            Console.WriteLine(GameJson.Serialize(result));
            if (result.Ok) { state = result.State; steps.Add(new(command, state.Revision, result.Events)); }
        }
    }
    if (args.Length >= 3 && args[0] is "apply" or "preview" or "legal")
    {
        if (args[0] == "legal" ? args.Length != 3 : args.Length != 4) return Usage();
        var content = ContentLoader.Load(File.ReadAllText(args[1]));
        // A validated record supplies the complete state; never fill missing state
        // from today's factory defaults. Use its final state for resumed play.
        var record = Records.Parse(ReadBounded(args[2]));
        if (!GameJson.Equal(content, record.Content)) throw new FormatException("Content differs from embedded record content");
        var state = record.FinalState;
        if (args[0] == "legal") { Console.WriteLine(GameJson.Serialize(Core.LegalActions(content, state))); return 0; }
        var command = JsonNode.Parse(args[3]);
        if (args[0] == "preview") { Console.WriteLine(GameJson.Serialize(Core.PreviewCommand(content, state, command))); return 0; }
        var result = Core.ApplyCommand(content, state, command); Console.WriteLine(GameJson.Serialize(result)); return result.Ok ? 0 : 1;
    }
    return Usage();
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or JsonException or ArgumentException)
{
    Console.Error.WriteLine(e.Message); return 1;
}

static int Usage()
{
    Console.Error.WriteLine("Usage:\n  tehom replay RECORD\n  tehom fight CONTENT ENCOUNTER PARTY [START]\n  tehom gauntlet CONTENT PARTY\n  tehom play CONTENT ENCOUNTER PARTY [START]\n  tehom play-gauntlet CONTENT PARTY\n  tehom legal CONTENT RECORD\n  tehom apply|preview CONTENT RECORD 'COMMAND_JSON'\nPARTY is comma-separated brood IDs. START defaults to fresh.");
    return 2;
}
static string ReadBounded(string path)
{
    using var input = File.OpenRead(path); using var output = new MemoryStream();
    var buffer = new byte[65536];
    while (output.Length <= Records.MaxRecordBytes)
    {
        var read = input.Read(buffer, 0, (int)Math.Min(buffer.Length, Records.MaxRecordBytes + 1L - output.Length));
        if (read == 0) break;
        output.Write(buffer, 0, read);
    }
    if (output.Length > Records.MaxRecordBytes) throw new FormatException($"Input exceeds {Records.MaxRecordBytes} byte limit");
    return new UTF8Encoding(false, true).GetString(output.GetBuffer(), 0, (int)output.Length);
}
