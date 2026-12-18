using System;
using System.Collections.Generic;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// CUARTAS-1: chords stacked in fourths. Pure, no rng: same chords, same notes.
    /// Port of the approved ear-test prototype (Documentation~/research/
    /// 2026-12-18-cuartas-pruebas/cuartas.js, 13 ✓ 1 ~).
    /// One or two stacks per chord family; form and octave are chosen for the whole
    /// cycle so the voices move as little as possible, last chord to first included.
    /// </summary>
    public static class QuartalPlanner
    {
        public enum Family { Minor, Major, Dominant, HalfDiminished, MinorSixth, Diminished, Suspended, Augmented }

        public readonly struct Chord
        {
            public readonly int root;      // pitch class 0..11
            public readonly Family family;
            public Chord(int root, Family family) { this.root = Mod(root); this.family = family; }
        }

        public const int Floor = 48, Ceiling = 81, Centre = 62;
        private static readonly int[] DorianSteps = { 0, 2, 3, 5, 7, 9, 10 };

        private static int Mod(int x) => ((x % 12) + 12) % 12;
        private static int[] V(params int[] v) => v;

        /// <summary>
        /// Candidate stacks, in semitones over the root, low to high. The root is
        /// often absent: the bass plays it. <paramref name="natural13"/> (dominants):
        /// the mode has the natural 13th; if not, the stack takes ♭13 and ♭9.
        /// </summary>
        public static int[][] Stacks(Family f, bool natural13, int size)
        {
            int i = size <= 3 ? 0 : size == 4 ? 1 : 2;
            switch (f)
            {
                case Family.Minor:
                    return i == 0 ? new[] { V(5, 10, 15) }
                         : i == 1 ? new[] { V(5, 10, 15, 19), V(0, 5, 10, 15) }
                                  : new[] { V(0, 5, 10, 15, 19) };
                case Family.Major:
                    return i == 0 ? new[] { V(4, 9, 14) }
                         : i == 1 ? new[] { V(4, 9, 14, 19), V(-1, 4, 9, 14) }
                                  : new[] { V(4, 9, 14, 19, 23) };
                case Family.HalfDiminished:
                    return i == 0 ? new[] { V(10, 15, 18) }
                         : i == 1 ? new[] { V(5, 10, 15, 18), V(0, 6, 10, 15) }
                                  : new[] { V(5, 10, 15, 18, 24) };
                case Family.MinorSixth:
                    return new[] { i == 0 ? V(3, 9, 14) : i == 1 ? V(3, 9, 14, 19) : V(3, 9, 14, 19, 24) };
                case Family.Diminished:
                    return new[] { i == 0 ? V(0, 6, 9) : i == 1 ? V(0, 6, 9, 15) : V(0, 6, 9, 15, 18) };
                case Family.Suspended:
                    return new[] { i == 0 ? V(0, 5, 10) : i == 1 ? V(0, 5, 10, 14) : V(0, 5, 10, 14, 19) };
                case Family.Augmented:
                    return new[] { i == 0 ? V(4, 8, 12) : V(0, 4, 8, 12) };
                default: // Dominant: tritone (♭7, 3) and fourths above
                    return natural13
                        ? new[] { i == 0 ? V(10, 16, 21) : i == 1 ? V(10, 16, 21, 26) : V(10, 16, 21, 26, 31) }
                        : new[] { i == 0 ? V(10, 16, 20) : V(10, 16, 20, 25) };
            }
        }

        /// <summary>
        /// One voicing (MIDI numbers, ascending) per chord. <paramref name="shift"/>
        /// moves the whole band by octaves for instruments outside the piano's range.
        /// </summary>
        public static int[][] Plan(IReadOnlyList<Chord> chords, ICollection<int> scale, int size, int shift = 0)
        {
            int n = chords?.Count ?? 0;
            if (n == 0) return Array.Empty<int[]>();

            var cand = new List<(int[] v, double own)>[n];
            for (int t = 0; t < n; t++)
            {
                var c = chords[t];
                cand[t] = new List<(int[], double)>();
                var stacks = Stacks(c.family, scale == null || scale.Contains(Mod(c.root + 9)), size);
                for (int k = 0; k < stacks.Length; k++)
                    for (int o = 36; o <= 72; o += 12)
                    {
                        var v = new int[stacks[k].Length];
                        double sum = 0;
                        for (int i = 0; i < v.Length; i++) { v[i] = o + c.root + stacks[k][i]; sum += v[i]; }
                        if (v[0] < Floor || v[v.Length - 1] > Ceiling) continue;
                        cand[t].Add((v, 0.3 * Math.Abs(sum / v.Length - Centre) + k * 0.5));
                    }
            }

            double bestTotal = double.PositiveInfinity;
            int[] best = null;
            for (int i0 = 0; i0 < cand[0].Count; i0++) // one pass per first voicing closes the cycle
            {
                var cost = new double[cand[0].Count];
                for (int i = 0; i < cost.Length; i++) cost[i] = i == i0 ? cand[0][i].own : double.PositiveInfinity;
                var back = new int[n][];
                for (int t = 1; t < n; t++)
                {
                    var next = new double[cand[t].Count];
                    back[t] = new int[next.Length];
                    for (int i = 0; i < next.Length; i++)
                    {
                        double b = double.PositiveInfinity;
                        for (int j = 0; j < cost.Length; j++)
                        {
                            double z = cost[j] + Move(cand[t - 1][j].v, cand[t][i].v);
                            if (z < b - 1e-9) { b = z; back[t][i] = j; }
                        }
                        next[i] = b + cand[t][i].own;
                    }
                    cost = next;
                }
                for (int i = 0; i < cost.Length; i++)
                {
                    double total = cost[i] + Move(cand[n - 1][i].v, cand[0][i0].v);
                    if (!(total < bestTotal - 1e-9)) continue;
                    bestTotal = total;
                    best = new int[n];
                    best[n - 1] = i;
                    for (int t = n - 1; t > 0; t--) best[t - 1] = back[t][best[t]];
                }
            }

            var plan = new int[n][];
            for (int t = 0; t < n; t++)
            {
                plan[t] = (int[])cand[t][best[t]].v.Clone();
                for (int i = 0; i < plan[t].Length; i++) plan[t][i] += shift;
            }
            return plan;
        }

        private static double Move(int[] a, int[] b)
        {
            int m = Math.Min(a.Length, b.Length), s = 0;
            for (int i = 0; i < m; i++) s += Math.Abs(a[i] - b[i]);
            return (double)s / m;
        }

        /// <summary>Every voice one step up the Dorian scale of the chord's own root.</summary>
        public static int[] StepUp(int[] voicing, int root)
        {
            var up = new int[voicing.Length];
            for (int i = 0; i < up.Length; i++)
            {
                int m = voicing[i] + 1;
                while (Array.IndexOf(DorianSteps, Mod(m - root)) < 0) m++;
                up[i] = m;
            }
            return up;
        }

        /// <summary>Octaves to add so the band [Floor, Ceiling] falls inside the instrument's range (0 = it already does, or cannot).</summary>
        public static int ShiftFor(int lowest, int highest)
        {
            int s = 0;
            while (Floor + s < lowest) s += 12;
            while (Ceiling + s > highest && Floor + s - 12 >= lowest) s -= 12;
            return s;
        }

        /// <summary>
        /// Where a slid chord turns, in beats from its start: (start, length, up).
        /// Chords under two bars do not slide. HalfBar needs an even bar; in an odd
        /// one it falls back to AlternateBars.
        /// </summary>
        public static List<(double start, double dur, bool up)> Slides(
            double durBeats, int beatsPerBar, QuartalSettings.Slide slide)
        {
            var r = new List<(double, double, bool)>();
            if (slide == QuartalSettings.Slide.Off || beatsPerBar <= 0 || durBeats < 2 * beatsPerBar - 1e-9)
            {
                r.Add((0, durBeats, false));
                return r;
            }
            bool half = slide == QuartalSettings.Slide.HalfBar && beatsPerBar % 2 == 0;
            double unit = half ? beatsPerBar / 2.0 : beatsPerBar;
            for (int i = 0; i * unit < durBeats - 1e-9; i++)
                r.Add((i * unit, Math.Min(unit, durBeats - i * unit), half ? i % 2 == 0 : i % 2 == 1));
            return r;
        }
    }
}
