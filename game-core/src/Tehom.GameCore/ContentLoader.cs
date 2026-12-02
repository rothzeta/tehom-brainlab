using System.Numerics;
using System.Text.Json.Nodes;

namespace Tehom.GameCore;

public static class ContentLoader
{
    public static Content Load(string json) => Load(JsonNode.Parse(json) ?? throw new FormatException("Expected content"));
    public static Content Load(JsonNode json)
    {
        Validation.ContentShape(json, "content");
        var c = GameJson.Read<Content>(json);
        Unique(c.Brood.Select(x => x.Id), "brood"); Unique(c.Actions.Select(x => x.Id), "actions");
        Unique(c.Forms.Select(x => x.Id), "forms"); Unique(c.Enemies.Select(x => x.Id), "enemies");
        Unique(c.Encounters.Select(x => x.Id), "encounters"); Unique(c.Gauntlets.Select(x => x.Id), "gauntlets"); Unique(c.Starts.Select(x => x.Id), "starts");
        foreach (var b in c.Brood)
        {
            Unique(b.Actions, b.Id); Unique(b.Forms, b.Id);
            foreach (var id in b.Actions) Reference(id, c.Actions.Select(x => x.Id), b.Id);
            foreach (var id in b.Forms)
            {
                Reference(id, c.Forms.Select(x => x.Id), b.Id);
                Require(c.Forms.Single(f => f.Id == id).Brood == b.Id, b.Id, "form belongs to another Brood");
            }
        }
        foreach (var f in c.Forms)
        {
            Reference(f.Brood, c.Brood.Select(x => x.Id), f.Id);
            Require(f.Id == $"{f.Brood}-{f.Kind}", f.Id, "form ID does not match Brood/kind");
            foreach (var m in f.Modifiers.Where(m => m.ContainsKey("actions")))
            {
                Unique(m.Strings("actions"), f.Id);
                foreach (var id in m.Strings("actions")) Reference(id, c.Actions.Select(x => x.Id), f.Id);
            }
        }
        foreach (var e in c.Enemies)
        {
            Unique(e.Parts.Select(x => x.Id), e.Id); Unique(e.Intents.Select(x => x.Kind), e.Id);
            Require(e.Parts.Count(p => p.Kind == "body") == 1, e.Id, "expected exactly one body");
            var parts = e.Parts.Select(p => p.Id);
            foreach (var p in e.Parts.Where(p => p.ShieldedBy is not null))
            {
                Reference(p.ShieldedBy!, parts, e.Id);
                Require(p.Id != p.ShieldedBy && e.Parts.Single(s => s.Id == p.ShieldedBy).Kind == "component", e.Id, "shield must be another component");
            }
            foreach (var i in e.Intents)
            {
                Reference(i.SourcePart, parts, e.Id);
                foreach (var m in i.Modifiers.Where(m => m.Kind() == "part-intact-bonus")) Reference(m.S("part"), parts, e.Id);
                if (i.Schedule.Kind() == "modulo") Require(i.Schedule.N("divisor") > 0 && i.Schedule.N("remainder") < i.Schedule.N("divisor"), e.Id, "invalid modulo range");
            }
        }
        foreach (var e in c.Encounters)
        {
            Unique(e.Enemies, e.Id);
            foreach (var id in e.Enemies) Reference(id, c.Enemies.Select(x => x.Id), e.Id);
        }
        foreach (var g in c.Gauntlets)
        {
            foreach (var id in g.Encounters) Reference(id, c.Encounters.Select(x => x.Id), g.Id);
            Reference(g.Start, c.Starts.Select(x => x.Id), g.Id);
        }
        ArithmeticBounds(c);
        return c;
    }

    internal static void Require(bool condition, string path, string reason) { if (!condition) Validation.Fail(path, reason); }
    static void Unique(IEnumerable<string> values, string path) { var a = values.ToList(); Require(a.Distinct(StringComparer.Ordinal).Count() == a.Count, path, "duplicate ID"); }
    static void Reference(string id, IEnumerable<string> ids, string path) => Require(ids.Contains(id, StringComparer.Ordinal), path, $"unknown ID {id}");
    static BigInteger Sum(IEnumerable<long> xs) => xs.Aggregate(BigInteger.Zero, (a, b) => a + b);
    static long Largest(IEnumerable<long> xs) => xs.DefaultIfEmpty(0).Max();
    static void Bound(string path, BigInteger n) => Require(n <= int.MaxValue, path, "derived arithmetic exceeds portable integer limit 2147483647");
    static void ArithmeticBounds(Content c)
    {
        var mods = c.Forms.SelectMany(f => f.Modifiers).ToList();
        foreach (var a in c.Actions.Where(a => a.Effect.Kind() is "damage" or "envenom"))
        {
            var amounts = new List<long> { a.Effect.N("amount") };
            if (a.Effect.Kind() == "damage") amounts.Add(a.Effect.N("componentAmount"));
            if (a.Id == "stolen-bolt") amounts.AddRange(mods.Where(m => m.Kind() == "bolt-amount").Select(m => m.N("amount")));
            Bound($"{a.Id}.B1 action damage", Largest(amounts) + Sum(mods.Where(m => m.Kind() == "attack-bonus" && m.Strings("actions").Contains(a.Id)).Select(m => m.N("amount"))));
        }
        var poison = c.Actions.Where(a => a.Effect.Kind() == "envenom").Select(a => a.Effect).ToList();
        var pmax = Largest(poison.Select(e => e.N("poisonCap")).Concat(mods.Where(m => m.Kind() == "poison-set").Select(m => m.N("amount"))));
        var mmax = Largest(c.Actions.Where(a => a.Effect.Kind() == "rupture-venom").Select(a => a.Effect.N("multiplier")).Concat(mods.Where(m => m.Kind() == "venom-multiplier").Select(m => m.N("amount"))));
        Bound("B2 poison product", (BigInteger)pmax * mmax); Bound("B2 poison gain", (BigInteger)pmax + Largest(poison.Select(e => e.N("poisonGain"))));
        var incoming = Sum(mods.Where(m => m.Kind() == "incoming-bonus").Select(m => m.N("amount")));
        foreach (var e in c.Enemies)
        {
            Bound($"{e.Id}.B5 pools", Sum(e.Parts.Select(p => p.Pool)));
            foreach (var i in e.Intents) Bound($"{e.Id}.{i.Kind}.B3 intent damage", i.Amount + Sum(i.Modifiers.Select(m => m.N("amount"))) + incoming);
        }
        var gain = Largest(c.Actions.Select(a => a.RevelationCost).Concat(c.Enemies.SelectMany(e => e.Intents).SelectMany(i => i.Riders).Where(r => r.Kind() == "revelation").Select(r => r.N("amount"))));
        foreach (var b in c.Brood) Bound($"{b.Id}.B4 Revelation", (BigInteger)b.RevelationCap + gain);
        foreach (var f in c.Forms) Require(f.DurationRounds >= 1, f.Id + ".B6 durationRounds", "duration must be at least 1");
        foreach (var r in c.Enemies.SelectMany(e => e.Intents).SelectMany(i => i.Riders).Where(r => r.Kind() != "revelation")) Require(r.N("durationRounds") >= 1, "B6 durationRounds", "duration must be at least 1");
        foreach (var b in c.Brood) Require(b.RevelationCap >= 1, b.Id + ".B7 revelationCap", "Revelation cap must be at least 1");
        foreach (var s in c.Starts.Where(s => s.Kind == "below-cap")) Require(s.RevelationGap >= 1 && s.RevelationGap <= c.Brood.Min(b => b.RevelationCap), s.Id + ".B7 revelationGap", "below-cap gap must be between 1 and the smallest Revelation cap");
    }
}
