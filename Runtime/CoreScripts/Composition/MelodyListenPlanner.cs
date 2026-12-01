using System;
using System.Collections.Generic;
using System.Linq;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// V7 (MGP-MEL-LISTEN-1) — the melody listens to the band. A pure post-process
    /// over the notes the figure planner already placed (D1 = C): it moves, cuts,
    /// lengthens or removes them from what the band publishes (drum accents and
    /// fills, the chords' and bass's claims, the harmonic-rhythm plan). No Unity,
    /// no rng: the only chance (breathe in a fill) is a hash of the figure seed
    /// with the salt "lis" (D6).
    ///
    /// Port 1:1 of <c>Documentation~/research/2026-12-01-v7x-pruebas/listen.js</c>,
    /// the reference: same order of steps, same list order, same tie-breaks
    /// (stable sorts). Parity harness: <c>…/2026-12-01-v7x-pruebas/paridad/</c>.
    /// V7x: "reinforce" (a) is gone (not heard on the ear page nor with the
    /// singer); the pushed note can take an attack (<c>pushAttack</c>, <c>pushGap</c>).
    /// </summary>
    public static class MelodyListenPlanner
    {
        public const double Eps = 1e-6;

        /// <summary>A melody note in beats and MIDI. <see cref="src"/> is the index of
        /// the planner note it came from (the composer keeps slur/blue from there).</summary>
        public sealed class LNote
        {
            public double s, d;
            public int m, v, bar, src;
            public bool fin, firma;
            // marks (diagnostics / the ear page): moved, held, pushed, unison, fitted, attacked
            public bool mv, hl, push, uni, fit, atk;
            public LNote Clone() => (LNote)MemberwiseClone();
        }

        /// <summary>One drum accent: weight, inside a fill, and whether a strong
        /// kick / snare / a crash sounds there.</summary>
        public struct Acc
        {
            public double b, w;
            public bool fill, k, sn, cr;
        }

        public struct Fill { public double s, e; }

        /// <summary>The part of a harmonic-rhythm plan entry the melody reads.</summary>
        public struct Step { public double nominal, at, ant, breath; }

        public sealed class Band
        {
            public List<Acc> acc = new List<Acc>();
            public List<Fill> fills = new List<Fill>();
            public List<Step> plan = new List<Step>();
            public List<double> claims = new List<double>();
            /// <summary>Absolute pitch classes (0..11, C = 0) of the chord that SOUNDS at a beat
            /// (with the push). Null = no fit.</summary>
            public Func<double, int[]> pcsAt;
            public int bpb = 4;
        }

        public enum KickAnticipation { Off = 0, All = 1, Half = 2 }
        public enum BandHits { Ignore = 0, Avoid = 1, Double = 2, DoubleTurn = 3 }

        /// <summary>The resolved options (listen.js LISTEN_DEF).</summary>
        public struct Options
        {
            public double thr;
            public bool breatheFill;
            public double breatheChance;
            public int seed;
            public bool land, magnet, hold;
            public KickAnticipation antKick;
            public bool dodgeSnare, push, lead, breath, fit;
            /// <summary>V7x: velocity added to the pushed note (0 = none).</summary>
            public int pushAttack;
            /// <summary>V7x: silence, in beats, right before the pushed note (0 = none).</summary>
            public double pushGap;
            public BandHits band;
            public bool stab, turns;

            public static Options Default => new Options { thr = 0.6, breatheChance = 1 };
        }

        static bool Near(double a, double b) => Math.Abs(a - b) < Eps;

        /// <summary>Seeded uniform [0, 1): FNV-1a of "seed|lis|i" + fmix32 (listen.js lsU).</summary>
        public static double Chance(int seed, int i)
        {
            uint h = unchecked((uint)MelodyFigurePlanner.Fnv1a(
                seed.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|lis|" + i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            // fmix32 (murmur3): FNV-1a barely moves the high bits when only the last char changes
            unchecked { h ^= h >> 16; h *= 0x85ebca6bu; h ^= h >> 13; h *= 0xc2b2ae35u; h ^= h >> 16; }
            return h / 4294967296.0;
        }

        static double JsRound(double x) => Math.Floor(x + 0.5);

        public static List<LNote> Listen(IReadOnlyList<LNote> notesIn, Band band, Options o)
        {
            int bpb = band.bpb > 0 ? band.bpb : 4;
            var N = notesIn.Select(n => n.Clone()).ToList();
            var acc = band.acc ?? new List<Acc>();
            var fills = band.fills ?? new List<Fill>();
            var plan = band.plan ?? new List<Step>();

            void Sort() { N = N.OrderBy(n => n.s).ToList(); }   // stable, like Array.sort
            LNote At(double b) { foreach (var n in N) if (Near(n.s, b)) return n; return null; }
            bool Strong(double b, Func<Acc, bool> f)
            {
                foreach (var a in acc)
                    if (Near(a.b, b) && a.w >= o.thr - Eps && (f == null || f(a))) return true;
                return false;
            }
            // cut what sounds at b (started before) and remove what starts in [b, e)
            void Clear(double b, double e, LNote keep)
            {
                N = N.Where(n => n == keep || !(n.s >= b - Eps && n.s < e - Eps)).ToList();
                foreach (var n in N)
                    if (n != keep && n.s < b - Eps && n.s + n.d > b + Eps) n.d = b - n.s;
                N = N.Where(n => n.d >= 0.125 - Eps).ToList();
            }
            // move the attack to `to`, keep the end; earlier = cut the previous ones
            void MoveTo(LNote n, double to)
            {
                double end = n.s + n.d;
                if (to < n.s) { Clear(to, n.s, n); n.s = to; n.d = end - to; }
                else { n.s = to; n.d = end - to; }
                n.mv = true;
                if (n.d < 0.25 - Eps) N = N.Where(x => x != n).ToList();
            }
            var pushed = plan.Where(p => p.ant > 0).ToList();

            // X · turns voice–bass: the voice sings bars 1–2 of each 4-bar phrase
            if (o.turns) N = N.Where(n => ((n.bar % 4) + 4) % 4 < 2).ToList();

            // d · breathe in the fill (each fill with breatheChance)
            if (o.breatheFill)
                for (int i = 0; i < fills.Count; i++)
                    if (o.breatheChance >= 1 || Chance(o.seed, i) < o.breatheChance)
                        Clear(fills[i].s, fills[i].e, null);

            // g · push with the band (g′ lead-in silence, h breath)
            if (o.push)
                foreach (var p in pushed)
                {
                    LNote n = null;
                    foreach (var x in N) if (Near(x.s, p.nominal) && !x.firma) { n = x; break; }
                    if (n == null) continue;
                    MoveTo(n, p.at); n.push = true;
                    if (!N.Contains(n)) continue;
                    if (o.pushAttack != 0) { n.v = Math.Min(127, n.v + o.pushAttack); n.atk = true; }
                    if (o.pushGap > 0) Clear(p.at - o.pushGap, p.at, n);
                }
            if (o.lead)
                foreach (var p in pushed)
                {
                    double t = Math.Floor(p.at + Eps); if (Near(t, p.at)) t -= 1;   // drLeadBeat "A"
                    Clear(t, p.at, At(p.at));
                }
            if (o.breath)
                foreach (var p in plan)
                    if (p.breath > 0) Clear(p.at - p.breath, p.at, At(p.at));

            // f · anticipate the kick on 3 / f′ dodge the snare
            if (o.antKick != KickAnticipation.Off)
                foreach (var n in N.ToList())
                {
                    double ib = n.s - n.bar * bpb;
                    if (!Near(ib, 2) || n.fin || n.firma) continue;
                    if (o.antKick == KickAnticipation.Half && n.bar % 2 == 0) continue;
                    if (!Strong(n.s, a => a.k)) continue;
                    if (At(n.s - 0.5) != null) continue;
                    LNote prev = null;
                    foreach (var x in N) if (x.s < n.s - Eps) prev = x;
                    if (prev != null && n.s - 0.5 - prev.s < 0.25 - Eps) continue;   // the previous keeps a sixteenth
                    MoveTo(n, n.s - 0.5);
                }
            if (o.dodgeSnare)
                foreach (var n in N.ToList())
                {
                    double ib = n.s - n.bar * bpb;
                    if (!(Near(ib, 1) || Near(ib, 3)) || n.fin || n.d <= 0.5 + Eps) continue;
                    if (!Strong(n.s, a => a.sn)) continue;
                    if (At(n.s + 0.5) != null) continue;
                    MoveTo(n, n.s + 0.5);
                }

            // b · magnet
            if (o.magnet)
                foreach (var n in N.ToList())
                {
                    if (n.fin || n.firma || Near(n.s, JsRound(n.s))) continue;
                    var cands = acc.Where(a => a.w >= o.thr - Eps && !a.fill &&
                                               Math.Abs(a.b - n.s) <= 0.25 + Eps && !Near(a.b, n.s))
                                   .OrderByDescending(a => a.w).ThenBy(a => a.b).ToList();
                    if (cands.Count == 0) continue;
                    var a0 = cands[0];
                    if (At(a0.b) != null) continue;
                    MoveTo(n, a0.b);
                }

            // D3 · bass and chords
            if (o.band != BandHits.Ignore)
                foreach (var c in band.claims ?? new List<double>())
                {
                    if (Near(c % bpb, 0)) continue;                    // on the 1 everybody plays
                    int bar = (int)Math.Floor(c / bpb + Eps);
                    if (o.band == BandHits.Avoid)
                    {
                        var n = At(c);
                        if (n == null || n.fin) continue;
                        if (n.d > 0.5 + Eps && At(c + 0.5) == null) MoveTo(n, c + 0.5);
                        else N = N.Where(x => x != n).ToList();
                    }
                    else
                    {
                        if (o.band == BandHits.DoubleTurn && bar % 4 != 3) continue;
                        var n = At(c);
                        if (n == null)
                        {
                            n = N.Where(x => !x.fin && !x.firma && Math.Abs(x.s - c) <= 0.5 + Eps)
                                 .OrderBy(x => Math.Abs(x.s - c)).ThenBy(x => x.s).FirstOrDefault();
                            if (n == null) continue;
                            MoveTo(n, c);
                            if (!N.Contains(n)) continue;
                        }
                        n.uni = true;
                        if (o.stab) n.d = Math.Min(n.d, 0.5);
                    }
                    Sort();
                }

            // c · long note on the crash
            if (o.hold)
                foreach (var a in acc)
                {
                    if (!a.cr || a.w < o.thr - Eps || !Near(a.b % 2, 0)) continue;
                    var n = At(a.b); if (n == null || n.fin) continue;
                    double until = a.b + 2;
                    Clear(a.b + Eps * 10, until, n);
                    n.d = Math.Max(n.d, until - n.s); n.hl = true;
                }
            // e · land with the crash that closes the fill
            if (o.land)
                foreach (var f in fills)
                {
                    var n = At(f.e); if (n == null) continue;
                    Clear(f.e + Eps * 10, f.e + 2, n);
                    n.d = Math.Max(n.d, 2); n.v = Math.Min(127, n.v + 20); n.hl = true;
                }

            // D0 · the chord that already sounds
            if (o.fit && band.pcsAt != null)
                foreach (var n in N)
                {
                    bool inPush = false;
                    foreach (var p in pushed) if (n.s >= p.at - Eps && n.s < p.nominal - Eps) { inPush = true; break; }
                    if (!inPush) continue;
                    var pcs = band.pcsAt(n.s);
                    int pc = ((n.m % 12) + 12) % 12;
                    if (pcs == null || pcs.Contains(pc)) continue;
                    int best = n.m, bd = 99;
                    foreach (var c in pcs)
                        foreach (var k in new[] { -12, 0, 12 })
                        {
                            int cand = n.m - pc + c + k, dd = Math.Abs(cand - n.m);
                            if (dd < bd || (dd == bd && cand < best)) { bd = dd; best = cand; }
                        }
                    if (bd <= 2) { n.m = best; n.fit = true; }
                }

            Sort();
            return N;
        }
    }
}
