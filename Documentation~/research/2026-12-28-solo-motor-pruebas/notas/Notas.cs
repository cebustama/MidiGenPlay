using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json;
using MidiGenPlay.Composition; using P = MidiGenPlay.Composition.MelodyFigurePlanner; using S = MidiGenPlay.Composition.SoloCharacterPlanner;
// SOLO-3: lo que compone el SoloCharacterPlanner.cs real. Escribe ../motor.json (semillas 1 a 40) y resume 2.000 semillas por personaje.
class Notas {
    static void Main() {
        var M = new Dictionary<string, (int[] sc, int[] pr)> { ["eolico"] = (new[] { 0, 2, 3, 5, 7, 8, 10 }, new[] { 0, 5, 2, 6 }), ["dorico"] = (new[] { 0, 2, 3, 5, 7, 9, 10 }, new[] { 0, 3, 0, 3 }), ["mayor"] = (new[] { 0, 2, 4, 5, 7, 9, 11 }, new[] { 0, 4, 5, 3 }) };
        var o = new Dictionary<string, object>();
        foreach (S.Character k in Enum.GetValues(typeof(S.Character))) if (k != S.Character.Figure) foreach (var m in M) {
            var (sc, pr) = m.Value; var L = new List<object>(); int malos = 0; var dist = new HashSet<string>(); var nn = new List<int>(); var su = new List<double>(); var fu = new List<double>(); int lo = 99, hi = -99;
            for (int s = 1; s <= 2000; s++) {
                var n = S.Plan(k, s, 8, sc, (b, t) => pr[b % 4]);
                for (int i = 1; i < n.Count; i++) if (n[i-1].beat + n[i-1].dur > n[i].beat + 1e-9) malos++;
                if (n[^1].beat + n[^1].dur > 32 + 1e-9 || n.Where(x => x.bar > 3).Max(x => x.degree) < n.Where(x => x.bar < 4).Max(x => x.degree)) malos++;
                var x = n.Select(z => new object[] { z.beat, Math.Round(z.dur, 4), P.DegreeToMidi(sc, 60, z.degree), z.velocity, z.slur ? 1 : 0 }).ToList();
                dist.Add(JsonSerializer.Serialize(x)); nn.Add(n.Count); su.Add(n.Sum(z => z.dur) / 32); lo = Math.Min(lo, n.Min(z => P.DegreeToMidi(sc, 60, z.degree))); hi = Math.Max(hi, n.Max(z => P.DegreeToMidi(sc, 60, z.degree)));
                fu.Add(n.Where(z => ((z.degree - pr[z.bar % 4]) % 7 + 7) % 7 is not (0 or 2 or 4)).Sum(z => z.dur) / n.Sum(z => z.dur));
                if (s <= 40) L.Add(x);
            }
            o[k + "-" + m.Key] = L;
            Console.WriteLine($"{k,-9}{m.Key,-7} malos {malos} | distintos {dist.Count} de 2000 | notas {nn.Min()}-{nn.Max()} | suena {su.Average():P0} | fuera del acorde {fu.Average():P0} | {lo}..{hi}");
        }
        // Solos enteros: la línea no se pisa y en un canal nunca hay dos notas iguales a la vez (lo mismo que SoloCharacterPlannerTests).
        int mal = 0; var opt = new S.Options { characters = { S.Character.Floating, S.Character.Echo, S.Character.Funk, S.Character.Monster, S.Character.Gesture }, switches = true };
        foreach (var m in M.Values) for (int s = 1; s <= 2000; s++) {
            var x = S.Compose(opt, s, 8, m.sc, (b, t) => m.pr[(int)(t / 4 + 1e-9) % 4], null);
            for (int i = 1; i < x.line.Count; i++) if (x.line[i-1].beat + x.line[i-1].dur > x.line[i].beat + 1e-9) mal++;
            foreach (var g in x.line.Concat(x.extra).GroupBy(n => n.degree)) { var l = g.OrderBy(n => n.beat).ToList(); for (int i = 1; i < l.Count; i++) if (l[i-1].beat + l[i-1].dur > l[i].beat + 1e-9) mal++; }
        }
        Console.WriteLine($"solos enteros con cambio: {mal} fallos en 6000");
        if (Environment.GetCommandLineArgs().Contains("escribir")) File.WriteAllText("../motor.json", JsonSerializer.Serialize(o));
    }
}
