// Compara listen.js y answer.js (paridad/*-cases.json, de ../parity.js) con MelodyListenPlanner.cs y BassAnswerPlanner.cs.
using System; using System.IO; using System.Linq; using System.Text.Json; using System.Collections.Generic;
using MidiGenPlay.Composition;
using L = MidiGenPlay.Composition.MelodyListenPlanner;
using BA = MidiGenPlay.Composition.BassAnswerPlanner;

static class P
{
    static bool B(JsonElement o, string k) => o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
    static double D(JsonElement o, string k, double def) => o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : def;
    static string S(JsonElement o, string k) => o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    static string F(double s, double d, int m, int v) => $"{Math.Round(s, 6)}/{Math.Round(d, 6)}/{m}/{v}";

    static int Listen()
    {
        var doc = JsonDocument.Parse(File.ReadAllText("listen-cases.json"));
        int ok = 0, bad = 0;
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            var o = c.GetProperty("opt");
            var opt = L.Options.Default;
            opt.thr = D(o, "thr", 0.6);
            opt.breatheFill = B(o, "breatheFill"); opt.breatheChance = D(o, "breatheChance", 1); opt.seed = (int)D(o, "seed", 0);
            opt.land = B(o, "land"); opt.magnet = B(o, "magnet"); opt.hold = B(o, "hold");
            opt.antKick = S(o, "antKick") switch { "all" => L.KickAnticipation.All, "half" => L.KickAnticipation.Half, _ => L.KickAnticipation.Off };
            opt.dodgeSnare = B(o, "dodgeSnare"); opt.push = B(o, "push"); opt.lead = B(o, "lead"); opt.breath = B(o, "breath"); opt.fit = B(o, "fit");
            opt.pushAttack = (int)D(o, "pushAttack", 0); opt.pushGap = D(o, "pushGap", 0);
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
            var gs = string.Join(" ", got.Select(n => F(n.s, n.d, n.m, n.v)));
            var es = string.Join(" ", c.GetProperty("out").EnumerateArray().Select(n => F(n.GetProperty("s").GetDouble(), n.GetProperty("d").GetDouble(), n.GetProperty("m").GetInt32(), n.GetProperty("v").GetInt32())));
            if (gs == es) ok++;
            else { bad++; if (bad <= 5) Console.WriteLine($"FALLA listen {c.GetProperty("id")} {o}\n  JS {es}\n  C# {gs}"); }
        }
        Console.WriteLine($"paridad listen.js = MelodyListenPlanner.cs: {ok} iguales, {bad} distintos");
        return bad;
    }

    static int Answer()
    {
        var doc = JsonDocument.Parse(File.ReadAllText("answer-cases.json"));
        int ok = 0, bad = 0;
        foreach (var c in doc.RootElement.EnumerateArray())
        {
            var o = c.GetProperty("opt");
            var opt = BA.Options.Default;
            opt.phrase = S(o, "phrase") switch { "walk" => BA.Phrase.Walk, "phrases" => BA.Phrase.Phrases, "echo" => BA.Phrase.Echo, _ => BA.Phrase.Arch };
            opt.phraseBars = (int)D(o, "phraseBars", 4); opt.from = (int)D(o, "from", 2); opt.bars = (int)D(o, "bars", 2);
            opt.octave = (int)D(o, "octave", 0); opt.octaveFrom = (int)D(o, "octaveFrom", 0);
            opt.fill = S(o, "fill") switch { "rest" => BA.FillMode.Rest, "pedal" => BA.FillMode.Pedal, _ => BA.FillMode.Play };
            opt.vel = (int)D(o, "vel", 110); opt.velOff = (int)D(o, "velOff", 94);

            var bas = c.GetProperty("base").EnumerateArray().Select(n => new BA.BNote {
                s = n.GetProperty("s").GetDouble(), d = n.GetProperty("d").GetDouble(), m = n.GetProperty("m").GetInt32(),
                v = n.GetProperty("v").GetInt32(), dead = B(n, "dead"), push = B(n, "push") }).ToList();
            var x = c.GetProperty("ctx");
            var ctx = new BA.Context { bpb = x.GetProperty("bpb").GetInt32(), len = x.GetProperty("len").GetDouble() };
            foreach (var h in x.GetProperty("chords").EnumerateArray())
                ctx.chords.Add(new BA.Chord { start = h.GetProperty("start").GetDouble(), root = h.GetProperty("root").GetInt32(), third = h.GetProperty("third").GetInt32(), fifth = h.GetProperty("fifth").GetInt32(), pc = h.GetProperty("pc").GetInt32() });
            foreach (var p in x.GetProperty("plan").EnumerateArray())
                ctx.plan.Add(new BA.Step { nominal = p.GetProperty("nominal").GetDouble(), at = p.GetProperty("at").GetDouble(), ant = p.GetProperty("ant").GetDouble() });
            foreach (var f in x.GetProperty("fills").EnumerateArray())
                ctx.fills.Add(new BA.Fill { s = f.GetProperty("s").GetDouble(), e = f.GetProperty("e").GetDouble() });
            foreach (var n in x.GetProperty("phr").EnumerateArray())
                ctx.phr.Add(new BA.BNote { s = n.GetProperty("s").GetDouble(), d = n.GetProperty("d").GetDouble(), m = n.GetProperty("m").GetInt32(), v = n.GetProperty("v").GetInt32(), dead = B(n, "dead") });
            foreach (var n in x.GetProperty("call").EnumerateArray())
                ctx.call.Add(new BA.BNote { s = n.GetProperty("s").GetDouble(), d = n.GetProperty("d").GetDouble(), m = n.GetProperty("m").GetInt32(), v = n.GetProperty("v").GetInt32() });

            var got = BA.Answer(bas, ctx, opt);
            var gs = string.Join(" ", got.Select(n => F(n.s, n.d, n.m, n.v) + (n.ans ? "~" : "")));
            var es = string.Join(" ", c.GetProperty("out").EnumerateArray().Select(n => F(n.GetProperty("s").GetDouble(), n.GetProperty("d").GetDouble(), n.GetProperty("m").GetInt32(), n.GetProperty("v").GetInt32()) + (B(n, "ans") ? "~" : "")));
            if (gs == es) ok++;
            else { bad++; if (bad <= 5) Console.WriteLine($"FALLA answer {c.GetProperty("id")} {o}\n  JS {es}\n  C# {gs}"); }
        }
        Console.WriteLine($"paridad answer.js = BassAnswerPlanner.cs: {ok} iguales, {bad} distintos");
        return bad;
    }

    static int Main() => Listen() + Answer() == 0 ? 0 : 1;
}
