// MGP-MEL-OPEN-1 · ronda 2 («las composiciones más raras y sorprendentes», Claudio 2026-12-06).
// Base: el MelodyFigurePlanner REAL (Home, sin tocar). Encima, PROTOTIPOS de palancas como post-proceso,
// fuera del paquete: si alguna gusta, se porta al planificador. Sobre el Ōdō IV–V–iii–vi en Do, 8 compases.
// Escribe notas2.json. Uso: dotnet run -c Release
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;

class N { public double s, d; public int m, v, bar; public bool fin, firma, slur, blue; public N Copy() => (N)MemberwiseClone(); }

static class Ronda2
{
    static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
    static readonly int[] Deg = { 3, 4, 2, 5 };
    static readonly int[][] Pcs = { new[] { 5, 9, 0 }, new[] { 7, 11, 2 }, new[] { 4, 7, 11 }, new[] { 9, 0, 4 } };
    const int MinOct = 4, MaxOct = 5;

    static int Pc(int m) => ((m % 12) + 12) % 12;
    static int Nearest(int from, IEnumerable<int> pcs, bool preferUp = true)
    {
        int best = from, bd = int.MaxValue;
        for (int c = from - 12; c <= from + 12; c++)
            if (pcs.Contains(Pc(c)))
            {
                int d = Math.Abs(c - from);
                if (d < bd || (d == bd && (preferUp ? c > best : c < best))) { bd = d; best = c; }
            }
        return best;
    }
    static int NearestAtOrAbove(int from, int pc) { for (int c = from; ; c++) if (Pc(c) == pc) return c; }
    static int StepBelow(int m) { for (int c = m - 1; ; c--) if (Major.Contains(Pc(c))) return c; }
    static int StepAbove(int m) { for (int c = m + 1; ; c++) if (Major.Contains(Pc(c))) return c; }
    static List<N> Real(List<N> ns) => ns.Where(x => !x.firma).ToList();

    // re-attach each signature (upper neighbour 1/16 before a phrase end) to its moved end
    static void FixSignatures(List<N> ns)
    {
        foreach (var f in ns.Where(x => x.firma))
        {
            var end = ns.Where(x => !x.firma && x.s > f.s).OrderBy(x => x.s).FirstOrDefault();
            if (end != null) f.m = StepAbove(end.m);
        }
    }

    // L1 · nunca descansa: cada final de frase cae en una nota de la escala que NO es de su acorde
    // (una suspensión que no se resuelve); el último, la 2.ª
    static List<N> NeverRests(List<N> ns)
    {
        var r = ns.Select(x => x.Copy()).ToList(); var real = Real(r); var last = real.Last();
        foreach (var x in real.Where(x => x.fin && x != last))
            x.m = Nearest(x.m, Major.Where(c => !Pcs[x.bar % 4].Contains(c)));
        last.m = Nearest(last.m, new[] { 2 });
        FixSignatures(r); return r;
    }
    // L2 · sin casa: el Do no suena en todo el bucle (cada Do pasa a Si o Re); termina en Re
    static List<N> NoHome(List<N> ns)
    {
        var r = ns.Select(x => x.Copy()).ToList();
        foreach (var x in r.Where(x => !x.firma && Pc(x.m) == 0)) x.m = Nearest(x.m, new[] { 11, 2 });
        var last = Real(r).Last(); last.m = Nearest(last.m, new[] { 2 });
        FixSignatures(r); return r;
    }
    // L3 · pregunta: las tres últimas notas suben por grados hasta Mi (sin la vecina de arriba)
    static List<N> Question(List<N> ns)
    {
        var r = ns.Where(x => !(x.firma && x.bar == 7)).Select(x => x.Copy()).ToList(); var real = Real(r);
        int k = real.Count; var last = real[k - 1];
        int target = NearestAtOrAbove(Math.Max(real[k - 2].m, real[k - 3].m) + 1, 4);
        last.m = target; real[k - 2].m = StepBelow(target); real[k - 3].m = StepBelow(real[k - 2].m);
        return r;
    }
    // L4 · se corta: la voz calla a mitad del último compás (desde el tiempo 3); la nota anterior, seca
    static List<N> Cut(List<N> ns)
    {
        var r = ns.Where(x => x.s < 30).Select(x => x.Copy()).ToList(); var last = Real(r).Last();
        last.d = Math.Min(last.d, 0.5); last.v = Math.Min(127, last.v + 12); last.fin = true; return r;
    }
    // L9 · en la puerta: termina en Si, la sensible, que empuja a Do y no entra; la anterior baja desde Re
    static List<N> Door(List<N> ns)
    {
        var r = ns.Where(x => !(x.firma && x.bar == 7)).Select(x => x.Copy()).ToList(); var real = Real(r);
        var last = real.Last(); last.m = Nearest(last.m, new[] { 11 }, false);
        real[real.Count - 2].m = StepAbove(StepAbove(last.m)); return r;
    }
    // L5 · anticipa: la voz se adelanta al acorde siguiente: en el «y» del 4 del último compás canta Fa,
    // la raíz del IV con que vuelve el bucle (la casa nunca llega porque la voz ya se fue)
    static List<N> Anticipate(List<N> ns)
    {
        var r = ns.Where(x => !(x.firma && x.bar == 7)).Select(x => x.Copy()).ToList(); var real = Real(r);
        var last = real.Last();
        double at = 31.5;
        if (last.s >= at) { last.s = at; }
        else { last.d = Math.Max(0.25, at - last.s); last = new N { s = at, bar = 7, v = Math.Min(127, real.Last().v + 8), m = 0 }; r.Add(last); }
        last.d = 0.5; last.fin = true;
        last.m = Nearest(real.Last().m, new[] { 5 });
        r = r.OrderBy(x => x.s).ToList(); return r;
    }
    // L6 · fuera: la última nota es Fa♯ (la 4.ª aumentada, lidia), fuera de la escala
    static List<N> Outside(List<N> ns)
    {
        var r = ns.Select(x => x.Copy()).ToList(); var last = Real(r).Last();
        last.m = Nearest(last.m, new[] { 6 }); last.blue = true; FixSignatures(r); return r;
    }
    // L8 · todo a la vez: nunca descansa + pregunta (sube a Re) + anticipa (Fa); el bajo empuja (en la página)
    static List<N> Everything(List<N> ns)
    {
        var r = NeverRests(ns);
        r = r.Where(x => !(x.firma && x.bar == 7)).ToList(); var real = Real(r);
        int k = real.Count;
        int target = NearestAtOrAbove(Math.Max(real[k - 2].m, real[k - 3].m) + 1, 2);
        real[k - 1].m = target; real[k - 2].m = StepBelow(target); real[k - 3].m = StepBelow(real[k - 2].m);
        return Anticipate(r);
    }

    static int RootOctave(List<P.Note> planned)
    {
        int lowMidi = (MinOct + 1) * 12, highMidi = (MaxOct + 1) * 12 + 11, lo = int.MaxValue, hi = int.MinValue;
        foreach (var n in planned) { int rel = P.DegreeToMidi(Major, 0, n.degree); lo = Math.Min(lo, rel); hi = Math.Max(hi, rel); }
        if (lo > hi) { lo = 0; hi = 0; }
        double center = (lowMidi + highMidi) / 2.0, bestOver = double.MaxValue, bestDist = double.MaxValue;
        int best = (MinOct + MaxOct) / 2;
        for (int o = MinOct - 3; o <= MaxOct + 1; o++)
        {
            int root = (o + 1) * 12;
            double over = Math.Max(0, lowMidi - (root + lo)) + Math.Max(0, (root + hi) - highMidi);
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

    static int Main()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..");
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "cartas.json")));
        var levers = new Dictionary<string, Func<List<N>, List<N>>>
        {
            ["Home"] = x => x, ["NeverRests"] = NeverRests, ["NoHome"] = NoHome, ["Question"] = Question,
            ["Cut"] = Cut, ["Door"] = Door, ["Anticipate"] = Anticipate, ["Outside"] = Outside, ["Everything"] = Everything,
        };
        var outp = new Dictionary<string, object>();
        string[] names = { "Do", "Do#", "Re", "Mib", "Mi", "Fa", "Fa#", "Sol", "Lab", "La", "Sib", "Si" };
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            var s = new P.Settings();
            foreach (var kv in c.GetProperty("fs").EnumerateObject()) Set(s, kv.Name, kv.Value.GetDouble());
            int seed = c.GetProperty("seed").GetInt32();
            var planned = P.Plan(s.Clone(), seed, 8, Major, (bar, beat) => Deg[(int)Math.Floor(beat / 4 + 1e-9) % 4],
                (bar, beat) => Pcs[(int)Math.Floor(beat / 4 + 1e-9) % 4]);
            int root = (RootOctave(planned) + 1) * 12;
            var home = planned.Select(n => new N { s = n.beat, d = n.dur, m = P.DegreeToMidi(Major, root, n.degree) + n.alter, v = n.velocity,
                bar = n.bar, fin = n.phraseEnd, firma = n.signature, slur = n.slur, blue = n.blue }).ToList();
            string id = c.GetProperty("id").GetString();
            foreach (var kv in levers)
            {
                var ns = kv.Value(home);
                outp[id + "|RR|" + kv.Key] = new { figure = s.figure.ToString(), notes = ns.Select(x => new { x.s, x.d, x.m, x.v, x.bar, x.fin, x.firma, x.slur, x.blue }) };
                var homeTail = string.Join(" ", home.Where(x => x.bar >= 6 && !x.firma).Select(x => names[Pc(x.m)]));
                var tail = string.Join(" ", ns.Where(x => x.bar >= 6 && !x.firma).Select(x => names[Pc(x.m)]));
                int changed = ns.Count(x => !home.Any(h => Math.Abs(h.s - x.s) < 1e-6 && h.m == x.m && Math.Abs(h.d - x.d) < 1e-6));
                if (kv.Key != "Home") Console.WriteLine($"{id,-9}{kv.Key,-11} cambian {changed,2} · c7–8: {tail}");
                else Console.WriteLine($"{id,-9}Home        c7–8: {homeTail}");
            }
        }
        File.WriteAllText(Path.Combine(dir, "notas2.json"), JsonSerializer.Serialize(outp, new JsonSerializerOptions { IncludeFields = true }));
        return 0;
    }
}
