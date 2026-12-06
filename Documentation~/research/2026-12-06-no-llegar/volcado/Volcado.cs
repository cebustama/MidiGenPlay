// MGP-MEL-OPEN-1 («conservar el no llegar»): las 5 cartas de melodía del juego (cartas.json, copiado de la
// prueba V7) por el MelodyFigurePlanner REAL, con los cuatro finales (Home, Open, ChordRoot, Hanging), sobre
// el Ōdō shinkō IV–V–iii–vi (tríadas y con séptimas) y la Axis I–V–vi–IV como referencia. Un acorde por compás,
// 8 compases. Escribe notas.json. Uso: dotnet run -c Release
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;

static class Volcado
{
    record Prog(string id, string name, int[] deg, int[][] pcs);
    static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
    static readonly Prog[] Progs = {
        new("RR", "IV–V–iii–vi", new[] { 3, 4, 2, 5 }, new[] { new[] { 5, 9, 0 }, new[] { 7, 11, 2 }, new[] { 4, 7, 11 }, new[] { 9, 0, 4 } }),
        new("RR7", "IVmaj7–V7–iiim7–vim7", new[] { 3, 4, 2, 5 }, new[] { new[] { 5, 9, 0, 4 }, new[] { 7, 11, 2, 5 }, new[] { 4, 7, 11, 2 }, new[] { 9, 0, 4, 7 } }),
        new("AXIS", "I–V–vi–IV", new[] { 0, 4, 5, 3 }, new[] { new[] { 0, 4, 7 }, new[] { 7, 11, 2 }, new[] { 9, 0, 4 }, new[] { 5, 9, 0 } }),
    };
    const int MinOct = 4, MaxOct = 5;

    static int RootOctave(List<P.Note> planned, int[] iv, int rootPc)
    {   // copia de MelodyTrackComposer.ChooseFigureRootOctave (vive en un archivo con Unity), como en V7
        int lowMidi = (MinOct + 1) * 12, highMidi = (MaxOct + 1) * 12 + 11, lo = int.MaxValue, hi = int.MinValue;
        foreach (var n in planned) { int rel = P.DegreeToMidi(iv, 0, n.degree); lo = Math.Min(lo, rel); hi = Math.Max(hi, rel); }
        if (lo > hi) { lo = 0; hi = 0; }
        double center = (lowMidi + highMidi) / 2.0, bestOver = double.MaxValue, bestDist = double.MaxValue;
        int best = (MinOct + MaxOct) / 2;
        for (int o = MinOct - 3; o <= MaxOct + 1; o++)
        {
            int root = (o + 1) * 12 + rootPc;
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
        var outp = new Dictionary<string, object>();
        int same = 0, total = 0;
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            var s = new P.Settings();
            foreach (var kv in c.GetProperty("fs").EnumerateObject()) Set(s, kv.Name, kv.Value.GetDouble());
            int seed = c.GetProperty("seed").GetInt32();
            foreach (var pr in Progs)
            {
                List<int> homeMidi = null;
                foreach (P.Ending e in Enum.GetValues(typeof(P.Ending)))
                {
                    var st = s.Clone(); st.ending = e;
                    var planned = P.Plan(st, seed, 8, Major, (bar, beat) => pr.deg[(int)Math.Floor(beat / 4 + 1e-9) % 4],
                        (bar, beat) => pr.pcs[(int)Math.Floor(beat / 4 + 1e-9) % 4]);
                    // la octava se elige con el plan Home, como si la carta fuera la misma: solo cambia el final
                    if (e == P.Ending.Home) homeMidi = new List<int> { (RootOctave(planned, Major, 0) + 1) * 12 };
                    int rootMidi = homeMidi[0];
                    var notes = planned.Select(n => new
                    {
                        s = n.beat, d = n.dur, m = P.DegreeToMidi(Major, rootMidi, n.degree) + n.alter, v = n.velocity,
                        bar = n.bar, fin = n.phraseEnd, firma = n.signature, slur = n.slur, blue = n.blue
                    }).ToList();
                    outp[c.GetProperty("id").GetString() + "|" + pr.id + "|" + e] = new { figure = st.figure.ToString(), prog = pr.name, notes };
                    var last = notes.Last(x => !x.firma);
                    if (e != P.Ending.Home)
                    {
                        total++;
                        var home = (IEnumerable<dynamic>)((dynamic)outp[c.GetProperty("id").GetString() + "|" + pr.id + "|Home"]).notes;
                        var a = string.Join(",", home.Select(x => (int)x.m)); var b = string.Join(",", notes.Select(x => x.m));
                        if (a == b) same++;
                    }
                    Console.WriteLine($"{c.GetProperty("id").GetString(),-9}{pr.id,-5}{e,-10} {notes.Count,3} notas, última {Name(last.m)} ({last.m})");
                }
            }
        }
        File.WriteAllText(Path.Combine(dir, "notas.json"), JsonSerializer.Serialize(outp));
        Console.WriteLine($"variantes idénticas a Home: {same} de {total}");
        return 0;
    }
    static string Name(int m) => new[] { "Do", "Do#", "Re", "Mib", "Mi", "Fa", "Fa#", "Sol", "Lab", "La", "Sib", "Si" }[m % 12] + (m / 12 - 1);
}
