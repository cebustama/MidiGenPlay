// CANTO-1: (1) las figuras de antes dan lo mismo que la versión anterior; (2) sin vuelta, la regla del motor es la línea que oyó Claudio.
using System; using System.IO; using System.Linq; using System.Text.Json; using NUnit.Framework;
using P = MidiGenPlay.Composition.MelodyFigurePlanner; using V = MidiGenPlay.Anterior.MelodyFigurePlanner;
public class ParidadCanto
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
    [Test] public void LaRegla_ComoLaPagina()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "canto.json")));
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            var s = new P.Settings { figure = P.Figure.Rule, ruleTurn = false, ruleStep = c.GetProperty("step").GetInt32(), ruleBurst = c.GetProperty("burst").GetInt32() };
            var a = P.Plan(s, 1, 8, Maj, (b, t) => 0); var q = c.GetProperty("n").EnumerateArray().Select(x => x.EnumerateArray().Select(y => y.GetDouble()).ToArray()).ToList();
            Assert.That(a.Count, Is.EqualTo(q.Count), c.GetProperty("id").GetString());
            for (int i = 0; i < q.Count; i++) Assert.That(Math.Abs(a[i].beat - q[i][0]) < 1e-6 && Math.Abs(a[i].dur - q[i][1]) < 1e-6 && a[i].degree == q[i][2], $"{c.GetProperty("id")} nota {i}: {a[i].beat},{a[i].dur},{a[i].degree} vs {string.Join(",", q[i])}");
            TestContext.Progress.WriteLine($"{c.GetProperty("id")}: {q.Count} notas iguales");
        }
    }
}
