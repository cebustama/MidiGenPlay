// Compara listen.js (paridad/listen-cases.json, de ../parity.js) con MelodyListenPlanner.cs.
using System; using System.IO; using System.Linq; using System.Text.Json; using System.Collections.Generic;
using MidiGenPlay.Composition;
using L = MidiGenPlay.Composition.MelodyListenPlanner;

static class P
{
    static bool B(JsonElement o, string k) => o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
    static double D(JsonElement o, string k, double def) => o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : def;
    static string S(JsonElement o, string k) => o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    static int Main()
    {
        var doc = JsonDocument.Parse(File.ReadAllText("listen-cases.json"));
        int ok = 0, bad = 0;
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            var o = c.GetProperty("opt");
            var opt = L.Options.Default;
            opt.thr = D(o, "thr", 0.6);
            opt.breatheFill = B(o, "breatheFill"); opt.breatheChance = D(o, "breatheChance", 1); opt.seed = (int)D(o, "seed", 0);
            opt.land = B(o, "land"); opt.reinforce = B(o, "reinforce"); opt.magnet = B(o, "magnet"); opt.hold = B(o, "hold");
            opt.antKick = S(o, "antKick") switch { "all" => L.KickAnticipation.All, "half" => L.KickAnticipation.Half, _ => L.KickAnticipation.Off };
            opt.dodgeSnare = B(o, "dodgeSnare"); opt.push = B(o, "push"); opt.lead = B(o, "lead"); opt.breath = B(o, "breath"); opt.fit = B(o, "fit");
            opt.band = S(o, "band") switch { "avoid" => L.BandHits.Avoid, "double" => L.BandHits.Double, "doubleTurn" => L.BandHits.DoubleTurn, _ => L.BandHits.Ignore };
            opt.stab = B(o, "stab"); opt.turns = B(o, "turns");

            var notes = c.GetProperty("notes").EnumerateArray().Select((n, i) => new L.LNote {
                s = n.GetProperty("s").GetDouble(), d = n.GetProperty("d").GetDouble(), m = n.GetProperty("m").GetInt32(),
                v = n.GetProperty("v").GetInt32(), bar = n.GetProperty("bar").GetInt32(), fin = B(n, "fin"), firma = B(n, "firma"), src = i }).ToList();
            var b = c.GetProperty("band");
            var band = new L.Band { bpb = b.GetProperty("bpb").GetInt32() };
            foreach (var a in b.GetProperty("acc").EnumerateArray())
                band.acc.Add(new L.Acc { b = a.GetProperty("b").GetDouble(), w = a.GetProperty("w").GetDouble(), fill = B(a, "fill"), k = B(a, "k"), sn = B(a, "sn"), cr = B(a, "cr") });
            foreach (var f in b.GetProperty("fills").EnumerateArray())
                band.fills.Add(new L.Fill { s = f.GetProperty("s").GetDouble(), e = f.GetProperty("e").GetDouble() });
            foreach (var x in b.GetProperty("claims").EnumerateArray()) band.claims.Add(x.GetDouble());
            foreach (var p in b.GetProperty("plan").EnumerateArray())
                band.plan.Add(new L.Step { nominal = p.GetProperty("nominal").GetDouble(), at = p.GetProperty("at").GetDouble(), ant = p.GetProperty("ant").GetDouble(), breath = p.GetProperty("breath").GetDouble() });
            var table = b.GetProperty("pcs").EnumerateArray().Select(x => (t: x.GetProperty("t").GetDouble(), pcs: x.GetProperty("pcs").EnumerateArray().Select(y => y.GetInt32()).ToArray())).ToList();
            band.pcsAt = beat => { var k = table[0].pcs; foreach (var s in table) if (s.t <= beat + 1e-6) k = s.pcs; return k; };

            var got = L.Listen(notes, band, opt);
            var exp = c.GetProperty("out").EnumerateArray().ToList();
            string F(double s, double d, int m, int v) => $"{Math.Round(s, 6)}/{Math.Round(d, 6)}/{m}/{v}";
            var gs = string.Join(" ", got.Select(n => F(n.s, n.d, n.m, n.v)));
            var es = string.Join(" ", exp.Select(n => F(n.GetProperty("s").GetDouble(), n.GetProperty("d").GetDouble(), n.GetProperty("m").GetInt32(), n.GetProperty("v").GetInt32())));
            if (gs == es) ok++;
            else { bad++; if (bad <= 5) Console.WriteLine($"FALLA {c.GetProperty("id")} {o}\n  JS {es}\n  C# {gs}"); }
        }
        Console.WriteLine($"paridad listen.js = MelodyListenPlanner.cs: {ok} iguales, {bad} distintos");
        return bad == 0 ? 0 : 1;
    }
}
