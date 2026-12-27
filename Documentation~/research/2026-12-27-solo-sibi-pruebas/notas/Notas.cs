using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json;
using MidiGenPlay.Composition; using P = MidiGenPlay.Composition.MelodyFigurePlanner;
// 40 semillas de cada solo: elegir.py se queda con la más típica, no con la mejor.
class Notas {
    static void Main() {
        var canciones = new Dictionary<string, (int[] sc, int[] pr)> {
            ["eolico"] = (new[] { 0, 2, 3, 5, 7, 8, 10 }, new[] { 0, 5, 2, 6 }),
            ["dorico"] = (new[] { 0, 2, 3, 5, 7, 9, 10 }, new[] { 0, 3, 0, 3 }) };
        P.Settings Solo(double runs) => new P.Settings {
            figure = P.Figure.Sequence, direction = P.Direction.Arch, up = 1, down = 1, range = 1.2, density = .7, syncopation = .35, rests = .08,
            form = P.Form.QuestionAnswer, motifBars = 2, phraseBars = 4, climax = true, holds = .45, slides = .8, ending = P.Ending.Home, signature = false,
            randomFigure = true, runs = runs, runMix = runs > 0, runGrid = P.RunGrid.Eighths };
        var o = new Dictionary<string, object>();
        foreach (var c in canciones) foreach (var (nom, runs, heat) in new[] { ("sin", 0.0, 0), ("base", .5, 0), ("mucho", 1.0, 2) }) {
            var (sc, pr) = c.Value; var L = new List<object>();
            for (int s = 1; s <= 40; s++) {
                var st = Solo(runs); st.heat = heat;
                var n = P.Plan(st, s, 8, sc, (b, t) => pr[b % 4], (b, t) => new[] { 0, 2, 4 }.Select(k => sc[(pr[b % 4] + k) % 7]).ToArray());
                L.Add(n.Select(x => new object[] { Math.Round(x.beat, 6), Math.Round(x.dur, 6), P.DegreeToMidi(sc, 0, x.degree) + x.alter, x.velocity, x.slur ? 1 : 0 }).ToList());
            }
            o[c.Key + "-" + nom] = L;
        }
        File.WriteAllText("../figura.json", JsonSerializer.Serialize(o));
        Console.WriteLine("figura.json: " + string.Join(", ", o.Keys));
    }
}
