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
    /// the reference: same order of steps, same list order, stable sorts. Parity harness:
    /// <c>…/2026-12-01-v7x-pruebas/paridad/</c>.
    /// </summary>
    public static class BassAnswerPlanner
    {
        public const double Eps = 1e-6;

        /// <summary>Arch = eighths root, 3rd, 5th, octave and back (the reference, ear
        /// page X of V7). Walk = quarters root, 3rd, 5th and a half-step approach to
        /// the next root. Phrases = the card's Phrases mode (BassPhrasePlanner) inside
        /// the window. Echo = the rhythm the voice just sang in its bars, on chord
        /// tones (needs <see cref="Context.call"/>; without a call, the arch).</summary>
        public enum Phrase { Arch = 0, Walk = 1, Phrases = 2, Echo = 3 }

        /// <summary>Inside a drum fill the answer keeps playing, goes silent, or holds
        /// one fixed note (the root).</summary>
        public enum FillMode { Play = 0, Rest = 1, Pedal = 2 }

        /// <summary>MGP-BAND-CONNECTION-4 (R4-3): the pitches of the echo. Voice = the
        /// ladder that follows the voice (V7x). Arch = the arch's notes on the voice's
        /// rhythm (ear page T, 2026-12-08). Auto = Arch when the call is flat (it
        /// changes note in less than <see cref="FlatCallChangeRate"/> of its steps),
        /// else Voice.</summary>
        public enum EchoContour { Voice = 0, Arch = 1, Auto = 2 }

        /// <summary>A call that changes note less often than this is flat: the Grito
        /// 33 %, the Balada 88 % (research/2026-12-07-conexion-r4-pruebas).</summary>
        public const double FlatCallChangeRate = 0.5;

        /// <summary>How often the call changes note, 0..1 (0 for fewer than two notes).</summary>
        public static double ChangeRate(IReadOnlyList<BNote> call)
        {
            if (call == null || call.Count < 2) return 0;
            int moves = 0;
            for (int i = 1; i < call.Count; i++) if (call[i].m != call[i - 1].m) moves++;
            return moves / (double)(call.Count - 1);
        }

        /// <summary>A bass note in beats and MIDI.</summary>
        public sealed class BNote
        {
            public double s, d;
            public int m, v;
            public bool dead, push;
            // marks: part of the answer / cut by a window
            public bool ans, cut;
            /// <summary>Bar of the note inside its window (answer notes only).</summary>
            public int wb;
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
            /// <summary>Phrase.Echo: the voice as it sounds, in time order.</summary>
            public List<BNote> call = new List<BNote>();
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
            /// <summary>The bar of the window from which the octave applies (0 = all of it;
            /// 1 = bar 3 low, bar 4 high).</summary>
            public int octaveFrom;
            public FillMode fill;
            /// <summary>Echo only. Voice (default) = V7x, byte-identical.</summary>
            public EchoContour echoContour;
            /// <summary>Velocity on the beat; what exceeds 100 is added to Phrases and Echo.
            /// velOff = off-beat (arch), passing notes and the fill's fixed note.</summary>
            public int vel, velOff;

            public static Options Default => new Options
            { phrase = Phrase.Arch, phraseBars = 4, from = 2, bars = 2, vel = 110, velOff = 94 };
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
            int gain = o.vel - 100;
            int Vcl(int v) => Math.Max(1, Math.Min(127, v));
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
                int Wb(double s) => (int)Math.Floor((s - w.ws) / bpb + Eps);   // bar inside the window
                void Add(double s, double d, int off, int v)
                    => A.Add(new BNote { s = s, d = d, m = ChordAt(s).root + off, v = v, ans = true, wb = Wb(s) });

                // echo: the rhythm of the call (the voice's bars, `from` bars earlier; the note the
                // voice pushed to the moved edge counts). No call = the arch.
                double sh = o.from * (double)bpb;
                var call = o.phrase == Phrase.Echo
                    ? (ctx.call ?? new List<BNote>()).Where(n => n.s + sh >= w.s - Eps && n.s + sh < w.we - Eps).ToList()
                    : new List<BNote>();
                // the chord that SOUNDS at s: inside [at, nominal) of a pushed change it is the new one
                Chord Sounding(double s)
                {
                    foreach (var p in pushed) if (s >= p.at - Eps && s < p.nominal - Eps) return ChordAt(p.nominal);
                    return ChordAt(s);
                }
                var ph = o.phrase == Phrase.Echo && call.Count == 0 ? Phrase.Arch : o.phrase;

                if (ph == Phrase.Phrases)
                {
                    foreach (var n in ctx.phr ?? new List<BNote>())
                        if (n.s >= w.ws - Eps && n.s < w.we - Eps)
                            A.Add(new BNote { s = n.s, d = Math.Min(n.d, w.we - n.s), m = n.m, v = Vcl(n.v + gain), ans = true, dead = n.dead, wb = Wb(n.s) });
                }
                else if (ph == Phrase.Echo)
                {
                    // chord tones as a ladder: 5th below, root, 3rd, 5th, octave, 3rd above; one step
                    // up or down with the voice, closing on the root
                    bool arch = o.echoContour == EchoContour.Arch ||
                                (o.echoContour == EchoContour.Auto && ChangeRate(call) < FlatCallChangeRate - Eps);
                    int idx = 1, j = 0, prevBar = -1;
                    for (int i = 0; i < call.Count; i++)
                    {
                        var n = call[i];
                        if (i > 0) idx = Math.Max(0, Math.Min(5, idx + Math.Sign(n.m - call[i - 1].m)));
                        if (i == call.Count - 1) idx = 1;
                        double s = n.s + sh;
                        var c = Sounding(s);
                        int off;
                        if (arch)
                        {
                            // the voice's rhythm, the bass's own drawing: the arch restarts
                            // on every bar and the window closes on the root
                            int bar = (int)Math.Floor(s / bpb + Eps);
                            if (bar != prevBar) { j = 0; prevBar = bar; }
                            var R = new[] { 0, c.third, c.fifth, 12, c.fifth, c.third, 0, -5 };
                            off = i == call.Count - 1 ? 0 : R[j % R.Length];
                            j++;
                        }
                        else
                        {
                            var L = new[] { -5, 0, c.third, c.fifth, 12, 12 + c.third };
                            off = L[idx];
                        }
                        A.Add(new BNote { s = s, d = Math.Min(n.d, w.we - s), m = c.root + off,
                                          v = Vcl(Math.Max(70, Math.Min(110, n.v)) + gain), ans = true, wb = Wb(s) });
                    }
                }
                else
                {
                    for (int bar = (int)Math.Round(w.ws / bpb); bar * bpb < w.we - Eps; bar++)
                    {
                        double t0 = bar * (double)bpb;
                        var c = ChordAt(t0);
                        if (ph == Phrase.Walk)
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
                if (o.octave != 0) foreach (var x in A) if (x.wb >= o.octaveFrom) x.m += o.octave;
                // the drum fill: the answer goes silent (Rest) or holds one fixed note, the root (Pedal)
                if (o.fill != FillMode.Play)
                    foreach (var f in ctx.fills ?? new List<Fill>())
                    {
                        A = A.Where(x => !(x.s >= f.s - Eps && x.s < f.e - Eps)).ToList();
                        foreach (var x in A) if (x.s < f.s - Eps && x.s + x.d > f.s + Eps) x.d = f.s - x.s;
                        if (o.fill == FillMode.Pedal)
                        {
                            double ps = Math.Max(f.s, w.s), pe = Math.Min(f.e, w.e);
                            if (pe - ps >= 0.25 - Eps)
                                A.Add(new BNote { s = ps, d = pe - ps, m = ChordAt(ps).root, v = o.velOff, ans = true });
                        }
                    }
                A = A.Where(x => x.d >= 0.05 - Eps).ToList();
                outNotes.AddRange(A);
            }
            return bas.Concat(outNotes).OrderBy(x => x.s).ToList();   // stable, like the reference
        }
    }
}
