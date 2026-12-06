// MGP-MEL-OPEN-2 · ronda 3: las palancas YA PORTADAS al MelodyFigurePlanner real (sin post-proceso).
// 1) Compara cada configuración con su prototipo de la ronda 2 (../ronda2/notas2.json).
// 2) Vuelca dos vueltas por caso para la página: la vuelta 1 con la palanca, la 2 con Home (pedido de Claudio).
// Escribe notas3.json. Uso: dotnet run -c Release
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;

static class Ronda3
{
    static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
    static readonly int[] Deg = { 3, 4, 2, 5 };
    static readonly int[][] Pcs = { new[] { 5, 9, 0 }, new[] { 7, 11, 2 }, new[] { 4, 7, 11 }, new[] { 9, 0, 4 } };
    const int MinOct = 4, MaxOct = 5;
    static readonly Dictionary<string, Action<P.Settings>> Configs = new()
    {
        ["Home"] = s => { },
        ["Door"] = s => s.ending = P.Ending.Door,
        ["NeverRests"] = s => { s.ending = P.Ending.Hanging; s.restless = true; },
        ["NoHome"] = s => { s.ending = P.Ending.Hanging; s.avoidTonic = true; },
        ["Question"] = s => { s.ending = P.Ending.Open; s.questionRise = true; },
        ["Cut"] = s => s.cutEnd = true,
        ["Anticipate"] = s => s.anticipate = true,
        ["Everything"] = s => { s.ending = P.Ending.Hanging; s.restless = true; s.questionRise = true; s.anticipate = true; },
    };
    static int RootOctave(List<P.Note> planned)
    {
        int lowMidi = (MinOct + 1) * 12, highMidi = (MaxOct + 1) * 12 + 11, lo = int.MaxValue, hi = int.MinValue;
        foreach (var n in planned) { int rel = P.DegreeToMidi(Major, 0, n.degree); lo = Math.Min(lo, rel); hi = Math.Max(hi, rel); }
        if (lo > hi) { lo = 0; hi = 0; }
        double center = (lowMidi + highMidi) / 2.0, bestOver = double.MaxValue, bestDist = double.MaxValue; int best = (MinOct + MaxOct) / 2;
        for (int o = MinOct - 3; o <= MaxOct + 1; o++)
        {
            int root = (o + 1) * 12; double over = Math.Max(0, lowMidi - (root + lo)) + Math.Max(0, (root + hi) - highMidi);
            double dist = Math.Abs(root + (lo + hi) / 2.0 - center);
            if (over < bestOver || (over == bestOver && dist < bestDist)) { best = o; bestOver = over; bestDist = dist; }
        }
        return best;
    }
    static void Set(P.Settings s, string k, double v)
    {
        var f = typeof(P.Settings).GetField(k) ?? throw new Exception("campo " + k);
        object val = f.FieldType == typeof(bool) ? v != 0 : f.FieldType == typeof(int) ? (int)v
            : f.FieldType == typeof(double) ? v : f.FieldType.IsEnum ? Enum.ToObject(f.FieldType, (int)v) : throw new Exception("tipo " + k);
        f.SetValue(s, val);
    }
    static List<P.Note> Plan(P.Settings s, int seed) => P.Plan(s, seed, 8, Major, (bar, beat) => Deg[(int)Math.Floor(beat / 4 + 1e-9) % 4],
        (bar, beat) => Pcs[(int)Math.Floor(beat / 4 + 1e-9) % 4]);

    static int Main()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..");
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "cartas.json")));
        using var proto = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "..", "ronda2", "notas2.json")));
        var outp = new Dictionary<string, object>();
        int same = 0, total = 0;
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            var s0 = new P.Settings();
            foreach (var kv in c.GetProperty("fs").EnumerateObject()) Set(s0, kv.Name, kv.Value.GetDouble());
            int seed = c.GetProperty("seed").GetInt32(); string id = c.GetProperty("id").GetString();
            int root = (RootOctave(Plan(s0.Clone(), seed)) + 1) * 12;
            foreach (var kv in Configs)
            {
                var s = s0.Clone(); kv.Value(s);
                var ns = Plan(s, seed);
                var mid = ns.Select(n => new { s = n.beat, d = n.dur, m = P.DegreeToMidi(Major, root, n.degree) + n.alter, v = n.velocity, bar = n.bar, fin = n.phraseEnd, firma = n.signature, slur = n.slur, blue = n.blue }).ToList();
                outp[id + "|RR|" + kv.Key] = new { figure = s.figure.ToString(), notes = mid };
                var pr = proto.RootElement.GetProperty(id + "|RR|" + kv.Key).GetProperty("notes").EnumerateArray()
                    .Select(x => (x.GetProperty("s").GetDouble(), x.GetProperty("m").GetInt32())).ToList();
                var me = mid.Select(x => (x.s, x.m)).ToList();
                bool eq = pr.Count == me.Count && pr.Zip(me).All(z => Math.Abs(z.First.Item1 - z.Second.Item1) < 1e-6 && z.First.Item2 == z.Second.Item2);
                total++; if (eq) same++;
                if (!eq)
                {
                    int diffs = Math.Abs(pr.Count - me.Count) + pr.Zip(me).Count(z => Math.Abs(z.First.Item1 - z.Second.Item1) > 1e-6 || z.First.Item2 != z.Second.Item2);
                    Console.WriteLine($"{id,-9}{kv.Key,-11} difiere del prototipo en {diffs} notas · motor {string.Join(" ", me.Skip(Math.Max(0, me.Count - 5)).Select(x => x.m))} · proto {string.Join(" ", pr.Skip(Math.Max(0, pr.Count - 5)).Select(x => x.Item2))}");
                }
            }
            // endingChance: over 200 seeds, how often the combined levers apply at 0.5
            var sc = s0.Clone(); Configs["Everything"](sc); sc.endingChance = 0.5;
            int applied = 0;
            for (int k = 1; k <= 200; k++)
            {
                var home = Plan(s0.Clone(), k); var open = Plan(sc.Clone(), k);
                if (!home.Select(x => (x.beat, x.degree, x.alter)).SequenceEqual(open.Select(x => (x.beat, x.degree, x.alter)))) applied++;
            }
            Console.WriteLine($"{id,-9}endingChance 0.5 → aplica en {applied} de 200 semillas");
        }
        Console.WriteLine($"iguales al prototipo: {same} de {total}");
        File.WriteAllText(Path.Combine(dir, "notas3.json"), JsonSerializer.Serialize(outp));
        return 0;
    }
}
