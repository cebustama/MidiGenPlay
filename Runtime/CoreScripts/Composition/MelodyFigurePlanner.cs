using System;
using System.Collections.Generic;
using System.Linq;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-MEL-FIGURE-1 — melodies by FIGURE (staircase, zig-zag, leaps, wave,
    /// pedal, sequence, walk) over a cell rhythm, with the workshop's rules.
    ///
    /// A 1:1 port of <c>componer(p)</c> / <c>ritmo(p, r)</c> from the Taller de
    /// melodías (ALWTTT25/Docs/reference/taller-melodia/motor-canto.js), pinned by
    /// the parity harness in taller-melodia/paridad. Pure: no Unity, no ctx, no
    /// System.Random — mulberry32 seeded with <c>seed ^ fnv1a(salt)</c>, salts
    /// "mel" and "rit", exactly as the page. Change one side, change the other,
    /// and rerun the parity. The order of every random draw matters.
    ///
    /// Output is in scale DEGREES (unbounded: 7 = the tonic an octave up in a
    /// 7-note scale) and BEATS (quarter notes, 4/4 only: the cells sum to 4).
    /// The composer turns degrees into pitches (D-MELFIG-7: one base octave).
    /// The workshop's "Rise Up (exacto)" figure is not ported: it is the
    /// authored MelodyPattern_RiseUp asset the game already plays.
    /// </summary>
    public static class MelodyFigurePlanner
    {
        public const int BeatsPerBar = 4;

        public enum Figure { Staircase, ZigZag, Leaps, Wave, Pedal, Sequence, Walk }
        public enum Direction { Up, Down, Arch, Valley }
        public enum AtTop { Bounce, Octave }
        public enum RhythmMode { Cells, RiseUp }
        public enum PedalAnchor { Tonic, Fifth }

        /// <summary>The workshop's «Melodía nueva» controls (MEL_DEF defaults).</summary>
        [Serializable]
        public class Settings
        {
            public Figure figure = Figure.ZigZag;
            public int up = 2;                 // sube (grados)
            public int down = 1;               // baja (grados)
            public double range = 1.5;         // rango (octavas)
            public Direction direction = Direction.Up;
            public AtTop atTop = AtTop.Bounce;
            public RhythmMode rhythm = RhythmMode.Cells;
            public double density = 0.45;
            public double syncopation = 0.3;
            public double rests = 0.1;
            public double swing = 0;
            public double variation = 0.1;
            public bool postLeap = true;
            public bool chordOnStrong = true;
            public bool cadence = true;
            public double repeat = 0.05;
            public double crescendo = 0.5;
            public bool signature = true;
            public int phraseBars = 4;         // frase
            public int period = 8;             // periodo (Ola)
            public PedalAnchor pedal = PedalAnchor.Tonic;

            public Settings Clone() => (Settings)MemberwiseClone();
        }

        public struct Note
        {
            public double beat, dur;
            public int degree, velocity, bar;
            public bool phraseEnd, signature;
        }

        // ------------------------------------------------------------- azar
        /// <summary>FNV-1a over UTF-16 code units, as the page's <c>hash(s)</c> (returns int32).</summary>
        public static int Fnv1a(string s)
        {
            unchecked
            {
                uint h = 2166136261u;
                foreach (char c in s) { h ^= c; h *= 16777619u; }
                return (int)h;
            }
        }

        /// <summary>mulberry32, bit-exact with motor-voz.js.</summary>
        public sealed class Mulberry32
        {
            uint a;
            public Mulberry32(int seed) { a = (uint)seed; }
            public double Next()
            {
                unchecked
                {
                    a += 0x6D2B79F5u;
                    uint t = (a ^ (a >> 15)) * (1u | a);
                    t = (t + ((t ^ (t >> 7)) * (61u | t))) ^ t;
                    return (t ^ (t >> 14)) / 4294967296.0;
                }
            }
        }

        public static Mulberry32 RngOf(int seed, string salt) => new Mulberry32(seed ^ Fnv1a(salt));

        static T Pick<T>(Mulberry32 r, IReadOnlyList<T> items, IReadOnlyList<double> weights)
        {
            double t = 0; for (int i = 0; i < weights.Count; i++) t += weights[i];
            double x = r.Next() * t;
            for (int i = 0; i < items.Count; i++) { x -= weights[i]; if (x <= 0) return items[i]; }
            return items[items.Count - 1];
        }

        static int JsRound(double x) => (int)Math.Floor(x + 0.5);

        // ------------------------------------------------------------- escala
        /// <summary>The page's <c>gradoAMidi</c>.</summary>
        public static int DegreeToMidi(IReadOnlyList<int> scale, int tonicMidi, int g)
        {
            int L = scale.Count, oct = FloorDiv(g, L), k = ((g % L) + L) % L;
            return tonicMidi + 12 * oct + scale[k];
        }

        public static int FloorDiv(int a, int b) => (int)Math.Floor(a / (double)b);

        /// <summary>The page's <c>acordeEnGrados</c>: triad by thirds in the scale; if
        /// the scale is not of 7, root and the degree closest to a perfect fifth.</summary>
        public static int[] ChordInDegrees(IReadOnlyList<int> scale, int rootDegree)
        {
            if (scale.Count == 7) return new[] { rootDegree, rootDegree + 2, rootDegree + 4 };
            int best = 0, bd = 99;
            for (int k = 1; k < scale.Count; k++) { int d = Math.Abs(scale[k] - 7); if (d < bd) { bd = d; best = k; } }
            return new[] { rootDegree, rootDegree + best };
        }

        // ------------------------------------------------------------- ritmo
        struct Cell { public double[] c; public double d; public bool s; }

        static readonly Cell[] Cells =
        {
            new Cell { c = new[] { 4.0 }, d = 0.0 },
            new Cell { c = new[] { 2.0, 2 }, d = 0.2 },
            new Cell { c = new[] { 3.0, 1 }, d = 0.25 },
            new Cell { c = new[] { 1.0, 1, 2 }, d = 0.4 },
            new Cell { c = new[] { 2.0, 1, 1 }, d = 0.4 },
            new Cell { c = new[] { 1.5, 1.5, 1 }, d = 0.45, s = true },
            new Cell { c = new[] { 1.0, 1, 1, 1 }, d = 0.55 },
            new Cell { c = new[] { 0.5, 1, 0.5, 2 }, d = 0.6, s = true },
            new Cell { c = new[] { 1.0, 0.5, 0.5, 1, 1 }, d = 0.7 },
            new Cell { c = new[] { 0.5, 1, 1, 1, 0.5 }, d = 0.72, s = true },
            new Cell { c = new[] { 0.5, 0.5, 0.5, 0.5, 1, 1 }, d = 0.8 },
            new Cell { c = new[] { 0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5, 0.5 }, d = 1.0 },
            new Cell { c = new[] { 0.75, 0.75, 0.5, 0.75, 0.75, 0.5 }, d = 0.85, s = true },
        };

        struct Slot { public double beat, dur, inBar; public int bar; public bool phraseEnd; }

        static List<Slot> Rhythm(Settings p, int bars, Mulberry32 r)
        {
            var output = new List<Slot>();
            var weights = new double[Cells.Length];
            for (int b = 0; b < bars; b++)
            {
                bool phraseEnd = (b % p.phraseBars) == p.phraseBars - 1;
                double[] cel;
                if (p.rhythm == RhythmMode.RiseUp) cel = new[] { 3.0, 1 };
                else if (phraseEnd && p.cadence)
                    cel = p.density > 0.6 ? new[] { 1.0, 1, 2 } : (p.density > 0.3 ? new[] { 2.0, 2 } : new[] { 4.0 });
                else
                {
                    for (int i = 0; i < Cells.Length; i++)
                    {
                        double dd = Cells[i].d - p.density;
                        weights[i] = Math.Exp(-(dd * dd) / 0.03)
                                   * (Cells[i].s ? 0.1 + 2 * p.syncopation : 1 - 0.6 * p.syncopation);
                    }
                    cel = Pick(r, Cells, weights).c;
                }
                double t = 0;
                for (int i = 0; i < cel.Length; i++)
                {
                    double dur = cel[i];
                    double beat = b * 4 + t;
                    // JS short-circuit: r() is drawn only when the first two conditions hold.
                    bool rest = i > 0 && !(phraseEnd && i == cel.Length - 1) && r.Next() < p.rests;
                    double start = beat;
                    if (p.swing > 0 && Math.Abs((t % 1) - 0.5) < 1e-6) start += p.swing / 6;
                    if (!rest)
                        output.Add(new Slot
                        {
                            beat = start,
                            dur = Math.Max(0.25, dur - (p.swing > 0 && dur == 0.5 ? p.swing / 6 : 0)),
                            bar = b, inBar = t,
                            phraseEnd = phraseEnd && i == cel.Length - 1,
                        });
                    t += dur;
                }
            }
            return output;
        }

        // ------------------------------------------------------------- figuras
        /// <summary>
        /// Plans the melody. <paramref name="chordRootDegreeAt"/> gives the 0-based
        /// scale degree of the chord root sounding at a bar/beat (the page: one chord
        /// per bar from its progression; the game: the shared Backing progression).
        /// </summary>
        public static List<Note> Plan(Settings p, int seed, int bars, IReadOnlyList<int> scale,
                                      Func<int, double, int> chordRootDegreeAt)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            int L = scale.Count;
            var r = RngOf(seed, "mel");
            var rr = RngOf(seed, "rit");
            int phraseBars = Math.Max(1, p.phraseBars);
            if (phraseBars != p.phraseBars) { p = p.Clone(); p.phraseBars = phraseBars; }

            var rhythm = Rhythm(p, bars, rr);
            int N = rhythm.Count;
            bool downish = p.direction == Direction.Down || p.direction == Direction.Valley;
            int top = JsRound(L * p.range);
            int bottom = downish ? -JsRound(L * p.range / 2) : 0;
            int g = p.direction == Direction.Down ? top : 0;
            int dir = downish ? -1 : 1;
            int prevMove = 0, kk = 0;

            // motivo: [0,1,-1,2].map(...) draws three r(), then three more replace them.
            var motif = new int[] { 0, 1, -1, 2 };
            for (int i = 1; i < 4; i++) motif[i] = motif[i] * (r.Next() < 0.5 ? 1 : -1);
            int[] motifPool = { 1, 2, -1, 1, -2, 0 };
            for (int i = 1; i < 4; i++) motif[i] = motifPool[(int)Math.Floor(r.Next() * 6)];

            var notes = new List<Note>(N + 8);
            int pedalAnchor = p.pedal == PedalAnchor.Fifth ? Math.Min(4, L - 1) : 0;
            int line = 0;
            int[] walkSteps = { -2, -1, 0, 1, 2 };
            var walkW = new double[5];

            for (int i = 0; i < N; i++)
            {
                var rt = rhythm[i];
                double prog01 = i / (double)Math.Max(1, N - 1);
                if (p.direction == Direction.Arch) dir = prog01 < 0.5 ? 1 : -1;
                if (p.direction == Direction.Valley) dir = prog01 < 0.5 ? -1 : 1;
                int mov = 0;
                if (i > 0)
                {
                    int k = kk - 1;
                    switch (p.figure)
                    {
                        case Figure.Staircase: mov = dir * p.up; break;
                        case Figure.ZigZag: mov = (k % 2 == 0) ? dir * p.up : -dir * p.down; break;
                        case Figure.Leaps:
                            mov = dir * (r.Next() < 0.25 ? 4 : 2);
                            if (r.Next() < 0.3) { int half = (int)(-mov / 2.0); mov = half != 0 ? half : -dir; }
                            break;
                        case Figure.Wave:
                        {
                            int per = Math.Max(4, p.period != 0 ? p.period : 8);
                            int amp = Math.Max(1, p.up + p.down);
                            int tgt = JsRound(amp * Math.Sin(2 * Math.PI * k / per) + (double)(dir * p.up * k) / per);
                            mov = tgt - g; break;
                        }
                        case Figure.Pedal:
                            if (k % 2 == 1) mov = pedalAnchor - g;
                            else
                            {
                                line += dir * p.up;
                                if (pedalAnchor + line > top || pedalAnchor + line < bottom) { dir = -dir; line += 2 * dir * p.up; }
                                mov = (pedalAnchor + line) - g;
                            }
                            break;
                        case Figure.Sequence:
                        {
                            int m = motif.Length, rep = k / m, j = k % m, off = 0;
                            for (int q = 1; q <= j; q++) off += motif[q];
                            mov = rep * dir * p.up + off - g; break;
                        }
                        default: // Walk
                            for (int s = 0; s < 5; s++)
                            {
                                int st = walkSteps[s];
                                walkW[s] = (st == 0 ? 0.4 : 1.0 / Math.Abs(st)) * (Math.Sign(st) == dir ? 1 + p.up * 0.5 : 1);
                            }
                            mov = Pick(r, walkSteps, walkW);
                            break;
                    }
                    // variación: la figura no es una regla de hierro
                    if (p.variation > 0 && r.Next() < p.variation) mov += r.Next() < 0.5 ? 1 : -1;
                    // regla post-salto (von Hippel y Huron 2000): tras un salto de 3+ grados, paso en contra
                    if (p.postLeap && Math.Abs(prevMove) >= 3 && Math.Sign(mov) == Math.Sign(prevMove)) mov = -Math.Sign(prevMove);
                    if (p.repeat > 0 && r.Next() < p.repeat) mov = 0;
                }
                int ng = g + mov;
                // rango
                if (ng > top) { if (p.atTop == AtTop.Octave) ng -= L; else { dir = -1; ng = Math.Min(top, g) - 1; } }
                if (ng < bottom - 1) { if (p.atTop == AtTop.Octave) ng += L; else { dir = 1; ng = Math.Max(bottom - 1, g) + 1; } }
                // nota del acorde en tiempos fuertes
                bool strong = Math.Abs(rt.inBar % 2) < 1e-6;
                if (p.chordOnStrong && strong)
                {
                    var ac = ChordInDegrees(scale, chordRootDegreeAt(rt.bar, rt.beat));
                    int best = ng, bd = 99;
                    for (int o = -2; o <= 2; o++)
                        foreach (int a in ac) { int cand = a + o * L; int d = Math.Abs(cand - ng); if (d < bd) { bd = d; best = cand; } }
                    if (bd <= 1) ng = best;
                }
                // cadencia al cerrar frase: última frase a la tónica, las demás a la quinta o la segunda
                if (p.cadence && rt.phraseEnd)
                {
                    bool last = rt.bar == bars - 1;
                    int goal = last ? 0 : (r.Next() < 0.6 ? Math.Min(4, L - 1) : 1);
                    int best = ng, bd = 99;
                    for (int o = -2; o <= 2; o++) { int cand = goal + o * L; int d = Math.Abs(cand - ng); if (d < bd) { bd = d; best = cand; } }
                    ng = best;
                }
                prevMove = ng - g; g = ng; kk++;
                double accent = Math.Abs(rt.inBar) < 1e-6 ? 1 : (Math.Abs(rt.inBar - 2) < 1e-6 ? 0.6 : 0.3);
                double v = 78 + 22 * accent
                         + p.crescendo * 18 * ((rt.bar % phraseBars) / (double)Math.Max(1, phraseBars - 1))
                         + (rt.phraseEnd ? 6 : 0)
                         + (r.Next() * 8 - 4);
                int vel = Math.Min(127, Math.Max(40, JsRound(v)));
                notes.Add(new Note { beat = rt.beat, dur = rt.dur, degree = g, velocity = vel, bar = rt.bar, phraseEnd = rt.phraseEnd });
            }

            // firma de Ziggy: vecina superior rápida antes del cierre de cada frase
            // (la «caída» es de la voz y no se porta).
            if (p.signature)
            {
                var extra = new List<Note>();
                foreach (var n in notes)
                    if (n.phraseEnd && n.dur >= 1)
                        extra.Add(new Note { beat = n.beat - 0.25, dur = 0.25, degree = n.degree + 1, velocity = Math.Min(127, n.velocity + 6), bar = n.bar, signature = true });
                foreach (var e in extra)
                {
                    // D-MELFIG-12 (2026-11-14, fixed on both sides): the real previous note (never
                    // another signature) is trimmed exactly to the signature, so they never overlap.
                    int prev = -1;
                    for (int i = 0; i < notes.Count; i++) if (!notes[i].signature && notes[i].beat < e.beat) prev = i;
                    if (prev >= 0 && notes[prev].beat + notes[prev].dur > e.beat)
                    {
                        var pn = notes[prev]; pn.dur = e.beat - pn.beat; notes[prev] = pn;
                    }
                    notes.Add(e);
                }
                notes = notes.OrderBy(n => n.beat).ToList(); // stable, like Array.prototype.sort
            }
            return notes;
        }
    }
}
