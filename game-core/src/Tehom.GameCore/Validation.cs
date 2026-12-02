using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Check = System.Action<System.Text.Json.Nodes.JsonNode?, string>;

namespace Tehom.GameCore;

// The v1 closed shapes mirror POC 002's public wire contracts. No expressions or
// executable content are supported. Every declared field is required.
internal static class Validation
{
    internal static void Fail(string path, string reason) => throw new FormatException($"Invalid data at {path}: {reason}");
    internal static bool IsInteger(JsonNode? n) => n is JsonValue &&
        double.TryParse(n.ToJsonString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x) &&
        x >= 0 && x <= int.MaxValue && Math.Truncate(x) == x;
    internal static readonly Check Integer = (v, p) => { if (!IsInteger(v)) Fail(p, "expected nonnegative integer <= 2147483647"); };
    static readonly Check Text = (v, p) => { if (v is not JsonValue j || !j.TryGetValue<string>(out var s) || string.IsNullOrWhiteSpace(s)) Fail(p, "expected nonempty string"); };
    static readonly Check Bool = (v, p) => { if (v is not JsonValue j || !j.TryGetValue<bool>(out _)) Fail(p, "expected boolean"); };
    static Check One(params string[] values) => (v, p) => { if (v is not JsonValue j || !j.TryGetValue<string>(out var s) || !values.Contains(s, StringComparer.Ordinal)) Fail(p, "unknown kind or ID"); };
    static Check Nil(Check check) => (v, p) => { if (v is not null) check(v, p); };
    static Check List(Check check, bool nonempty = false) => (v, p) =>
    {
        if (v is not JsonArray a || nonempty && a.Count == 0) { Fail(p, "expected array"); return; }
        for (var i = 0; i < a.Count; i++) check(a[i], $"{p}[{i}]");
    };
    static Check Obj(params (string Key, Check Check)[] fields) => (v, p) =>
    {
        if (v is not JsonObject o) { Fail(p, "expected object"); return; }
        foreach (var key in o.Select(x => x.Key)) if (!fields.Any(f => f.Key == key)) Fail($"{p}.{key}", "unknown field");
        foreach (var f in fields) { if (!o.ContainsKey(f.Key)) Fail($"{p}.{f.Key}", "missing field"); f.Check(o[f.Key], $"{p}.{f.Key}"); }
    };
    static Check Tagged(params (string Kind, (string, Check)[] Fields)[] variants) => (v, p) =>
    {
        if (v is not JsonObject o || o["kind"] is not JsonValue j || !j.TryGetValue<string>(out var k)) { Fail(p, "unknown kind"); return; }
        var variant = variants.FirstOrDefault(x => x.Kind == k);
        if (variant.Kind is null) { Fail(p, "unknown kind"); return; }
        Obj([("kind", One(k)), .. variant.Fields])(v, p);
    };
    static readonly Check Brood = One("ugallu", "girtablilu", "anzu");
    static readonly Check Part = One("body", "core", "weapon-arm", "restraining-limb", "inscription-hand", "tongue", "shell", "locomotion-organ", "clamp", "saw", "choir");
    static readonly Check Action = One("claw", "rend", "hold-the-threshold", "pincer", "envenom", "rupture-venom", "talon", "stolen-bolt", "revoke", "guard", "salve");
    static readonly Check Form = One("ugallu-rapture", "ugallu-rupture", "girtablilu-rapture", "girtablilu-rupture", "anzu-rapture", "anzu-rupture");
    static readonly Check Enemy = One("celestial-guard", "naming-scribe", "corrected-beast", "warden-of-correct-form");
    static readonly Check Encounter = One("guard", "scribe", "beast", "guard-scribe", "beast-scribe", "guard-beast", "warden");
    static readonly Check Start = One("fresh", "wounded", "primed");
    static readonly Check DamageType = One("physical", "magical", "poison");
    static readonly Check IntentKind = One("strike", "pin", "inscribe", "utter", "gore", "trample", "clamp", "saw", "hymn", "pulse");
    static readonly Check IntentModifier = Tagged(("part-intact-bonus", [("part", Part), ("amount", Integer)]), ("clamped-bonus", [("amount", Integer)]));
    static readonly Check Rider = Tagged(("pinned", [("durationRounds", Integer)]), ("clamped", [("durationRounds", Integer)]), ("revelation", [("amount", Integer)]));
    internal static readonly Check ContentShape = Obj(
        ("schema", One("tehom-combat-content/1")), ("contentVersion", Text), ("fightSalveUses", Integer),
        ("brood", List(Obj(("id", Brood), ("name", Text), ("maxHp", Integer), ("revelationCap", Integer), ("actions", List(Action, true)), ("forms", List(Form, true))), true)),
        ("actions", List(Obj(("id", Action), ("name", Text), ("target", One("part", "component", "poisoned-enemy", "intent", "brood", "none")), ("revelationCost", Integer),
            ("effect", Tagged(("damage", [("damageType", DamageType), ("amount", Integer), ("componentAmount", Integer), ("ignoreComponentArmor", Bool)]),
                ("hold", [("physicalReduction", Integer), ("retaliation", Integer)]), ("envenom", [("amount", Integer), ("poisonGain", Integer), ("poisonCap", Integer), ("weakenedReduction", Integer)]),
                ("rupture-venom", [("multiplier", Integer)]), ("revoke", []), ("guard", []), ("heal", [("amount", Integer)])))), true)),
        ("forms", List(Obj(("id", Form), ("brood", Brood), ("kind", One("rapture", "rupture")), ("durationRounds", Integer),
            ("modifiers", List(Tagged(("attack-bonus", [("actions", List(Action, true)), ("amount", Integer), ("ignoreArmor", Bool)]), ("block-actions", [("actions", List(Action, true))]),
                ("incoming-bonus", [("amount", Integer)]), ("poison-set", [("amount", Integer)]), ("venom-multiplier", [("amount", Integer)]), ("round-hp-loss", [("amount", Integer)]),
                ("bolt-amount", [("amount", Integer)]), ("revoke-any-source", []))))), true)),
        ("enemies", List(Obj(("id", Enemy), ("name", Text),
            ("parts", List(Obj(("id", Part), ("name", Text), ("kind", One("body", "component")), ("pool", Integer), ("armor", Integer), ("living", Bool), ("shieldedBy", Nil(Part))), true)),
            ("intents", List(Obj(("kind", IntentKind), ("sourcePart", Part),
                ("schedule", Tagged(("every-round", []), ("modulo", [("divisor", Integer), ("remainder", Integer), ("matches", Bool)]))),
                ("targeting", One("ledger-then-highest-hp", "lowest-hp", "first-other-enemy", "highest-revelation-untransformed", "highest-revelation-then-lowest-hp", "clamped-else-highest-hp", "all-brood")),
                ("damageType", DamageType), ("amount", Integer), ("ward", Integer), ("modifiers", List(IntentModifier)), ("riders", List(Rider)))))), true)),
        ("encounters", List(Obj(("id", Encounter), ("enemies", List(Enemy, true))), true)),
        ("gauntlets", List(Obj(("id", One("gauntlet-v1")), ("encounters", List(Encounter, true)), ("start", Start), ("salveUses", Integer)), true)),
        ("starts", List(Obj(("id", Start), ("kind", One("full", "half-hp", "below-cap")), ("revelationGap", Integer)), true)));

    static readonly Check Instance = (v, p) =>
    {
        if (v is not JsonValue j || !j.TryGetValue<string>(out var s) || !Regex.IsMatch(s, @"^(celestial-guard|naming-scribe|corrected-beast|warden-of-correct-form)#[1-9][0-9]*$", RegexOptions.CultureInvariant)) { Fail(p, "unknown enemy instance ID"); return; }
        if (!long.TryParse(s.Split('#')[1], out var n) || n > int.MaxValue) Fail(p, "invalid instance number");
    };
    static readonly Check IntentId = (v, p) =>
    {
        if (v is not JsonValue j || !j.TryGetValue<string>(out var s) || !Regex.IsMatch(s, @"^r[1-9][0-9]*\.(celestial-guard|naming-scribe|corrected-beast|warden-of-correct-form)#[1-9][0-9]*\.(strike|pin|inscribe|utter|gore|trample|clamp|saw|hymn|pulse)$", RegexOptions.CultureInvariant)) { Fail(p, "unknown intent ID"); return; }
        var pieces = s.Split('.');
        if (!long.TryParse(pieces[0][1..], out var n) || n > int.MaxValue) Fail(p, "invalid intent round");
        Instance(JsonValue.Create(pieces[1]), p);
    };
    static readonly Check PartTarget = Obj(("enemy", Instance), ("part", Part));
    static readonly Check StatusTarget = (v, p) => (v is JsonObject o && o.ContainsKey("brood") ? Obj(("brood", Brood)) : Obj(("enemy", Instance)))(v, p);
    static readonly Check Target = (v, p) =>
    {
        if (v is null) return;
        if (v is not JsonObject o) { Fail(p, "invalid target"); return; }
        (o.ContainsKey("part") ? PartTarget : o.ContainsKey("intent") ? Obj(("intent", IntentId)) : StatusTarget)(v, p);
    };
    static readonly Check Transformation = Obj(("id", Form), ("kind", One("rapture", "rupture")), ("untilRound", Integer));
    static readonly Check Restraint = Obj(("enemy", Instance), ("part", Part), ("untilRound", Integer));
    static readonly Check IntentTarget = (v, p) => (v is JsonObject o && o.ContainsKey("allBrood") ? Obj(("allBrood", (x, q) => { if (x is not JsonValue j || !j.TryGetValue<bool>(out var b) || !b) Fail(q, "expected true"); })) : StatusTarget)(v, p);
    static readonly Check Cancellation = One("source-destroyed", "enemy-died", "revoked");
    static readonly Check Intent = Obj(("id", IntentId), ("enemy", Instance), ("sourcePart", Part), ("kind", IntentKind), ("target", IntentTarget), ("damageType", DamageType),
        ("amount", Integer), ("modifiers", List(IntentModifier)), ("riders", List(Rider)), ("ward", Integer), ("status", One("pending", "resolved", "cancelled", "revoked", "skipped")), ("cancellationReason", Nil(Cancellation)));
    static readonly Check Run = Tagged(("fight", [("encounters", List(Encounter)), ("encounterId", Encounter), ("party", List(Brood)), ("start", Start)]),
        ("gauntlet", [("gauntletId", One("gauntlet-v1")), ("encounters", List(Encounter)), ("party", List(Brood)), ("start", Start)]));
    static readonly Check LedgerNumbers = Obj(("ugallu", Integer), ("girtablilu", Integer), ("anzu", Integer));
    static readonly Check State = Obj(("round", Integer), ("phase", One("player", "between-fights", "victory", "defeat")), ("revision", Integer),
        ("party", List(Obj(("id", Brood), ("hp", Integer), ("maxHp", Integer), ("revelation", Integer), ("revelationCap", Integer), ("acted", Bool),
            ("statuses", Obj(("guard", Nil(Obj(("untilRound", Integer)))), ("hold", Nil(Obj(("target", Brood), ("untilRound", Integer)))), ("pinned", Nil(Restraint)), ("clamped", Nil(Restraint)))),
            ("transformation", Nil(Transformation)), ("pendingCrossing", Nil(One("rapture", "rupture")))))),
        ("enemies", List(Obj(("id", Instance), ("definitionId", Enemy), ("parts", List(Obj(("id", Part), ("kind", One("body", "component")), ("pool", Integer), ("maxPool", Integer), ("armor", Integer), ("living", Bool), ("shieldedBy", Nil(Part))))),
            ("poison", Integer), ("weakened", Nil(Obj(("amount", Integer), ("untilRound", Integer)))),
            ("wards", List(Obj(("sourceEnemy", Instance), ("sourcePart", Part), ("intent", IntentId), ("amount", Integer), ("untilRound", Integer))))))),
        ("intents", List(Intent)), ("salveUses", Integer), ("ledger", List(Obj(("enemy", Instance), ("current", LedgerNumbers), ("previous", LedgerNumbers)))), ("run", Run), ("fightIndex", Integer),
        ("carried", List(Obj(("id", Brood), ("hp", Integer), ("revelation", Integer)))));
    static readonly Check Damage = Obj(("damageType", DamageType), ("raw", Integer), ("armor", Integer), ("ward", Integer), ("weakened", Integer), ("rupture", Integer), ("guard", Integer), ("hold", Integer), ("applied", Integer));
    static readonly Check Source = Tagged(("action", [("actor", Brood), ("action", Action)]), ("intent", [("intent", IntentId)]), ("retaliation", [("actor", Brood), ("intent", IntentId)]), ("poison", [("enemy", Instance)]), ("form", [("brood", Brood), ("form", Form)]));
    static readonly Check RevelationSource = Tagged(("action", [("action", Action)]), ("intent", [("intent", IntentId)]));
    static readonly Check Event = Tagged(
        ("round-started", [("round", Integer)]), ("intent-declared", [("intent", Intent)]), ("action-used", [("actor", Brood), ("action", Action), ("target", Target)]),
        ("part-damaged", [("target", PartTarget), ("source", Source), ("damage", Damage), ("remaining", Integer)]), ("part-destroyed", [("target", PartTarget)]), ("enemy-died", [("enemy", Instance)]),
        ("intent-cancelled", [("intent", IntentId), ("reason", Cancellation)]), ("intent-skipped", [("intent", IntentId), ("reason", One("target-dead", "source-destroyed", "enemy-died", "cancelled", "revoked"))]),
        ("intent-redirected", [("intent", IntentId), ("from", Brood), ("to", Brood)]), ("intent-resolved", [("intent", IntentId)]),
        ("brood-damaged", [("brood", Brood), ("source", Source), ("damage", Damage), ("remaining", Integer)]), ("brood-healed", [("brood", Brood), ("actor", Brood), ("amount", Integer), ("remaining", Integer)]), ("brood-died", [("brood", Brood)]),
        ("status-applied", [("target", StatusTarget), ("status", One("poison", "weakened", "ward", "guard", "hold", "pinned", "clamped")), ("amount", Integer), ("untilRound", Nil(Integer)), ("source", Nil(PartTarget))]),
        ("status-removed", [("target", StatusTarget), ("status", One("poison", "weakened", "ward", "guard", "hold", "pinned", "clamped")), ("reason", One("expired", "source-destroyed", "enemy-died", "brood-died", "revoked", "consumed", "combat-ended"))]),
        ("poison-ticked", [("enemy", Instance), ("amount", Integer), ("remainingPoison", Integer)]), ("revelation-gained", [("brood", Brood), ("amount", Integer), ("revelation", Integer), ("source", RevelationSource)]),
        ("revelation-burned", [("brood", Brood), ("amount", Integer), ("applied", Integer), ("remainingHp", Integer), ("source", RevelationSource)]),
        ("transformation-started", [("brood", Brood), ("transformation", Transformation)]), ("transformation-ended", [("brood", Brood), ("form", Form), ("reason", One("expired", "victory", "death")), ("revelation", Integer)]),
        ("retaliated", [("actor", Brood), ("intent", IntentId), ("target", PartTarget), ("damage", Damage)]), ("item-used", [("actor", Brood), ("item", One("salve")), ("target", Brood), ("usesRemaining", Integer)]),
        ("combat-ended", [("outcome", One("victory", "defeat")), ("fightIndex", Integer)]), ("fight-continued", [("encounterId", Encounter), ("fightIndex", Integer)]));
    static readonly Check Command = Tagged(("act", [("expectedRevision", Integer), ("actor", Brood), ("action", Action), ("target", Target)]), ("endPhase", [("expectedRevision", Integer)]), ("continue", [("expectedRevision", Integer)]));
    internal static readonly Check RecordShape = Obj(("schema", One("tehom-combat-record/1")), ("prototypeId", One("poc-002-component-combat")), ("rulesVersion", One("poc-002-rules-v1")), ("contentVersion", Text), ("buildRevision", Text),
        ("content", (v, _) => { ContentLoader.Load(v!); }), ("run", Run), ("initialState", State), ("commands", List(Obj(("command", Command), ("revision", Integer), ("events", List(Event))))), ("finalState", State));
}
