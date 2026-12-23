// SCAT-1 · melodías reales de Scat Cat (MelodyCardConfig_Swing, copiado el 2026-12-23) → ../melodias.js. Uso: dotnet run -c Release
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;
static class Volcado
{
    static readonly int[] Maj = { 0, 2, 4, 5, 7, 9, 11 }, Min = { 0, 2, 3, 5, 7, 8, 10 };
    static P.Settings Scat() => new P.Settings { figure = P.Figure.ZigZag, up = 2, down = 1, range = 1.5, density = .55, syncopation = .5, rests = .25,
        swing = 1, variation = .1, repeat = .05, crescendo = .5, signature = true, phraseBars = 4, period = 8, form = P.Form.QuestionAnswer, motifBars = 2, climax = true, blueNotes = .15, fitLength = true };
    static void Main()
    {
        var progs = new[] {
            (id: "mayor", sc: Maj, deg: new[] { 1, 4, 0, 5 }, pcs: new[] { new[] { 2, 5, 9, 0 }, new[] { 7, 11, 2, 5 }, new[] { 0, 4, 7, 11 }, new[] { 9, 0, 4, 7 } }),
            (id: "menor", sc: Min, deg: new[] { 1, 4, 0, 0 }, pcs: new[] { new[] { 2, 5, 8, 0 }, new[] { 7, 11, 2, 5 }, new[] { 0, 3, 7, 10 }, new[] { 0, 3, 7, 10 } }) };
        var all = new Dictionary<string, object>(); double perBar = 0; int N = 0;
        foreach (var g in progs)
            for (int seed = 1; seed <= 200; seed++)
            {
                var ns = P.Plan(Scat(), seed, 8, g.sc, (b, t) => g.deg[(int)Math.Floor(t / 4 + 1e-9) % 4], (b, t) => g.pcs[(int)Math.Floor(t / 4 + 1e-9) % 4]);
                perBar += ns.Count / 8.0; N++;
                if (seed <= 60) all[g.id + seed] = ns.Select(n => new { b = Math.Round(n.beat, 4), d = Math.Round(n.dur, 4), g = n.degree, a = n.alter, v = n.velocity, f = n.phraseEnd ? 1 : 0, s = n.signature ? 1 : 0 });
            }
        Console.WriteLine($"notas por compás: {perBar / N:0.00} en {N} melodías");
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "melodias.js"), "const MELODIAS = " + JsonSerializer.Serialize(all) + ";\nif (typeof module !== \"undefined\") module.exports = { MELODIAS };\n");
    }
}
