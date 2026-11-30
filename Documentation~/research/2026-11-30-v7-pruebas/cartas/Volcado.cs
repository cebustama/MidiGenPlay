// Volcado: las 5 cartas de melodía del juego (cartas.json, de cartas.py) por el MelodyFigurePlanner REAL,
// sobre las progresiones de la página de V7, con el ajuste al acorde (CHORDFIT) como en MelodyTrackComposer.
// Escribe cartas-notas.json. Uso: dotnet run -c Release
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;

static class Volcado
{
    record Prog(string id, int tonicPc, int[] scale, int[] deg, int[][] pcs);
    static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 }, Aeolian = { 0, 2, 3, 5, 7, 8, 10 };
    static readonly Prog[] Progs = {
        new("POP", 0, Major, new[] { 0, 4, 5, 3 }, new[] { new[] { 0, 4, 7 }, new[] { 7, 11, 2 }, new[] { 9, 0, 4 }, new[] { 5, 9, 0 } }),
        new("MIN", 9, Aeolian, new[] { 0, 5, 2, 6 }, new[] { new[] { 0, 3, 7 }, new[] { 8, 0, 3 }, new[] { 3, 7, 10 }, new[] { 10, 2, 5 } }),
        new("IIVI", 0, Major, new[] { 1, 4, 0, 0 }, new[] { new[] { 2, 5, 9, 0 }, new[] { 7, 11, 2, 5 }, new[] { 0, 4, 7, 11 }, new[] { 0, 4, 7, 11 } }),
    };
    // Banda de registro de la voz para elegir la octava (D-MELFIG-7): MIDI 60..83 (octavas 4–5). Aproximación.
    const int MinOct = 4, MaxOct = 5;

    static int RootOctave(List<P.Note> planned, int[] iv, int rootPc)
    {   // copia de MelodyTrackComposer.ChooseFigureRootOctave (que vive en un archivo con Unity)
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
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            var s = new P.Settings();
            foreach (var kv in c.GetProperty("fs").EnumerateObject()) Set(s, kv.Name, kv.Value.GetDouble());
            int seed = c.GetProperty("seed").GetInt32();
            foreach (var pr in Progs)
            {
                var planned = P.Plan(s.Clone(), seed, 8, pr.scale, (bar, beat) => pr.deg[(int)Math.Floor(beat / 4 + 1e-9) % 4],
                    (bar, beat) => pr.pcs[(int)Math.Floor(beat / 4 + 1e-9) % 4]);
                int rootMidi = (RootOctave(planned, pr.scale, pr.tonicPc) + 1) * 12 + pr.tonicPc;
                outp[c.GetProperty("id").GetString() + "|" + pr.id] = new
                {
                    figure = s.figure.ToString(), rootMidi,
                    notes = planned.Select(n => new
                    {
                        s = n.beat, d = n.dur, m = P.DegreeToMidi(pr.scale, rootMidi, n.degree) + n.alter, v = n.velocity,
                        bar = n.bar, fin = n.phraseEnd, firma = n.signature, slur = n.slur, blue = n.blue
                    }).ToList()
                };
            }
        }
        File.WriteAllText(Path.Combine(dir, "cartas-notas.json"), JsonSerializer.Serialize(outp));
        foreach (var kv in outp) Console.WriteLine(kv.Key + " " + ((dynamic)kv.Value).figure + " " + ((dynamic)kv.Value).notes.Count + " notas");
        return 0;
    }
}
