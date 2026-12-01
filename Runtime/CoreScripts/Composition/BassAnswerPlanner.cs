using System;
using System.Collections.Generic;
using System.Linq;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// V7x (MGP-BASS-ANSWER-1) — the bass answers the voice. When the melody
    /// leaves turns (<c>MelodyListenSettings.turnsWithBass</c>: it sings bars 1–2 of
    /// every 4-bar phrase and is silent in bars 3–4), the bass drops what its card
    /// played in that window and answers with a phrase of its own: call and response.
    /// A pure post-process over the notes the bass already composed. No Unity, no rng.
    ///
    /// Port 1:1 of <c>Documentation~/research/2026-12-01-v7x-pruebas/answer.js</c>,
    /// the reference: same order of steps, same list order, stable sorts. The
    /// page-only variants ("echo", "simplify") are not ported. Parity harness:
    /// <c>…/2026-12-01-v7x-pruebas/paridad/</c>.
    /// </summary>
    public static class BassAnswerPlanner
    {
        public const double Eps = 1e-6;

        /// <summary>Arch = eighths root, 3rd, 5th, octave and back (the reference, ear
        /// page X of V7). Walk = quarters root, 3rd, 5th and a half-step approach to
        /// the next root. Phrases = the card's Phrases mode (BassPhrasePlanner) inside
        /// the window.</summary>
        public enum Phrase { Arch = 0, Walk = 1, Phrases = 2 }

        /// <summary>A bass note in beats and MIDI.</summary>
        public sealed class BNote
        {
            public double s, d;
            public int m, v;
            public bool dead, push;
            // marks: part of the answer / cut by a window
            public bool ans, cut;
            /// <summary>C# only: index of the composed note this came from (-1 = new).</summary>
            public int src = -1;
            public BNote Clone() => (BNote)MemberwiseClone();
        }

        /// <summary>A chord of the part: where it is WRITTEN, its root as MIDI in the
        /// bass's octave, its third and fifth as semitones from the root, its pitch class.</summary>
        public struct Chord { public double start; public int root, third, fifth, pc; }

        /// <summary>The part of a harmonic-rhythm plan entry the answer reads.</summary>
        public struct Step { public double nominal, at, ant; }

        public struct Fill { public double s, e; }

        public sealed class Context
        {
            public int bpb = 4;
            /// <summary>Length of the part in beats.</summary>
            public double len;
            public List<Chord> chords = new List<Chord>();
            public List<Step> plan = new List<Step>();
            public List<Fill> fills = new List<Fill>();
            /// <summary>Phrase.Phrases: BassPhrasePlanner's notes for the whole part.</summary>
            public List<BNote> phr = new List<BNote>();
        }

        /// <summary>The resolved options (answer.js ANSWER_DEF).</summary>
        public struct Options
        {
            public Phrase phrase;
            /// <summary>The melody's phrase, the first bar of the window inside it (0 = bar 1)
            /// and how many bars the answer lasts.</summary>
            public int phraseBars, from, bars;
            /// <summary>Semitones added to the answer (12 = an octave up).</summary>
            public int octave;
            /// <summary>The answer is silent inside a drum fill.</summary>
            public bool yieldFill;
            public int vel, velOff;

            public static Options Default => new Options
            { phrase = Phrase.Arch, phraseBars = 4, from = 2, bars = 2, vel = 100, velOff = 84 };
        }

        /// <summary>The turns a melody leaves, published before any track composes
        /// (<c>GenContext.melodyTurns</c>): its phrase, the first silent bar inside it
        /// (0 = bar 1) and how many bars it stays silent.</summary>
        public struct Turns { public int phraseBars, from, bars; }

        static bool Near(double a, double b) => Math.Abs(a - b) < Eps;

        struct Win { public double ws, we, s, e; }

        /// <summary>The bars (as [start, end) in beats) where the bass answers, before the
        /// push moves their edges. Empty when the answer cannot run (not 4/4).</summary>
        public static List<(double start, double end)> Windows(int bpb, double len, Options o)
        {
            var w = new List<(double, double)>();
            if (bpb != 4 || o.phraseBars <= 0 || o.bars <= 0) return w;
            for (int b0 = 0; b0 * bpb < len - Eps; b0 += o.phraseBars)
            {
                double ws = (b0 + o.from) * bpb, we = Math.Min(len, (b0 + o.from + o.bars) * (double)bpb);
                if (ws >= len - Eps) continue;
                w.Add((ws, we));
            }
            return w;
        }

        public static List<BNote> Answer(IReadOnlyList<BNote> baseIn, Context ctx, Options o)
        {
            int bpb = ctx.bpb > 0 ? ctx.bpb : 4;
            double len = ctx.len;
            var bas = baseIn.Select(n => n.Clone()).ToList();
            if (bpb != 4 || ctx.chords == null || ctx.chords.Count == 0) return bas;   // the melody's figure mode is 4/4
            var chords = ctx.chords;
            Chord ChordAt(double b)
            {
                var c = chords[0];
                foreach (var x in chords) if (x.start <= b + Eps) c = x;
                return c;
            }
            var pushed = (ctx.plan ?? new List<Step>()).Where(p => p.ant > 0).ToList();
            // windows: [ws, we) in whole bars; with a push each edge moves to where the change sounds
            var wins = new List<Win>();
            foreach (var (ws, we) in Windows(bpb, len, o))
            {
                var w = new Win { ws = ws, we = we, s = ws, e = we };
                foreach (var p in pushed) if (Near(p.nominal, ws)) { w.s = p.at; break; }
                foreach (var p in pushed) if (Near(p.nominal, we)) { w.e = p.at; break; }
                wins.Add(w);
            }
            var outNotes = new List<BNote>();
            foreach (var w in wins)
            {
                // the card's bass leaves the window: what starts inside goes, what crosses it is cut
                bas = bas.Where(n => !(n.s >= w.s - Eps && n.s < w.e - Eps)).ToList();
                foreach (var n in bas)
                    if (n.s < w.s - Eps && n.s + n.d > w.s + Eps) { n.d = w.s - n.s; n.cut = true; }
                bas = bas.Where(n => !(n.cut && n.d < 0.125 - Eps)).ToList();

                var A = new List<BNote>();
                void Add(double s, double d, int off, int v)
                    => A.Add(new BNote { s = s, d = d, m = ChordAt(s).root + off, v = v, ans = true });

                if (o.phrase == Phrase.Phrases)
                {
                    foreach (var n in ctx.phr ?? new List<BNote>())
                        if (n.s >= w.ws - Eps && n.s < w.we - Eps)
                            A.Add(new BNote { s = n.s, d = Math.Min(n.d, w.we - n.s), m = n.m, v = n.v, ans = true, dead = n.dead });
                }
                else
                {
                    for (int bar = (int)Math.Round(w.ws / bpb); bar * bpb < w.we - Eps; bar++)
                    {
                        double t0 = bar * (double)bpb;
                        var c = ChordAt(t0);
                        if (o.phrase == Phrase.Walk)
                        {
                            // quarters: root, 3rd, 5th and an approach a half step below the next root
                            var nx = ChordAt(((bar + 1) * (double)bpb) % len);
                            int t = nx.root;
                            while (t - c.root > 6) t -= 12;
                            while (c.root - t > 6) t += 12;
                            int ap = nx.pc != c.pc ? t - 1 - c.root : -5;
                            var offs = new[] { 0, c.third, c.fifth, ap };
                            for (int j = 0; j < 4; j++)
                                Add(t0 + j, 0.9, offs[j], j == 0 ? o.vel : j == 3 ? o.velOff + 10 : o.velOff + 4);
                        }
                        else
                        {
                            // arch (reference X): eighths root, 3rd, 5th, octave, 5th, 3rd, root, 5th below
                            var offs = new[] { 0, c.third, c.fifth, 12, c.fifth, c.third, 0, -5 };
                            for (int j = 0; j < 8; j++)
                                Add(t0 + j * 0.5, 0.45, offs[j], j % 2 != 0 ? o.velOff : o.vel);
                        }
                    }
                }
                // with a push: the note on the 1 of a pushed change inside the window moves to `at`
                // and what the answer had in [at, nominal) goes
                foreach (var p in pushed)
                {
                    if (!(p.nominal >= w.ws - Eps && p.nominal < w.we - Eps)) continue;
                    BNote n = null;
                    foreach (var x in A) if (Near(x.s, p.nominal)) { n = x; break; }
                    if (n == null) continue;
                    A = A.Where(x => x == n || !(x.s >= p.at - Eps && x.s < p.nominal - Eps)).ToList();
                    foreach (var x in A)
                        if (x != n && x.s < p.at - Eps && x.s + x.d > p.at + Eps) x.d = p.at - x.s;
                    n.d += n.s - p.at; n.s = p.at; n.push = true;
                }
                // the moved end edge: the card's pushed note (the 1 of the next bar) rules
                A = A.Where(x => x.s < w.e - Eps).ToList();
                foreach (var x in A) if (x.s + x.d > w.e + Eps) x.d = w.e - x.s;
                if (o.yieldFill)
                    foreach (var f in ctx.fills ?? new List<Fill>())
                    {
                        A = A.Where(x => !(x.s >= f.s - Eps && x.s < f.e - Eps)).ToList();
                        foreach (var x in A) if (x.s < f.s - Eps && x.s + x.d > f.s + Eps) x.d = f.s - x.s;
                    }
                if (o.octave != 0) foreach (var x in A) x.m += o.octave;
                A = A.Where(x => x.d >= 0.05 - Eps).ToList();
                outNotes.AddRange(A);
            }
            return bas.Concat(outNotes).OrderBy(x => x.s).ToList();   // stable, like the reference
        }
    }
}
