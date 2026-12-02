using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Tehom.GameCore;

// Concrete state/content have typed DTOs. Closed, discriminated unions (effects,
// targets and events) retain their versioned JSON shape, validated at the boundary.
// Numbers are long internally so a speculative transition can exceed Int32 and
// be rejected atomically. All accepted wire values are nonnegative Int32.
public sealed class Content
{
    public string Schema { get; set; } = "tehom-combat-content/1";
    public string ContentVersion { get; set; } = "";
    public List<BroodDefinition> Brood { get; set; } = [];
    public List<ActionDefinition> Actions { get; set; } = [];
    public List<FormDefinition> Forms { get; set; } = [];
    public List<EnemyDefinition> Enemies { get; set; } = [];
    public List<EncounterDefinition> Encounters { get; set; } = [];
    public List<GauntletDefinition> Gauntlets { get; set; } = [];
    public List<StartDefinition> Starts { get; set; } = [];
    public long FightSalveUses { get; set; }
}
public sealed class BroodDefinition
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public long MaxHp { get; set; }
    public long RevelationCap { get; set; }
    public List<string> Actions { get; set; } = [];
    public List<string> Forms { get; set; } = [];
}
public sealed class ActionDefinition
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Target { get; set; } = "";
    public long RevelationCost { get; set; }
    public JsonObject Effect { get; set; } = new();
}
public sealed class FormDefinition
{
    public string Id { get; set; } = "";
    public string Brood { get; set; } = "";
    public string Kind { get; set; } = "";
    public long DurationRounds { get; set; }
    public List<JsonObject> Modifiers { get; set; } = [];
}
public sealed class PartDefinition
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Kind { get; set; } = "";
    public long Pool { get; set; }
    public long Armor { get; set; }
    public bool Living { get; set; }
    public string? ShieldedBy { get; set; }
}
public sealed class IntentDefinition
{
    public string Kind { get; set; } = "";
    public string SourcePart { get; set; } = "";
    public JsonObject Schedule { get; set; } = new();
    public string Targeting { get; set; } = "";
    public string DamageType { get; set; } = "";
    public long Amount { get; set; }
    public long Ward { get; set; }
    public List<JsonObject> Modifiers { get; set; } = [];
    public List<JsonObject> Riders { get; set; } = [];
}
public sealed class EnemyDefinition
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public List<PartDefinition> Parts { get; set; } = [];
    public List<IntentDefinition> Intents { get; set; } = [];
}
public sealed class EncounterDefinition
{
    public string Id { get; set; } = "";
    public List<string> Enemies { get; set; } = [];
}
public sealed class GauntletDefinition
{
    public string Id { get; set; } = "";
    public List<string> Encounters { get; set; } = [];
    public string Start { get; set; } = "";
    public long SalveUses { get; set; }
}
public sealed class StartDefinition
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = "";
    public long RevelationGap { get; set; }
}
public sealed class BattleState
{
    public long Round { get; set; }
    public string Phase { get; set; } = "player";
    public long Revision { get; set; }
    public List<BroodState> Party { get; set; } = [];
    public List<EnemyState> Enemies { get; set; } = [];
    public List<DeclaredIntent> Intents { get; set; } = [];
    public long SalveUses { get; set; }
    public List<LedgerEntry> Ledger { get; set; } = [];
    public JsonObject Run { get; set; } = new();
    public int FightIndex { get; set; }
    public List<CarriedBrood> Carried { get; set; } = [];
}
public sealed class BroodState
{
    public string Id { get; set; } = "";
    public long Hp { get; set; }
    public long MaxHp { get; set; }
    public long Revelation { get; set; }
    public long RevelationCap { get; set; }
    public bool Acted { get; set; }
    public BroodStatuses Statuses { get; set; } = new();
    public Transformation? Transformation { get; set; }
    public string? PendingCrossing { get; set; }
}
public sealed class BroodStatuses
{
    public JsonObject? Guard { get; set; }
    public JsonObject? Hold { get; set; }
    public JsonObject? Pinned { get; set; }
    public JsonObject? Clamped { get; set; }
    public JsonObject? this[string key]
    {
        get => key switch { "guard" => Guard, "hold" => Hold, "pinned" => Pinned, "clamped" => Clamped, _ => throw new ArgumentException(key) };
        set { switch (key) { case "guard": Guard = value; break; case "hold": Hold = value; break; case "pinned": Pinned = value; break; case "clamped": Clamped = value; break; default: throw new ArgumentException(key); } }
    }
}
public sealed class Transformation
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = "";
    public long UntilRound { get; set; }
}
public sealed class PartState
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = "";
    public long Pool { get; set; }
    public long MaxPool { get; set; }
    public long Armor { get; set; }
    public bool Living { get; set; }
    public string? ShieldedBy { get; set; }
}
public sealed class EnemyState
{
    public string Id { get; set; } = "";
    public string DefinitionId { get; set; } = "";
    public List<PartState> Parts { get; set; } = [];
    public long Poison { get; set; }
    public JsonObject? Weakened { get; set; }
    public List<Ward> Wards { get; set; } = [];
}
public sealed class Ward
{
    public string SourceEnemy { get; set; } = "";
    public string SourcePart { get; set; } = "";
    public string Intent { get; set; } = "";
    public long Amount { get; set; }
    public long UntilRound { get; set; }
}
public sealed class DeclaredIntent
{
    public string Id { get; set; } = "";
    public string Enemy { get; set; } = "";
    public string SourcePart { get; set; } = "";
    public string Kind { get; set; } = "";
    public JsonObject Target { get; set; } = new();
    public string DamageType { get; set; } = "";
    public long Amount { get; set; }
    public List<JsonObject> Modifiers { get; set; } = [];
    public List<JsonObject> Riders { get; set; } = [];
    public long Ward { get; set; }
    public string Status { get; set; } = "pending";
    public string? CancellationReason { get; set; }
}
public sealed class LedgerEntry
{
    public string Enemy { get; set; } = "";
    public Dictionary<string, long> Current { get; set; } = [];
    public Dictionary<string, long> Previous { get; set; } = [];
}
public sealed record CarriedBrood(string Id, long Hp, long Revelation);
public sealed record FightOptions(string EncounterId, IReadOnlyList<string> Party, string Start = "fresh");
public sealed record GauntletOptions(IReadOnlyList<string> Party);
public sealed record CommandError(string Code);
public sealed record CommandResult(bool Ok, BattleState State, List<JsonObject> Events, CommandError? Error = null);
public sealed record LegalAction(JsonObject Command, string Label);
public sealed record StateDelta(List<BroodDelta> Brood, List<PartDelta> Parts, long SalveUses);
public sealed record BroodDelta(string Id, long Hp, long Revelation);
public sealed record PartDelta(JsonObject Target, long Pool);
public sealed record Preview(CommandResult Result, BattleState State, List<JsonObject> Events, StateDelta Deltas, CommandResult? Forecast);
public sealed record RecordedCommand(JsonObject Command, long Revision, List<JsonObject> Events);
public sealed class CombatRecord
{
    public string Schema { get; set; } = "tehom-combat-record/1";
    public string PrototypeId { get; set; } = "poc-002-component-combat";
    public string RulesVersion { get; set; } = "poc-002-rules-v1";
    public string ContentVersion { get; set; } = "";
    public string BuildRevision { get; set; } = "unknown";
    public Content Content { get; set; } = new();
    public JsonObject Run { get; set; } = new();
    public BattleState InitialState { get; set; } = new();
    public List<RecordedCommand> Commands { get; set; } = [];
    public BattleState FinalState { get; set; } = new();
}
public sealed record ReplayResult(bool Ok, BattleState? State = null, int Commands = 0, int Events = 0,
    string? Outcome = null, int? CommandIndex = null, string? Kind = null, string? Message = null);

public static class GameJson
{
    private static readonly JsonSerializerOptions Options = CreateOptions();
    static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        options.Converters.Add(new IntegerConverter()); options.Converters.Add(new IndexConverter());
        return options;
    }
    // JSON 1, 1.0 and 1e0 denote the same integer in the existing wire contract.
    sealed class IntegerConverter : JsonConverter<long>
    {
        public override long Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => checked((long)reader.GetDouble());
        public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options) => writer.WriteNumberValue(value);
    }
    sealed class IndexConverter : JsonConverter<int>
    {
        public override int Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => checked((int)reader.GetDouble());
        public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options) => writer.WriteNumberValue(value);
    }
    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);
    public static JsonNode? ToNode<T>(T value) => JsonSerializer.SerializeToNode(value, Options);
    internal static T Read<T>(JsonNode value) => value.Deserialize<T>(Options) ?? throw new JsonException("Expected value");
    public static T Clone<T>(T value) => JsonSerializer.Deserialize<T>(Serialize(value), Options)!;
    public static bool Equal<T, U>(T left, U right) => Equivalent(ToNode(left), ToNode(right));
    static bool Equivalent(JsonNode? left, JsonNode? right)
    {
        if (left is null || right is null) return left is null && right is null;
        if (left is JsonObject a && right is JsonObject b)
            return a.Count == b.Count && a.All(pair => b.TryGetPropertyValue(pair.Key, out var value) && Equivalent(pair.Value, value));
        if (left is JsonArray aa && right is JsonArray ba)
            return aa.Count == ba.Count && aa.Zip(ba).All(pair => Equivalent(pair.First, pair.Second));
        // The v1 contract compares JSON numbers as values, independently of
        // lexical spelling, as JSON.parse/canonical do.
        if (left is JsonValue && right is JsonValue &&
            double.TryParse(left.ToJsonString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x) &&
            double.TryParse(right.ToJsonString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y)) return x == y;
        return JsonNode.DeepEquals(left, right);
    }
    public static JsonObject Object<T>(T value) => (JsonObject)ToNode(value)!;
}
internal static class JsonFields
{
    public static string S(this JsonNode node, string key) => node[key]!.GetValue<string>();
    public static long N(this JsonNode node, string key) => checked((long)double.Parse(node[key]!.ToJsonString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture));
    public static bool B(this JsonNode node, string key) => node[key]!.GetValue<bool>();
    public static List<string> Strings(this JsonNode node, string key) => node[key]!.AsArray().Select(x => x!.GetValue<string>()).ToList();
    public static string Kind(this JsonNode node) => node.S("kind");
}
public static class Commands
{
    public static JsonObject Act(long revision, string actor, string action, JsonObject? target = null) =>
        GameJson.Object(new { kind = "act", expectedRevision = revision, actor, action, target });
    public static JsonObject EndPhase(long revision) => GameJson.Object(new { kind = "endPhase", expectedRevision = revision });
    public static JsonObject Continue(long revision) => GameJson.Object(new { kind = "continue", expectedRevision = revision });
    public static JsonObject Part(string enemy, string part) => GameJson.Object(new { enemy, part });
    public static JsonObject Enemy(string enemy) => GameJson.Object(new { enemy });
    public static JsonObject Brood(string brood) => GameJson.Object(new { brood });
    public static JsonObject Intent(string intent) => GameJson.Object(new { intent });
}
