// SCAT-1: (1) runs = 0 da lo mismo que la versión anterior; (2) las carreras del motor son las del prototipo que oyó Claudio.
using System; using System.IO; using System.Linq; using System.Text.Json; using NUnit.Framework;
using P = MidiGenPlay.Composition.MelodyFigurePlanner; using V = MidiGenPlay.Anterior.MelodyFigurePlanner;
public class ParidadCarreras
{
    static readonly int[] Maj = { 0, 2, 4, 5, 7, 9, 11 }, Min = { 0, 2, 3, 5, 7, 8, 10 };
    static readonly int[][] PMaj = { new[] { 2, 5, 9, 0 }, new[] { 7, 11, 2, 5 }, new[] { 0, 4, 7, 11 }, new[] { 9, 0, 4, 7 } }, PMin = { new[] { 2, 5, 8, 0 }, new[] { 7, 11, 2, 5 }, new[] { 0, 3, 7, 10 }, new[] { 0, 3, 7, 10 } };
    static int I(double t) => (((int)Math.Floor(t / 4 + 1e-9) % 4) + 4) % 4;   // una nota de adorno puede empezar antes del compás 0
    [Test] public void Apagado_ComoLaVersionAnterior()
    {
        int n = 0; var r = new Random(3);
        for (int k = 0; k < 6000; k++)
        {
            var s = new P.Settings(); var v = new V.Settings();
            foreach (var f in typeof(V.Settings).GetFields())
            {
                object val = f.FieldType == typeof(bool) ? (object)(r.Next(2) == 0) : f.FieldType == typeof(double) ? (object)(f.Name == "range" ? 0.8 + r.NextDouble() : r.NextDouble() * (r.Next(2))) : f.FieldType.IsEnum ? (object)r.Next(Enum.GetValues(f.FieldType).Length)
                    : f.Name == "phraseBars" || f.Name == "motifBars" ? 1 + r.Next(4) : f.Name == "callBeats" ? 0 : r.Next(4);
                f.SetValue(v, f.FieldType.IsEnum ? Enum.ToObject(f.FieldType, val) : val); var g = typeof(P.Settings).GetField(f.Name); g.SetValue(s, g.FieldType.IsEnum ? Enum.ToObject(g.FieldType, val) : val);
            }
            int seed = r.Next(), bars = new[] { 4, 8, 12, 10 }[r.Next(4)]; bool mi = r.Next(2) == 0; var sc = mi ? Min : Maj; var pcs = mi ? PMin : PMaj; int[] deg = mi ? new[] { 1, 4, 0, 0 } : new[] { 1, 4, 0, 5 };
            var a = P.Plan(s, seed, bars, sc, (b, t) => deg[I(t)], (b, t) => pcs[I(t)]); var c = V.Plan(v, seed, bars, sc, (b, t) => deg[I(t)], (b, t) => pcs[I(t)]);
            Assert.That(a.Select(x => (x.beat, x.dur, x.degree, x.alter, x.velocity, x.bar, x.phraseEnd, x.signature, x.slur, x.blue, x.mode)), Is.EqualTo(c.Select(x => (x.beat, x.dur, x.degree, x.alter, x.velocity, x.bar, x.phraseEnd, x.signature, x.slur, x.blue, x.mode)))); n += a.Count;
        }
        TestContext.Progress.WriteLine($"apagado = anterior: 6000 casos, {n} notas");
    }
    [Test] public void Encendido_ComoElPrototipo()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "carreras.json"))); int ok = 0, notas = 0; var mal = new System.Collections.Generic.List<string>();
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            bool mi = c.GetProperty("modo").GetString() == "menor"; var sc = mi ? Min : Maj; var pcs = mi ? PMin : PMaj; int[] deg = mi ? new[] { 1, 4, 0, 0 } : new[] { 1, 4, 0, 5 };
            var s = new P.Settings { figure = P.Figure.ZigZag, up = 2, down = 1, range = 1.5, density = .55, syncopation = .5, rests = .25, swing = 1, variation = .1, repeat = .05, crescendo = .5, form = P.Form.QuestionAnswer, blueNotes = .15, fitLength = true,
                runs = 1, runEvery = c.GetProperty("cada").GetInt32() / 2, runApproach = c.GetProperty("cromatica").GetBoolean(),
                runGrid = c.GetProperty("rejilla").GetString() switch { "8" => P.RunGrid.Eighths, "3" => P.RunGrid.Triplets, _ => P.RunGrid.Mixed },
                runShape = c.GetProperty("forma").GetString() switch { "sube" => P.RunShape.Up, "baja" => P.RunShape.Down, "arco" => P.RunShape.Arch, _ => P.RunShape.Alternate } };
            var a = P.Plan(s, c.GetProperty("seed").GetInt32(), 8, sc, (b, t) => deg[I(t)], (b, t) => pcs[I(t)]); var q = c.GetProperty("n").EnumerateArray().Select(x => x.EnumerateArray().Select(y => y.GetDouble()).ToArray()).ToList();
            bool eq = a.Count == q.Count && a.Zip(q).All(z => Math.Abs(z.First.beat - z.Second[0]) < 1e-3 && Math.Abs(z.First.dur - z.Second[1]) < 2e-3 && z.First.degree == z.Second[2] && z.First.alter == z.Second[3] && z.First.velocity == z.Second[4]);
            if (eq) { ok++; notas += a.Count; } else mal.Add($"{c.GetProperty("modo")}{c.GetProperty("seed")} {s.runGrid} {s.runShape} {s.runEvery} {s.runApproach}: {string.Join(" ", a.Zip(q).Where(z => Math.Abs(z.First.beat - z.Second[0]) > 1e-3 || Math.Abs(z.First.dur - z.Second[1]) > 2e-3 || z.First.degree != z.Second[2] || z.First.alter != z.Second[3] || z.First.velocity != z.Second[4]).Take(2).Select(z => $"[{z.First.beat:0.###},{z.First.dur:0.###},{z.First.degree},{z.First.alter},{z.First.velocity} vs {string.Join(",", z.Second)}]"))} ({a.Count}/{q.Count})");
        }
        TestContext.Progress.WriteLine($"carreras = prototipo: {ok} casos, {notas} notas; distintos {mal.Count}"); Assert.That(mal, Is.Empty, string.Join("\n", mal.Take(6)));
    }
}
