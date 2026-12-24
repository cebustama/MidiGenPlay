using System;
using System.Collections.Generic;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// BAJO-LINEA-1 (2026-12-24): the bass sings a line. For every chord of the part it
    /// picks the chord tone nearest to the previous note, going down when it can
    /// (IV–iv–I = 6–♭6–5), instead of the root. Dynamic programming over the whole part:
    /// lowest total cost of steps + chord degrees + distance to the register centre.
    ///
    /// Port of <c>linea(ch, {alcance: "toda", norep: 1, centro: 38, largo: 1})</c>
    /// (Documentation~/research/2026-12-23-bajo-linea-pruebas/linea.js), pinned by its
    /// parity harness: change one side, change the other. Pure: no Unity, no ctx, no rng.
    /// </summary>
    public static class BassLinePlanner
    {
        public const int Span = 22;     // register: floor .. floor + Span
        const int Centre = 10;          // floor + Centre (28 -> 38; it was 41, too high for a bass: Claudio, Unity battery, cases 6 and 7)

        public struct Chord
        {
            public int root;            // pitch class
            public int[] tones;         // semitones above the root (first four are used)
            public bool lasting;        // a bar or longer: its seventh is not a place to stay (the floor is lost)
        }

        public struct Step
        {
            public int midi;
            /// <summary>The note is not the root, or the next one is a step away: the
            /// ornaments (fifth, approach) stay silent so they do not cover the line.</summary>
            public bool hold;
        }

        // Price of each degree in the bass: root, 2nds and fourth free; thirds cheap; fifth and sevenths dear.
        static readonly double[] Degree = { 0, 0, 0, .3, .3, 0, .8, .8, .8, .9, .9, .9 };

        static double Move(int d, bool sameChord)
        {
            if (d == -1) return 0;
            if (d == -2) return .15;
            if (d == 1 || d == 2) return .9;
            // the same note over a NEW chord: only when nothing else is near (Claudio, page A)
            if (d == 0) return sameChord ? 0 : 3;
            return d < 0 ? 1.2 + .12 * -d : 1.5 + .12 * d;
        }

        static int Pc(int m) => ((m % 12) + 12) % 12;

        static bool Same(Chord a, Chord b)
        {
            if (Pc(a.root) != Pc(b.root) || a.tones.Length != b.tones.Length) return false;
            for (int i = 0; i < a.tones.Length; i++) if (a.tones[i] != b.tones[i]) return false;
            return true;
        }

        /// <summary>One note per chord. The first chord keeps its root: the part starts at home.</summary>
        public static List<Step> Plan(IReadOnlyList<Chord> chords, int floorMidi)
        {
            var plan = new List<Step>();
            if (chords == null || chords.Count == 0) return plan;
            int n = chords.Count, lo = floorMidi, hi = floorMidi + Span, centre = floorMidi + Centre;

            var cand = new List<int>[n];
            for (int i = 0; i < n; i++)
            {
                cand[i] = new List<int>();
                for (int m = lo; m <= hi; m++)
                {
                    int rel = Pc(m - chords[i].root);
                    bool ok = rel == 0;
                    for (int t = 0; !ok && i > 0 && t < chords[i].tones.Length && t < 4; t++)
                        ok = Pc(chords[i].tones[t]) == rel;
                    if (ok) cand[i].Add(m);
                }
            }

            double Own(int i, int m)
            {
                int rel = Pc(m - chords[i].root);
                return Degree[rel] + (chords[i].lasting && rel >= 9 ? 3 : 0) + .04 * Math.Abs(m - centre);
            }

            var cost = new double[cand[0].Count];
            for (int k = 0; k < cost.Length; k++) cost[k] = Own(0, cand[0][k]);
            var back = new int[n][];
            for (int i = 1; i < n; i++)
            {
                bool same = Same(chords[i - 1], chords[i]);
                var nc = new double[cand[i].Count];
                back[i] = new int[cand[i].Count];
                for (int k = 0; k < nc.Length; k++)
                {
                    double best = 1e9; int from = 0;
                    for (int j = 0; j < cost.Length; j++)
                    {
                        double v = cost[j] + Move(cand[i][k] - cand[i - 1][j], same);
                        if (v < best - 1e-9) { best = v; from = j; }
                    }
                    nc[k] = best + Own(i, cand[i][k]);
                    back[i][k] = from;
                }
                cost = nc;
            }

            int at = 0;
            for (int k = 1; k < cost.Length; k++) if (cost[k] < cost[at] - 1e-9) at = k;
            var midi = new int[n];
            for (int i = n - 1; i >= 0; i--) { midi[i] = cand[i][at]; if (i > 0) at = back[i][at]; }

            for (int i = 0; i < n; i++)
                plan.Add(new Step
                {
                    midi = midi[i],
                    hold = Pc(midi[i] - chords[i].root) != 0 || Math.Abs(midi[(i + 1) % n] - midi[i]) <= 2,
                });
            return plan;
        }

        /// <summary>When the last chord is reached on its fifth: the root to settle on
        /// halfway through it (a fifth down, or a fourth up if that is below the floor).</summary>
        public static int HomeRoot(int fifthMidi, int floorMidi) =>
            fifthMidi - 7 >= floorMidi ? fifthMidi - 7 : fifthMidi + 5;
    }
}
