// MGP-MEL-MODO-1 · dos comprobaciones que no van a la suite de Unity: apagado = versión anterior, y C# = modo.js.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using NUnit.Framework;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;
using O = MidiGenPlay.Anterior.MelodyFigurePlanner;

public class Paridad
{
    static string Row(object n) => string.Join("|", new[] { "beat", "dur", "degree", "velocity", "bar", "phraseEnd", "signature", "alter", "slur", "blue" }
        .Select(f => Convert.ToString(n.GetType().GetField(f).GetValue(n), System.Globalization.CultureInfo.InvariantCulture)));

    [Test]
    public void Apagado_EsLaVersionAnterior()
    {
        var rnd = new Random(1);
        int[][] scales = { new[] { 0, 2, 4, 5, 7, 9, 11 }, new[] { 0, 2, 3, 5, 7, 9, 10 }, new[] { 0, 1, 3, 5, 7, 8, 10 }, new[] { 0, 2, 4, 6, 7, 9, 11 }, new[] { 0, 2, 4, 5, 7, 9, 10 }, new[] { 0, 3, 5, 7, 10 } };
        int notes = 0;
        for (int t = 0; t < 6000; t++)
        {
            var s = new P.Settings(); var o = new O.Settings();
            foreach (var f in typeof(O.Settings).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var g = typeof(P.Settings).GetField(f.Name); object v = f.GetValue(o);
                Assert.AreEqual(Convert.ToString(v), Convert.ToString(g.GetValue(s)), "mismo valor por defecto: " + f.Name);
                if (f.FieldType == typeof(bool)) { if (rnd.Next(3) == 0) v = rnd.Next(2) == 0; }
                else if (f.FieldType.IsEnum) { if (rnd.Next(2) == 0) v = Enum.GetValues(f.FieldType).GetValue(rnd.Next(Enum.GetValues(f.FieldType).Length)); }
                else if (f.FieldType == typeof(double)) { if (rnd.Next(3) == 0) v = f.Name == "range" ? 0.5 + rnd.NextDouble() * 1.5 : rnd.NextDouble(); }
                else if (rnd.Next(3) == 0) v = f.Name == "rise" ? rnd.Next(8) : 1 + rnd.Next(4);
                f.SetValue(o, v); g.SetValue(s, f.FieldType.IsEnum ? Enum.ToObject(g.FieldType, Convert.ToInt32(v)) : v);
            }
            var sc = scales[t % scales.Length]; var prog = Enumerable.Range(0, 4).Select(_ => rnd.Next(sc.Length)).ToArray();
            Func<int, double, int> root = (bar, beat) => prog[bar % 4];
            Func<int, double, int[]> pcs = t % 2 == 0 ? null : (bar, beat) => new[] { 0, 4, 7 }.Select(k => (sc[prog[bar % 4]] + k) % 12).ToArray();
            var a = O.Plan(o, t, 8, sc, root, pcs).Select(n => Row(n)).ToList(); var b = P.Plan(s, t, 8, sc, root, pcs).Select(n => Row(n)).ToList();
            CollectionAssert.AreEqual(a, b, "caso " + t); notes += a.Count;
        }
        Console.WriteLine($"apagado: 6000 casos, {notes} notas idénticas");
    }

    [Test]
    public void Resolve_EsElPrototipoOido()
    {
        string dir = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(dir, "modo-cases.json"))) dir = Path.GetDirectoryName(dir);
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "modo-cases.json")));
        int n = 0, bad = 0, notes = 0;
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            var p = c.GetProperty("p"); string S(string k) => p.GetProperty(k).GetString(); double D(string k) => p.GetProperty(k).GetDouble(); bool B(string k) => p.GetProperty(k).GetBoolean();
            string how = c.GetProperty("how").GetString();
            var s = new P.Settings
            {
                figure = S("figura") switch { "Escalera" => P.Figure.Staircase, "Zig-zag" => P.Figure.ZigZag, "Saltos" => P.Figure.Leaps, "Ola" => P.Figure.Wave, "Pedal" => P.Figure.Pedal, "Secuencia" => P.Figure.Sequence, _ => P.Figure.Walk },
                direction = S("direccion") switch { "sube" => P.Direction.Up, "baja" => P.Direction.Down, "arco" => P.Direction.Arch, _ => P.Direction.Valley },
                up = (int)D("sube"), down = (int)D("baja"), range = D("rango"), density = D("densidad"), syncopation = D("sincopa"), rests = D("silencios"), swing = D("swing"),
                variation = D("variacion"), postLeap = B("postSalto"), chordOnStrong = B("acordeFuerte"), cadence = B("cadencia"), repeat = D("repetir"), crescendo = D("crescendo"),
                signature = B("firma"), phraseBars = (int)D("frase"), period = (int)D("periodo"),
                modeColor = true, modeChance = 1, modeHold = false, modePair = P.ModePair.Resolve, modeClose = how != "resolve", modeEvery = how == "close" ? 0 : c.GetProperty("every").GetInt32(),
            };
            var esc = c.GetProperty("esc").EnumerateArray().Select(x => x.GetInt32()).ToArray(); var prog = c.GetProperty("prog").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            var got = P.Plan(s, (int)D("semilla"), 8, esc, (bar, beat) => prog[bar % prog.Length]).Select(x => $"{x.beat:R} {x.dur:R} {x.degree} {x.velocity}").ToList();
            var exp = c.GetProperty("notas").EnumerateArray().Select(x => $"{x[0].GetDouble():R} {x[1].GetDouble():R} {x[2].GetInt32()} {x[3].GetInt32()}").ToList();
            n++; notes += exp.Count;
            if (!got.SequenceEqual(exp) && ++bad <= 4) Console.WriteLine($"DIFF {S("figura")} {S("escala")} {S("progresion")} s{D("semilla")} {how}\n  C# {string.Join(", ", got.Except(exp))}\n  JS {string.Join(", ", exp.Except(got))}");
        }
        Console.WriteLine($"prototipo: {n} casos, {notes} notas, {bad} distintos"); Assert.AreEqual(0, bad);
    }

    // Lee las recetas de ../juego.json como el Banco (campo por nombre) y comprueba que A y B difieren.
    [Test]
    public void Bateria_CadaPruebaCambiaAlgo()
    {
        string dir = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(dir, "juego.json"))) dir = Path.GetDirectoryName(dir);
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "juego.json")));
        var M = new Dictionary<string, (int[] sc, int[] prog, int[][] q)>
        {
            ["MR3_Dorico_Tonica"] = (new[] { 0, 2, 3, 5, 7, 9, 10 }, new[] { 0 }, new[] { new[] { 0, 3, 7, 10 } }),
            ["MR3_Frigio_Tonica"] = (new[] { 0, 1, 3, 5, 7, 8, 10 }, new[] { 0 }, new[] { new[] { 0, 3, 7, 10 } }),
            ["MR3_Lidio_Tonica"] = (new[] { 0, 2, 4, 6, 7, 9, 11 }, new[] { 0 }, new[] { new[] { 0, 4, 7, 11 } }),
            ["MR3_Mixolidio_Tonica"] = (new[] { 0, 2, 4, 5, 7, 9, 10 }, new[] { 0 }, new[] { new[] { 0, 4, 7, 10 } }),
            ["Prog_Modal_Dorico_Vamp"] = (new[] { 0, 2, 3, 5, 7, 9, 10 }, new[] { 0, 0, 3, 3, 0, 0, 1, 3 }, new[] { new[] { 0, 3, 7, 10 }, new[] { 2, 5, 9, 0 }, null, new[] { 5, 9, 0, 3 } }),
        };
        foreach (var t in doc.RootElement.GetProperty("tests").EnumerateArray())
        {
            string Line(string k, out int modes)
            {
                string r = t.GetProperty(k).GetString(); var s = new P.Settings(); int seed = 7; (int[] sc, int[] prog, int[][] q) m = default;
                foreach (var tok in r.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries).Where(x => x.Contains('=')))
                {
                    var kv = tok.Split('=');
                    if (kv[0] == "progression") m = M[kv[1]];
                    if (kv[0] == "figseed") seed = int.Parse(kv[1]);
                    if (!kv[0].StartsWith("fig.")) continue;
                    var f = typeof(P.Settings).GetField(kv[0].Substring(4)); Assert.IsNotNull(f, tok);
                    f.SetValue(s, f.FieldType.IsEnum ? Enum.Parse(f.FieldType, kv[1]) : f.FieldType == typeof(bool) ? kv[1] == "1" : Convert.ChangeType(kv[1], f.FieldType, System.Globalization.CultureInfo.InvariantCulture));
                }
                var n = P.Plan(s, seed, 8, m.sc, (b, _) => m.prog[b % m.prog.Length], (b, _) => m.q[m.prog[b % m.prog.Length]]);
                modes = n.Count(x => x.mode);
                return string.Join(" ", n.Where(x => !x.signature).Select(x => $"{x.beat:0.##}:{x.degree}{(x.mode ? "*" : "")}/{x.dur:0.##}"));
            }
            string a = Line("a", out int ma), b = Line("b", out int mb);
            Console.WriteLine($"bat {t.GetProperty("n")} {t.GetProperty("title")}: notas del modo A {ma} · B {mb}\nbat   A {a}\nbat   B {b}");
            Assert.AreNotEqual(a, b); Assert.Greater(mb, 1);
        }
    }
}
