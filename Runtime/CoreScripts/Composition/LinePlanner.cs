using System;
using System.Collections.Generic;
using System.Linq;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// WH-1a — line planner ("chords as voices"). Pure planning primitive.
    ///
    /// Given ONE cycle of a progression (root pitch class + interval set per
    /// chord), it plans the whole part at once and returns a complete voicing
    /// per chord:
    ///   1. intensity per transition from the common-tone compass
    ///      (fewer shared tones → stronger contrary-motion push);
    ///   2. an ANCHOR: the common tone that survives the most consecutive
    ///      chords (ties → a colour tone of the home chord: 7th > 9th > 11th >
    ///      other home tones > home root); a chord sharing nothing cuts it
    ///      (tritone) and it returns when a common tone reappears;
    ///   3. a TOP voice by cyclic dynamic programming: short steps, penalised
    ///      for moving with the roots, ending on a home-chord tone;
    ///   4. an inner COUNTER-melody below the anchor, moving against the top;
    ///   5. a FILL inside a one-octave band that allows seconds next to the
    ///      anchor and keeps the top note clear.
    ///
    /// Determinism: pure function of its arguments. No rng draws: the seed is
    /// only an FNV-1a hash key that breaks exact ties (1e-3 weight), like
    /// <see cref="ModulationPlanner"/>. No UnityEngine dependency.
    ///
    /// Port of the approved ear-test prototype
    /// Documentation~/research/2026-11-26-wh1a-pruebas/planner.js (20/20 ✓).
    /// Constants and tie order must stay in sync with it.
    /// </summary>
    public static class LinePlanner
    {
        /// <summary>One chord of the cycle: root pitch class (0..11) and its intervals (root position).</summary>
        public struct Chord
        {
            public int root;
            public int[] intervals;

            public Chord(int root, int[] intervals)
            {
                this.root = ((root % 12) + 12) % 12;
                this.intervals = intervals ?? new[] { 0, 4, 7 };
            }
        }

        /// <summary>Planner switches. Defaults = the approved "Encendido".</summary>
        public struct Options
        {
            public bool anchor;        // hold a common tone
            public bool contrary;      // top voice against the roots
            public bool counter;       // inner counter-melody
            public bool dropRoot;      // D3=A: piano drops the root on 4+ note chords (bass plays it)
            public bool anchorDouble;  // anchor doubled an octave down (case S)
            public bool anchorTop;     // D2=B variant: the anchor is the top note (cases J, K)
            public bool cluster;       // seconds next to the anchor allowed (false = case T)

            public static Options Default => new Options
            {
                anchor = true, contrary = true, counter = true, dropRoot = true,
                anchorDouble = false, anchorTop = false, cluster = true,
            };
        }

        /// <summary>Plan result. <see cref="voicings"/> is index-aligned to the input chords, ascending MIDI.</summary>
        public sealed class Result
        {
            public int[][] voicings;
            public int[] top;
            public int?[] anchor;      // anchor MIDI note per chord (null = cut)
            public int?[] counter;     // counter-melody MIDI note per chord
            public double[] intensity; // per transition i → i+1 (cyclic)
            public int[] direction;    // root direction per transition: +1 up (1..6 semis), -1 down, 0 same
            public int band;           // L: bottom of the band
        }

        // ---------------- constants (mirror PL in planner.js) ----------------
        internal const int BandBelowC = 2;
        internal const int AnchorLo = 3, AnchorHi = 14;
        internal const int TopClear = 3;
        internal const int FillClear = 3;
        internal const int GuideDrop = 7;
        internal const double CounterHold = .25;
        internal const int TopHi = 16, TopPref = 12;
        internal const int CounterLo = -3, CounterPref = 2;
        internal const double Wc = 4, Hold = .4, Wk = 3;
        internal const double RootPen = .5, HomeEnd = 2, RegW = .05;
        internal const int MaxUpper = 5;
        internal const double ClusterBonus = .8, SemiPen = 1.5;

        /// <summary>
        /// Band bottom L for an instrument range: the C of the centre octave
        /// (DryWetMidi numbering, C4 = 60) minus 2. Piano 1 (3..7) → 70 (B♭4).
        /// </summary>
        public static int BandFor(int octaveMin, int octaveMax)
        {
            int center = (octaveMin + octaveMax) / 2;
            return 12 * (center + 1) - BandBelowC;
        }

        public static Result Plan(IReadOnlyList<Chord> chords, int band, int seed, Options o)
        {
            if (chords == null || chords.Count == 0)
                return new Result
                {
                    voicings = new int[0][], top = new int[0], anchor = new int?[0],
                    counter = new int?[0], intensity = new double[0], direction = new int[0], band = band,
                };

            int L = band, n = chords.Count;
            var home = chords[0];
            var pcs = new int[n][];
            for (int i = 0; i < n; i++)
                pcs[i] = chords[i].intervals.Select(iv => (chords[i].root + iv) % 12).ToArray();

            bool Has(int i, int pc) => Array.IndexOf(pcs[i], pc) >= 0;
            int DistinctCount(int i) => pcs[i].Distinct().Count();
            bool Drops(int i) => o.dropRoot && DistinctCount(i) >= 4;

            // 1 · compass
            var inten = new double[n];
            var dir = new int[n];
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                int common = pcs[i].Distinct().Count(p => Has(j, p));
                inten[i] = 1.0 - (double)common / Math.Min(DistinctCount(i), DistinctCount(j));
                int d = ((chords[j].root - chords[i].root) % 12 + 12) % 12;
                dir[i] = d == 0 ? 0 : d <= 6 ? 1 : -1;
            }

            // 2 · anchor
            var anchorPc = new int?[n];
            if (o.anchor)
            {
                var homePcs = home.intervals.Select(iv => (home.root + iv) % 12).ToArray();
                double Pref(int p)
                {
                    if (Array.IndexOf(homePcs, p) < 0) return 0;
                    int iv = ((p - home.root) % 12 + 12) % 12;
                    if (iv == 0) return 1;
                    int k = home.intervals.First(x => x % 12 == iv);
                    if (k == 10 || k == 11) return 3.3;  // 7th
                    if (k == 14) return 3.2;             // 9th
                    if (k == 17) return 3.1;             // 11th
                    return 2;
                }

                int i = 0;
                while (i < n)
                {
                    int bestP = -1, bestRun = 0; double bestSc = double.NegativeInfinity;
                    foreach (int p in pcs[i].Distinct())
                    {
                        int run = 1;
                        while (i + run < n && Has(i + run, p)) run++;
                        double sc = run * 10 + Pref(p) + Hash01(seed, 11, i, p) * 1e-3;
                        if (sc > bestSc) { bestSc = sc; bestP = p; bestRun = run; }
                    }
                    if (bestRun >= 2)
                    {
                        for (int k = 0; k < bestRun; k++) anchorPc[i + k] = bestP;
                        i += bestRun;
                    }
                    else i++;
                }
            }

            var anchorM = new int?[n];
            for (int i = 0; i < n; i++)
            {
                if (anchorPc[i] == null) continue;
                for (int m = L + AnchorLo; m <= L + AnchorHi; m++)
                    if (Pc(m) == anchorPc[i].Value) { anchorM[i] = m; break; }
            }

            // 3 · top voice
            var topCands = new List<int?>[n];
            for (int i = 0; i < n; i++)
            {
                var a = anchorM[i];
                var cs = new List<int?>();
                if (o.anchorTop && a != null) { cs.Add(a); topCands[i] = cs; continue; }
                int lo = a != null ? a.Value + TopClear : L + 5, hi = L + TopHi;
                for (int m = lo; m <= hi; m++) if (Has(i, Pc(m))) cs.Add(m);
                if (cs.Count == 0 && a != null) cs.Add(a);
                if (cs.Count == 0) for (int m = L + 2; m <= hi + 2; m++) if (Has(i, Pc(m))) cs.Add(m);
                topCands[i] = cs;
            }

            int homeRoot = home.root;
            int[] homePcSet = pcs[0];
            double TopUnary(int i, int? mm)
            {
                int m = mm.Value;
                return RegW * Math.Abs(m - (L + TopPref))
                    + (Pc(m) == chords[i].root ? RootPen : 0)
                    + (i == n - 1 && Array.IndexOf(homePcSet, Pc(m)) < 0 ? HomeEnd : 0)
                    + Hash01(seed, 21, i, m) * 1e-3;
            }
            double TopTrans(int t, int? xx, int? yy)
            {
                int d = yy.Value - xx.Value;
                double c = StepCost(Math.Abs(d));
                if (o.contrary && dir[t] != 0)
                {
                    if (d != 0 && Math.Sign(d) == dir[t]) c += Wc * inten[t];
                    if (d == 0) c += Wc * inten[t] * Hold;
                }
                return c;
            }
            var topN = CyclicDP(topCands, TopUnary, TopTrans);
            var top = topN.Select(x => x.Value).ToArray();

            // 4 · counter-melody
            var counter = new int?[n];
            if (o.counter)
            {
                var cc = new List<int?>[n];
                for (int i = 0; i < n; i++)
                {
                    int refM = anchorM[i] != null ? Math.Min(anchorM[i].Value, top[i]) : top[i];
                    int hi = refM - TopClear, lo = L + CounterLo;
                    var outL = new List<int?>();
                    for (int m = lo; m <= hi; m++)
                    {
                        int p = Pc(m);
                        if (!Has(i, p) || p == Pc(top[i]) || (anchorPc[i] != null && p == anchorPc[i].Value)) continue;
                        if (Drops(i) && p == chords[i].root) continue;
                        outL.Add(m);
                    }
                    if (outL.Count == 0) outL.Add(null);
                    cc[i] = outL;
                }
                double Cu(int i, int? mm)
                {
                    if (mm == null) return 3;
                    int m = mm.Value;
                    return RegW * Math.Abs(m - (L + CounterPref))
                        + (Pc(m) == chords[i].root ? RootPen : 0)
                        + Hash01(seed, 31, i, m) * 1e-3;
                }
                double Ct(int t, int? x, int? y)
                {
                    if (x == null || y == null) return 0;
                    int d = y.Value - x.Value, dTop = top[(t + 1) % n] - top[t];
                    double c = StepCost(Math.Abs(d));
                    if (dTop != 0 && d != 0 && Math.Sign(d) == Math.Sign(dTop)) c += Wk * (.5 + inten[t]);
                    if (dTop == 0 && d == 0) c += Wk * .5 * inten[t];
                    if (d == 0) c += Wk * CounterHold * inten[t];
                    return c;
                }
                counter = CyclicDP(cc, Cu, Ct);
            }

            // 5 · fill
            var voicings = new int[n][];
            List<(int m, Role role)> prev = null;
            for (int i = 0; i < n; i++)
            {
                var c = chords[i];
                var notes = new List<(int m, Role role)> { (top[i], Role.Top) };
                if (anchorM[i] != null && anchorM[i].Value != top[i]) notes.Add((anchorM[i].Value, Role.Anchor));
                if (anchorM[i] != null && anchorM[i].Value == top[i]) notes[0] = (top[i], Role.Anchor);
                if (counter[i] != null) notes.Add((counter[i].Value, Role.Counter));

                var usedPc = new HashSet<int>(notes.Select(x => Pc(x.m)));
                bool drops = Drops(i);
                var miss = c.intervals
                    .Where(iv => !(iv % 12 == 0 && (drops || !o.dropRoot)) && !usedPc.Contains((c.root + iv) % 12))
                    .OrderBy(Rank).ThenBy(iv => iv)
                    .ToList();

                int topM = top[i];
                int? aM = anchorM[i];
                foreach (int iv in miss)
                {
                    if (notes.Count >= MaxUpper && Rank(iv) >= 2) continue;
                    int p = (c.root + iv) % 12;
                    int floor = L + CounterLo - (Rank(iv) <= 2 ? GuideDrop : 0);
                    bool found = false; int bestM = 0; double bestS = 0;
                    for (int m = floor; m <= topM - 1; m++)
                    {
                        bool tension = o.cluster && aM != null && Math.Abs(m - aM.Value) == 1;
                        if (m > topM - FillClear && !tension) continue;
                        if (!o.cluster && notes.Any(x => Math.Abs(x.m - m) < 3)) continue;
                        if (Pc(m) != p || notes.Any(x => x.m == m)) continue;
                        double s = m < L + CounterLo ? 2 : 0;
                        if (prev != null) s += .3 * prev.Min(x => Math.Abs(x.m - m));
                        foreach (var x in notes)
                        {
                            int g = Math.Abs(x.m - m);
                            if (x.role == Role.Anchor && g <= 2) s -= o.cluster ? ClusterBonus : 0;
                            else if (g == 1) s += SemiPen;
                        }
                        s += Hash01(seed, 41, i, m) * 1e-3;
                        if (!found || s < bestS) { found = true; bestS = s; bestM = m; }
                    }
                    if (found) notes.Add((bestM, Role.Fill));
                }

                if (o.anchorDouble && aM != null)
                {
                    int d = aM.Value - 12;
                    if (!notes.Any(x => x.m == d)) notes.Add((d, Role.Anchor2));
                }
                if (!o.dropRoot && !notes.Any(x => Pc(x.m) == c.root && x.role != Role.Top))
                {
                    int lowest = notes.Min(x => x.m);
                    int r = lowest - 3;
                    while (Pc(r) != c.root) r--;
                    notes.Add((r, Role.Root));
                }

                // Stable ascending sort (List.Sort is unstable; OrderBy is stable).
                notes = notes.OrderBy(x => x.m).ToList();
                voicings[i] = notes.Select(x => Math.Max(0, Math.Min(127, x.m))).ToArray();
                prev = notes;
            }

            return new Result
            {
                voicings = voicings, top = top, anchor = anchorM, counter = counter,
                intensity = inten, direction = dir, band = L,
            };
        }

        enum Role { Top, Anchor, Anchor2, Counter, Fill, Root }

        static int Pc(int m) => ((m % 12) + 12) % 12;

        static double StepCost(int a) => a <= 2 ? a * .5 : 1 + (a - 2) * 1.5;

        // Fill priority: 3rd > 7th/6th > 9th/11th > 5th > root.
        static int Rank(int iv)
        {
            int v = iv % 12;
            if (v == 3 || v == 4) return 0;
            if (v == 10 || v == 11 || v == 9) return 1;
            if (v == 2 || v == 5) return 2;
            if (v == 6 || v == 7 || v == 8) return 3;
            return 4;
        }

        /// <summary>FNV-1a over the little-endian bytes of each int → [0,1). Tie-break only.</summary>
        internal static double Hash01(params int[] xs)
        {
            uint h = 2166136261u;
            unchecked
            {
                foreach (int x in xs)
                {
                    uint v = (uint)x;
                    for (int k = 0; k < 4; k++)
                    {
                        h ^= v & 255u;
                        h *= 16777619u;
                        v >>= 8;
                    }
                }
            }
            return h / 4294967296.0;
        }

        /// <summary>
        /// Cyclic DP: try each candidate of the first chord, walk the cycle and
        /// add the return to the first. Lowest cost wins; ties keep the first
        /// in candidate order (candidates are ascending).
        /// </summary>
        static int?[] CyclicDP(
            List<int?>[] cands, Func<int, int?, double> unary, Func<int, int?, int?, double> trans)
        {
            int n = cands.Length;
            int?[] bestPath = null; double bestC = 0;
            foreach (var s in cands[0])
            {
                var cost = new List<double> { unary(0, s) };
                var back = new List<int[]>();
                var prevC = new List<int?> { s };
                for (int i = 1; i < n; i++)
                {
                    var nc = new List<double>(cands[i].Count);
                    var nb = new int[cands[i].Count];
                    for (int yi = 0; yi < cands[i].Count; yi++)
                    {
                        var y = cands[i][yi];
                        double bc = double.PositiveInfinity; int bk = 0;
                        for (int k = 0; k < prevC.Count; k++)
                        {
                            double v = cost[k] + trans(i - 1, prevC[k], y);
                            if (v < bc) { bc = v; bk = k; }
                        }
                        nc.Add(bc + unary(i, y));
                        nb[yi] = bk;
                    }
                    cost = nc; back.Add(nb); prevC = cands[i];
                }
                int fk = 0; double fc = double.PositiveInfinity;
                for (int k = 0; k < prevC.Count; k++)
                {
                    double v = cost[k] + (n > 1 ? trans(n - 1, prevC[k], s) : 0);
                    if (v < fc) { fc = v; fk = k; }
                }
                if (bestPath == null || fc < bestC - 1e-9)
                {
                    var path = new int?[n];
                    int kk = fk;
                    for (int i = n - 1; i >= 1; i--) { path[i] = cands[i][kk]; kk = back[i - 1][kk]; }
                    path[0] = s;
                    bestPath = path; bestC = fc;
                }
            }
            return bestPath;
        }
    }
}
