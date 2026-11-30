using System;
using System.Collections.Generic;
using System.Linq;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// WH-1b — the shared harmonic-rhythm plan (D-WH-1 = A). Pure planning
    /// primitive: from the chord events of the whole render (every pass) it
    /// computes WHERE each change sounds:
    ///   - anticipation ("push"): every change but the first of the render
    ///     sounds early (eighth or sixteenth) and is tied over the barline;
    ///   - breath: silence just before the push;
    ///   - re-strike: a sustained hit split on the & of 3;
    ///   - phrase data (bar in phrase, turn bar, phrase, pass) — D6, read by
    ///     nobody yet (WH-1d/e).
    /// The chords (both emission sites) and the bass read the SAME plan: each
    /// recomputes it with this function from the same events and the settings
    /// the chord card publishes in the part context (D1=B).
    ///
    /// Determinism: pure function of its arguments. No rng draws: the seed is
    /// only an FNV-1a hash key (density &lt; 1), as in <see cref="LinePlanner"/>.
    /// No UnityEngine dependency.
    ///
    /// Port of the approved ear-test prototype
    /// Documentation~/research/2026-11-28-wh1b-pruebas/hrplan.js (24 ✓ / 26).
    /// Constants and order must stay in sync with it.
    /// </summary>
    public static class HarmonicRhythmPlanner
    {
        internal const double Eps = 1e-6;

        /// <summary>One chord event, in beats from the part start.</summary>
        public struct Event
        {
            public double start, len;
            public Event(double start, double len) { this.start = start; this.len = len; }
        }

        /// <summary>Resolved planner settings (beats). <see cref="FromCard"/> builds them.</summary>
        public struct Options
        {
            public double anticipation;  // 0, 0.5 (eighth) or 0.25 (sixteenth)
            public bool restrike;
            public double breath;        // 0, 0.25 or 0.5
            public double density;       // 0..1
            public int phraseBars;       // D6: HoldThenTurn's N, or 4
            public int seed;             // hash key only
            public HarmonicRhythmSettings.Lead lead;   // WH-1d D5
            public bool leadAlternate;                 // WH-1d: every other pushed change

            public bool IsActive => anticipation > 0 || restrike || breath > 0;
        }

        public enum Why { Ground, NoAnticipation, OffBeat, ShortPrevious, Density, Pushed }

        /// <summary>The plan of one chord event.</summary>
        public sealed class Entry
        {
            public int index;
            public double nominal;     // where the chord is written
            public double at;          // where it sounds (nominal - ant)
            public double ant;         // anticipation in beats (0 = on the beat)
            public double breath;      // silence before the push, in beats
            public bool first;         // first chord of the render: "on the ground"
            public Why why;
            public int bar, barInPhrase, phrase, pass;
            public bool turnBar;
            public double winStart;    // = at
            public double winEnd;      // next.at - next.breath (last: own end)
            public List<double> restrikes = new List<double>();
            /// <summary>WH-1d (D5): where the lead-in sounds (NaN = none).
            /// Only on pushed changes.</summary>
            public double leadAt = double.NaN;
            /// <summary>WH-1d: 0-based index among the pushed changes (-1 = not pushed).
            /// The drums use it for "every other change".</summary>
            public int pushIndex = -1;
            public bool HasLead => !double.IsNaN(leadAt);
        }

        /// <summary>Card block → options. Null or inactive block → null (no plan).</summary>
        public static Options? FromCard(HarmonicRhythmSettings card, int phraseBars, int seed)
        {
            if (card == null || !card.IsActive) return null;
            return new Options
            {
                anticipation = HarmonicRhythmSettings.AnticipationBeats(card.anticipation),
                restrike = card.restrike,
                breath = HarmonicRhythmSettings.BreathBeats(card.breath),
                density = Math.Max(0.0, Math.Min(1.0, card.density)),
                phraseBars = Math.Max(1, phraseBars),
                seed = seed,
                lead = card.lead,
                leadAlternate = card.leadEvery == HarmonicRhythmSettings.LeadEvery.AlternateChanges,
            };
        }

        /// <summary>
        /// Plans the render. <paramref name="events"/> sorted by start (every
        /// pass); <paramref name="cycle"/> = events per pass.
        /// </summary>
        public static List<Entry> Plan(IReadOnlyList<Event> events, int beatsPerBar, Options o, int cycle)
        {
            int n = events?.Count ?? 0;
            var P = new List<Entry>(n);
            int bpb = Math.Max(1, beatsPerBar);
            int pb = Math.Max(1, o.phraseBars);
            int cyc = Math.Max(1, cycle);
            for (int i = 0; i < n; i++)
            {
                var e = events[i];
                Event? prev = i > 0 ? events[i - 1] : (Event?)null;
                bool onBeat = Math.Abs(e.start - Math.Round(e.start)) < Eps;
                double ant = 0;
                Why why;
                if (i == 0) why = Why.Ground;
                else if (!(o.anticipation > 0)) why = Why.NoAnticipation;
                else if (!onBeat) why = Why.OffBeat;
                else if (prev.Value.len < 1 - Eps) why = Why.ShortPrevious;
                else if (o.density < 1 && LinePlanner.Hash01(o.seed, i, 0x4852) >= o.density) why = Why.Density;
                else { ant = o.anticipation; why = Why.Pushed; }

                double breath = i > 0 ? o.breath : 0;
                // the previous chord keeps at least an eighth
                if (prev.HasValue && prev.Value.len - (ant + breath) < 0.5 - Eps) breath = 0;

                int bar = (int)Math.Floor(e.start / bpb + 1e-9);
                P.Add(new Entry
                {
                    index = i, nominal = e.start, at = e.start - ant, ant = ant, breath = breath,
                    first = i == 0, why = why,
                    bar = bar, barInPhrase = Mod(bar, pb), turnBar = Mod(bar, pb) == pb - 1,
                    phrase = FloorDiv(bar, pb), pass = i / cyc,
                });
            }

            for (int i = 0; i < n; i++)
            {
                var p = P[i];
                var e = events[i];
                p.winStart = p.at;
                p.winEnd = i + 1 < n ? P[i + 1].at - P[i + 1].breath : e.start + e.len;
                if (o.restrike && bpb >= 3)
                {
                    double off = bpb - 1.5; // & of 3 in 4/4, & of 2 in 3/4
                    for (int b = (int)Math.Floor(p.winStart / bpb + 1e-9); b * (double)bpb < p.winEnd - Eps; b++)
                    {
                        double r = b * (double)bpb + off;
                        if (r >= p.winStart + 1 - Eps && r <= p.winEnd - 0.5 + Eps) p.restrikes.Add(r);
                    }
                }
            }
            // WH-1d (D5): lead-in point of each pushed change. Kept inside the
            // previous chord (it keeps at least an eighth before the lead-in).
            int pushes = 0;
            for (int i = 0; i < n; i++)
            {
                var p = P[i];
                if (!(p.ant > 0)) continue;
                p.pushIndex = pushes++;
                if (o.lead == HarmonicRhythmSettings.Lead.Off) continue;
                if (o.leadAlternate && p.pushIndex % 2 != 0) continue;
                double l = LeadBeat(p.at, o.lead);
                if (i > 0 && l >= P[i - 1].at + 0.5 - Eps) p.leadAt = l;
            }
            return P;
        }

        /// <summary>WH-1d (D5): OnBeat = the last beat strictly before
        /// <paramref name="at"/>; BeatBefore = at − 1; Sixteenth = at − ¼.
        /// Port of drLeadBeat (wh1d ear page, drumplan.js).</summary>
        public static double LeadBeat(double at, HarmonicRhythmSettings.Lead lead)
        {
            switch (lead)
            {
                case HarmonicRhythmSettings.Lead.OnBeat:
                    double t = Math.Floor(at + Eps);
                    return Math.Abs(t - at) < Eps ? t - 1 : t;
                case HarmonicRhythmSettings.Lead.BeatBefore: return at - 1;
                case HarmonicRhythmSettings.Lead.Sixteenth: return at - 0.25;
                default: return double.NaN;
            }
        }

        /// <summary>
        /// D5 — applies the plan to the hits of ONE segment
        /// [<paramref name="segStart"/>, …) of an event: hits are cut at the
        /// window end; the event's first hit at the nominal start (not an
        /// upper-voices hit) moves to the push point and stays tied, or a short
        /// push stab is added when the figure does not play on the 1; a
        /// sustained hit (≥ 1 beat) is split at each re-strike point.
        /// Stable-sorted by start. Port of hrApply.
        /// </summary>
        public static List<ChordArticulator.Hit> Apply(
            IReadOnlyList<ChordArticulator.Hit> hits, Entry p, int baseVelocity, double segStart)
        {
            var h = new List<Item>(hits.Count + 2);
            foreach (var x in hits)
                if (x.StartBeats < p.winEnd - Eps)
                    h.Add(new Item(x.StartBeats, Math.Min(x.DurBeats, p.winEnd - x.StartBeats),
                                   x.Velocity, x.NoteIndex));

            if (p.ant > 0 && Math.Abs(segStart - p.nominal) < Eps)
            {
                int f = h.FindIndex(x => Math.Abs(x.s - p.nominal) < Eps &&
                                         x.ni != ChordArticulator.UpperVoicesIndex);
                if (f >= 0) { var x = h[f]; x.s = p.at; x.d += p.ant; h[f] = x; }
                else h.Insert(0, new Item(p.at, Math.Min(0.5, p.winEnd - p.at),
                                          Math.Max(0, Math.Min(127, baseVelocity)), -1));
            }

            foreach (double r in p.restrikes)
            {
                int k = h.FindIndex(y => y.s < r - Eps && y.s + y.d > r + Eps && y.d > 1 + Eps);
                if (k < 0) continue; // rhythmic figures are left alone
                var x = h[k];
                double end = x.s + x.d;
                x.d = r - x.s;
                h[k] = x;
                h.Add(new Item(r, end - r, Math.Max(1, Math.Min(127, JsRound(baseVelocity * 0.8))), x.ni));
            }

            return h.Select((x, i) => (x, i))
                    .OrderBy(t => t.x.s).ThenBy(t => t.i)
                    .Select(t => new ChordArticulator.Hit(t.x.s, t.x.d, t.x.v, t.x.ni))
                    .ToList();
        }

        public const int LeadDeadVelocity = 36;      // WH-1d: like the Phrases dead notes (32 ± 4)
        public const double LeadDeadBeats = 0.0625;

        /// <summary>
        /// WH-1d (D5): the bass lead-in. For every planned lead-in point inside
        /// [<paramref name="segStart"/>, <paramref name="segEnd"/>) the hit
        /// sounding there is cut and a short dead note (same pitch) is struck.
        /// No lead-in in range => the same hits (byte-identical).
        /// </summary>
        public static List<ChordArticulator.Hit> ApplyLeadIns(
            IReadOnlyList<ChordArticulator.Hit> hits, IReadOnlyList<Entry> plan,
            double segStart, double segEnd)
        {
            var h = hits.Select(x => new Item(x.StartBeats, x.DurBeats, x.Velocity, x.NoteIndex)).ToList();
            bool any = false;
            if (plan != null)
                foreach (var q in plan)
                {
                    if (!q.HasLead || q.leadAt < segStart - Eps || q.leadAt >= segEnd - Eps) continue;
                    double l = q.leadAt;
                    int k = h.FindIndex(y => y.s < l - Eps && y.s + y.d > l + Eps);
                    int ni = -1;
                    if (k >= 0) { var x = h[k]; x.d = l - x.s; h[k] = x; ni = x.ni; }
                    else { int pk = h.FindLastIndex(y => y.s <= l + Eps); if (pk >= 0) ni = h[pk].ni; }
                    h.Add(new Item(l, Math.Min(LeadDeadBeats, Math.Max(Eps, q.at - l)), LeadDeadVelocity, ni));
                    any = true;
                }
            if (!any) return hits.ToList();
            return h.Select((x, i) => (x, i))
                    .OrderBy(t => t.x.s).ThenBy(t => t.i)
                    .Select(t => new ChordArticulator.Hit(t.x.s, t.x.d, t.x.v, t.x.ni))
                    .ToList();
        }

        /// <summary>
        /// The plan input both readers build the same way (bass MGP-BASS-TILE-1
        /// tiling): one pass sorted by start; when the progression is shorter
        /// than the part it repeats, truncated at the part end.
        /// </summary>
        public static List<Event> BuildEvents(
            IEnumerable<(int startStep, int lengthSteps)> onePass,
            int stepsPerBeat, int patternSteps, int partSteps)
        {
            var pass = onePass.OrderBy(e => e.startStep).ToList();
            var outList = new List<Event>();
            int spb = Math.Max(1, stepsPerBeat);
            if (pass.Count > 0 && patternSteps < partSteps)
            {
                for (int rep = 0; rep * patternSteps < partSteps; rep++)
                    foreach (var e in pass)
                    {
                        int st = e.startStep + rep * patternSteps;
                        if (st >= partSteps) break;
                        outList.Add(new Event(st / (double)spb, Math.Max(1, e.lengthSteps) / (double)spb));
                    }
            }
            else
                foreach (var e in pass)
                    outList.Add(new Event(e.startStep / (double)spb, Math.Max(1, e.lengthSteps) / (double)spb));
            return outList;
        }

        /// <summary>Lookup key of a nominal start (1/960 beat).</summary>
        public static long Key(double beats) => (long)Math.Floor(beats * 960 + 0.5);

        /// <summary>Plan indexed by nominal start, for the emission loops.</summary>
        public static Dictionary<long, Entry> Index(List<Entry> plan)
        {
            var d = new Dictionary<long, Entry>(plan?.Count ?? 0);
            if (plan != null)
                foreach (var p in plan) d[Key(p.nominal)] = p;
            return d;
        }

        public static Entry Find(Dictionary<long, Entry> index, double nominal)
            => index != null && index.TryGetValue(Key(nominal), out var p) ? p : null;

        private struct Item
        {
            public double s, d; public int v, ni;
            public Item(double s, double d, int v, int ni) { this.s = s; this.d = d; this.v = v; this.ni = ni; }
        }

        private static int JsRound(double x) => (int)Math.Floor(x + 0.5);
        private static int Mod(int a, int m) => ((a % m) + m) % m;
        private static int FloorDiv(int a, int m) => (int)Math.Floor(a / (double)m);
    }
}
