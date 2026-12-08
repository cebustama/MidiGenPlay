using System;
using System.Collections.Generic;
using Melanchall.DryWetMidi.Standards;
using static MidiGenPlay.Composition.BasslineCardConfigSO;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-COMP-ACCENT-1 (V4) — the accent-follow planner shared by the bass
    /// and the backing (chords). It generalizes MGP-BASS-ACCENT-1's
    /// <see cref="BassAccentFollow"/>, which now delegates here. With every V4
    /// option at its default the result is the ACCENT-1 plan exactly.
    ///
    /// Pure and RNG-free. The caller expands one chord event into "atoms" (one
    /// sounding hit each, already through the articulation engine), calls
    /// <see cref="PlanEvent"/>, and emits the result.
    ///
    /// Rules (ACCENT-1, unchanged):
    /// <list type="bullet">
    /// <item>An accent is STRONG when <c>weight ≥ threshold</c>.</item>
    /// <item>Reinforce: an atom that STARTS on a strong accent gets +boost; any
    /// other atom −offCut (never below <see cref="OffCutFloor"/> by the cut).</item>
    /// <item>Attacks: a strong accent strictly inside a re-strikable atom splits
    /// it (≥ <see cref="MinGapBeats"/> from its start and end). Per bar at most
    /// <c>maxAttacksPerBar</c> new hits; heaviest first, ties to the earlier.</item>
    /// <item>Fill accents never create hits in Gap mode.</item>
    /// <item>A piece followed by a new hit lasts <see cref="RearticulateFraction"/>
    /// of its span.</item>
    /// </list>
    /// V4 additions (decided in the listening test, 2026-11-20):
    /// <list type="bullet">
    /// <item>The budget counts INSTANTS: simultaneous atoms (Bossa's low and
    /// upper voices) split at the same instant for one slot (D2=A).</item>
    /// <item><see cref="AccentFollowMode.AttacksAndGaps"/>: a strong accent that
    /// falls in silence inside the event gets a short new hit (D9=A).</item>
    /// <item><c>stabBeats</c> caps the length of re-strikes and new hits (D7=C).</item>
    /// <item><c>fullChordOnAccent</c>: an arpeggio / register hit on an accent
    /// plays the full chord, with <c>fullChordBoost</c>.</item>
    /// <item>Forced beats (fill entry / close): always taken, outside the budget,
    /// the threshold, Gap and the claims.</item>
    /// <item>Claimed beats (new hits of a track that composed earlier) are
    /// skipped when <c>avoidClaimedAccents</c> (D10).</item>
    /// </list>
    /// </summary>
    public static class AccentFollowPlanner
    {
        public const double MatchEps = 1e-4;
        public const double MinGapBeats = 0.25;
        public const double RearticulateFraction = 0.9;
        public const int OffCutFloor = 50;
        /// <summary>Longest gap hit when stabBeats is 0 (sustain).</summary>
        public const double GapHitMaxBeats = 0.5;

        /// <summary>Hit index meaning "the full chord" (ChordArticulator's -1).</summary>
        public const int FullChord = -1;

        public struct Atom
        {
            public double start;
            public double dur;
            public int velocity;
            /// <summary>Opaque caller index to recover the notes; -1 on a gap hit
            /// (the caller maps it to the event's full note set).</summary>
            public int source;
            /// <summary>ChordArticulator.Hit.NoteIndex (-1 full chord, -2 upper
            /// voices, ≥ 0 one sorted note). The bass passes -1.</summary>
            public int noteIndex;
            public bool canAttack;
            /// <summary>Output: a re-strike or a gap hit created here.</summary>
            public bool isAttack;
            /// <summary>Output: starts on a strong accent, or is new.</summary>
            public bool onAccent;
            /// <summary>Output: a gap hit (no atom was sounding there).</summary>
            public bool isGapHit;
        }

        /// <summary>Per-event inputs that are not card settings.</summary>
        public struct EventInfo
        {
            /// <summary>The chord event window [from, end): gap hits live inside it.</summary>
            public double from;
            public double end;
            /// <summary>Base velocity of the event (gap hits use the metric curve over it).</summary>
            public int baseVelocity;
            /// <summary>Beats forced in (fill entry / close). May be null.</summary>
            public IReadOnlyList<double> forced;
            /// <summary>Beats already struck by an earlier track. May be null.</summary>
            public IReadOnlyList<double> claimed;
            /// <summary>Keep ACCENT-1's output order (each atom followed by its own
            /// pieces) instead of sorting by start. The bass sets it so a card
            /// with an overlapping figure stays byte-identical; gap hits still
            /// force the sort (they are new in V4).</summary>
            public bool keepAtomOrder;
        }

        public static bool IsStrong(MidiGenerator.AccentPoint a, float threshold) =>
            a.weight >= threshold - 1e-6f;

        public static int BarOf(double beat, int beatsPerBar) =>
            (int)Math.Floor(beat / Math.Max(1, beatsPerBar) + 1e-9);

        static bool Has(IReadOnlyList<double> list, double beat)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
                if (Math.Abs(list[i] - beat) <= MatchEps) return true;
            return false;
        }

        static bool IsFollowing(AccentFollowMode m) =>
            m == AccentFollowMode.Reinforce || m == AccentFollowMode.Attacks ||
            m == AccentFollowMode.AttacksAndGaps;

        static bool Strikes(AccentFollowMode m) =>
            m == AccentFollowMode.Attacks || m == AccentFollowMode.AttacksAndGaps;

        /// <summary>
        /// Plans one chord event. <paramref name="atoms"/> must be sorted by
        /// start. <paramref name="newHitsPerBar"/> carries the per-bar budget
        /// across events (caller-owned; one dictionary per render).
        /// </summary>
        public static List<Atom> PlanEvent(
            IReadOnlyList<Atom> atoms,
            IReadOnlyList<MidiGenerator.AccentPoint> accents,
            AccentFollowSettings s,
            EventInfo ev,
            int beatsPerBar,
            Dictionary<int, int> newHitsPerBar)
        {
            var result = new List<Atom>();
            if (atoms == null || atoms.Count == 0) return result;
            if (s == null || !IsFollowing(s.mode) || accents == null || accents.Count == 0)
            {
                result.AddRange(atoms);
                return result;
            }

            bool IsForced(double beat) => Has(ev.forced, beat);

            // Strong accents (plus forced ones), beat-sorted.
            var strong = new List<MidiGenerator.AccentPoint>();
            foreach (var a in accents)
                if (IsStrong(a, s.threshold) || IsForced(a.beat)) strong.Add(a);
            strong.Sort((x, y) => x.beat.CompareTo(y.beat));

            bool OnStrong(double beat)
            {
                foreach (var a in strong)
                    if (Math.Abs(a.beat - beat) <= MatchEps) return true;
                return false;
            }

            // --- new hits: candidates (atom index or -1 = gap, beat) ---
            var chosen = new List<(int atom, double beat)>();
            if (Strikes(s.mode))
            {
                bool gaps = s.mode == AccentFollowMode.AttacksAndGaps;
                var cands = new List<(int atom, double beat, float w, bool forced)>();
                foreach (var a in strong)
                {
                    bool f = IsForced(a.beat);
                    if (!f && a.isFill && s.fillMode == AccentFillMode.Gap) continue;
                    if (!f && s.avoidClaimedAccents && Has(ev.claimed, a.beat)) continue;
                    bool inside = false;
                    for (int i = 0; i < atoms.Count; i++)
                    {
                        var at = atoms[i];
                        double end = at.start + at.dur;
                        if (a.beat >= at.start - MatchEps && a.beat < end - MatchEps) inside = true;
                        if (!at.canAttack) continue;
                        if (a.beat < at.start + MinGapBeats - MatchEps) continue;
                        if (a.beat > end - MinGapBeats + MatchEps) continue;
                        cands.Add((i, a.beat, a.weight, f));
                    }
                    if (!inside && (gaps || f) &&
                        a.beat >= ev.from - MatchEps && a.beat < ev.end - MatchEps)
                        cands.Add((-1, a.beat, a.weight, f));
                }

                // Forced first, then heaviest, ties to the earlier beat. Stable
                // for equal keys (same instant, different atoms): insertion order.
                var order = new List<int>(cands.Count);
                for (int i = 0; i < cands.Count; i++) order.Add(i);
                order.Sort((ia, ib) =>
                {
                    var x = cands[ia]; var y = cands[ib];
                    int c = y.forced.CompareTo(x.forced);
                    if (c != 0) return c;
                    c = y.w.CompareTo(x.w);
                    if (c != 0) return c;
                    c = x.beat.CompareTo(y.beat);
                    return c != 0 ? c : ia.CompareTo(ib);
                });

                var instants = new List<double>();
                foreach (int idx in order)
                {
                    var c = cands[idx];
                    bool same = false;
                    foreach (var t in instants)
                        if (Math.Abs(t - c.beat) <= MatchEps) { same = true; break; }
                    if (same) { chosen.Add((c.atom, c.beat)); continue; }

                    int bar = BarOf(c.beat, beatsPerBar);
                    newHitsPerBar.TryGetValue(bar, out int used);
                    if (!c.forced)
                    {
                        if (used >= s.maxAttacksPerBar) continue;
                        bool tooClose = false;
                        foreach (var t in instants)
                            if (Math.Abs(t - c.beat) < MinGapBeats - MatchEps) { tooClose = true; break; }
                        if (tooClose) continue;
                        newHitsPerBar[bar] = used + 1;
                    }
                    instants.Add(c.beat);
                    chosen.Add((c.atom, c.beat));
                }
            }

            int boost = Math.Max(0, s.velocityBoost);
            int fullBoost = Math.Max(0, s.fullChordBoost);
            double stab = Math.Max(0.0, s.stabBeats);

            // --- emit the atoms, split where chosen ---
            for (int i = 0; i < atoms.Count; i++)
            {
                var at = atoms[i];
                bool on = OnStrong(at.start);
                bool full0 = on && s.fullChordOnAccent && at.noteIndex != FullChord;
                int v0 = on
                    ? Math.Min(127, at.velocity + (full0 ? fullBoost : boost))
                    : CutVelocity(at.velocity, Math.Max(0, s.offVelocityCut));

                var cuts = new List<double>();
                foreach (var ch in chosen)
                    if (ch.atom == i && !Has(cuts, ch.beat)) cuts.Add(ch.beat);
                cuts.Sort();

                if (cuts.Count == 0)
                {
                    at.velocity = v0; at.onAccent = on; at.isAttack = false; at.isGapHit = false;
                    if (full0) at.noteIndex = FullChord;
                    result.Add(at);
                    continue;
                }

                double atEnd = at.start + at.dur;
                var starts = new List<double> { at.start };
                starts.AddRange(cuts);
                bool fullK = s.fullChordOnAccent && at.noteIndex != FullChord;
                for (int k = 0; k < starts.Count; k++)
                {
                    double ps = starts[k];
                    double pe = k + 1 < starts.Count ? starts[k + 1] : atEnd;
                    double dur = k + 1 < starts.Count ? (pe - ps) * RearticulateFraction : pe - ps;
                    if (k > 0 && stab > 0) dur = Math.Min(dur, stab);
                    result.Add(new Atom
                    {
                        start = ps,
                        dur = dur,
                        velocity = k == 0 ? v0 : Math.Min(127, at.velocity + (fullK ? fullBoost : boost)),
                        source = at.source,
                        noteIndex = k == 0 ? (full0 ? FullChord : at.noteIndex)
                                           : (fullK ? FullChord : at.noteIndex),
                        canAttack = at.canAttack,
                        isAttack = k > 0,
                        onAccent = k > 0 || on,
                    });
                }
            }

            // --- gap hits (new notes where nothing was sounding) ---
            var gapBeats = new List<double>();
            foreach (var ch in chosen)
                if (ch.atom == -1 && !Has(gapBeats, ch.beat)) gapBeats.Add(ch.beat);
            gapBeats.Sort();
            foreach (double b in gapBeats)
            {
                bool taken = false;
                foreach (var o in result)
                    if (Math.Abs(o.start - b) <= MatchEps) { taken = true; break; }
                if (taken) continue;
                double next = ev.end;
                foreach (var at in atoms)
                    if (at.start > b + MatchEps && at.start < next) next = at.start;
                double dur = Math.Min(GapHitMaxBeats, (next - b) * RearticulateFraction);
                if (stab > 0) dur = Math.Min(dur, stab);
                if (dur <= 0) continue;
                result.Add(new Atom
                {
                    start = b,
                    dur = dur,
                    velocity = Math.Min(127, ChordArticulator.CurvedVelocity(b, beatsPerBar, ev.baseVelocity) + boost),
                    source = -1,
                    noteIndex = FullChord,
                    canAttack = false,
                    isAttack = true,
                    onAccent = true,
                    isGapHit = true,
                });
            }

            if (gapBeats.Count > 0 || !ev.keepAtomOrder)
            {
                // Stable sort by start: gap hits were appended at the end, and
                // the pieces of overlapping atoms (Bossa's low and upper
                // voices) interleave. Atoms that never overlap (the bass) are
                // already in order, so their sequence is unchanged.
                var idx = new List<int>(result.Count);
                for (int i = 0; i < result.Count; i++) idx.Add(i);
                idx.Sort((a, b) =>
                {
                    int c = result[a].start.CompareTo(result[b].start);
                    return c != 0 ? c : a.CompareTo(b);
                });
                var sorted = new List<Atom>(result.Count);
                foreach (int i in idx) sorted.Add(result[i]);
                result = sorted;
            }
            return result;
        }

        public static int CutVelocity(int v, int cut)
        {
            if (cut <= 0) return v;
            return Math.Max(v - cut, Math.Min(v, OffCutFloor));
        }

        // ------------------------------------------------------------------
        // Inputs: lanes, fill edges, claims
        // ------------------------------------------------------------------

        /// <summary>D8=B: the drum lane an instrument belongs to.</summary>
        public static AccentLanes LaneOf(GeneralMidiPercussion p)
        {
            switch (p)
            {
                case GeneralMidiPercussion.AcousticBassDrum:
                case GeneralMidiPercussion.BassDrum1:
                    return AccentLanes.Kick;
                case GeneralMidiPercussion.AcousticSnare:
                case GeneralMidiPercussion.ElectricSnare:
                case GeneralMidiPercussion.SideStick:
                case GeneralMidiPercussion.HandClap:
                    return AccentLanes.Snare;
                case GeneralMidiPercussion.LowFloorTom:
                case GeneralMidiPercussion.HighFloorTom:
                case GeneralMidiPercussion.LowTom:
                case GeneralMidiPercussion.LowMidTom:
                case GeneralMidiPercussion.HiMidTom:
                case GeneralMidiPercussion.HighTom:
                    return AccentLanes.Toms;
                case GeneralMidiPercussion.CrashCymbal1:
                case GeneralMidiPercussion.CrashCymbal2:
                case GeneralMidiPercussion.RideCymbal1:
                case GeneralMidiPercussion.RideCymbal2:
                case GeneralMidiPercussion.RideBell:
                case GeneralMidiPercussion.ChineseCymbal:
                case GeneralMidiPercussion.SplashCymbal:
                    return AccentLanes.Cymbals;
                case GeneralMidiPercussion.ClosedHiHat:
                case GeneralMidiPercussion.PedalHiHat:
                case GeneralMidiPercussion.OpenHiHat:
                    return AccentLanes.HiHat;
                default:
                    return AccentLanes.Percussion;
            }
        }

        /// <summary>
        /// D8=B: the accents a follower hears through its lane filter.
        /// <see cref="AccentLanes.All"/> returns <paramref name="published"/>
        /// itself (pre-V4, byte-identical). Otherwise the accents are re-derived
        /// from the onsets of the kept lanes with <see cref="AccentDeriver"/>, and
        /// <c>isFill</c> is copied from the published accent at the same beat.
        /// Without onsets the published list is returned unfiltered.
        /// </summary>
        public static List<MidiGenerator.AccentPoint> FilterByLanes(
            List<MidiGenerator.AccentPoint> published,
            IReadOnlyList<MidiGenerator.RhythmOnset> onsets,
            AccentLanes lanes)
        {
            if (published == null) return null;
            if ((lanes & AccentLanes.All) == AccentLanes.All) return published;
            if (onsets == null || onsets.Count == 0) return published;

            var kept = new List<MidiGenerator.RhythmOnset>();
            foreach (var o in onsets)
                if ((LaneOf(o.instrument) & lanes) != 0) kept.Add(o);
            var derived = AccentDeriver.FromOnsets(kept);
            for (int i = 0; i < derived.Count; i++)
            {
                var d = derived[i];
                foreach (var p in published)
                    if (Math.Abs(p.beat - d.beat) <= AccentDeriver.SameInstantEpsilon)
                    { d.isFill = p.isFill; break; }
                derived[i] = d;
            }
            return derived;
        }

        /// <summary>
        /// The first and last accent of every fill: a fill is a run of
        /// consecutive <c>isFill</c> accents in <paramref name="published"/>
        /// (beat order). Weak accents count: the drummer's last stroke is the
        /// close even when it is soft.
        /// </summary>
        public static void FillEdges(
            IReadOnlyList<MidiGenerator.AccentPoint> published,
            List<double> entries, List<double> closes)
        {
            if (published == null) return;
            var sorted = new List<MidiGenerator.AccentPoint>(published);
            sorted.Sort((x, y) => x.beat.CompareTo(y.beat));
            bool inFill = false;
            double last = 0;
            foreach (var a in sorted)
            {
                if (a.isFill)
                {
                    if (!inFill) entries?.Add(a.beat);
                    inFill = true;
                    last = a.beat;
                }
                else if (inFill)
                {
                    closes?.Add(last);
                    inFill = false;
                }
            }
            if (inFill) closes?.Add(last);
        }

        /// <summary>The forced beats for a settings block: fill entries and/or closes.</summary>
        public static List<double> ForcedBeats(
            IReadOnlyList<MidiGenerator.AccentPoint> published, AccentFollowSettings s)
        {
            var forced = new List<double>();
            if (s == null || published == null || (!s.fillEntryHit && !s.fillCloseHit)) return forced;
            var entries = new List<double>();
            var closes = new List<double>();
            FillEdges(published, entries, closes);
            if (s.fillEntryHit) forced.AddRange(entries);
            if (s.fillCloseHit)
                foreach (var c in closes) if (!Has(forced, c)) forced.Add(c);
            forced.Sort();
            return forced;
        }

        /// <summary>
        /// Forced beats exist even when the lane filter does not hear them: the
        /// published accent at each forced beat is added back to
        /// <paramref name="heard"/> (beat order). Returns <paramref name="heard"/>
        /// itself when nothing is missing.
        /// </summary>
        public static List<MidiGenerator.AccentPoint> WithForced(
            List<MidiGenerator.AccentPoint> heard,
            IReadOnlyList<MidiGenerator.AccentPoint> published,
            IReadOnlyList<double> forced)
        {
            if (heard == null || published == null || forced == null || forced.Count == 0) return heard;
            List<MidiGenerator.AccentPoint> merged = null;
            foreach (var f in forced)
            {
                bool present = false;
                foreach (var a in heard)
                    if (Math.Abs(a.beat - f) <= MatchEps) { present = true; break; }
                if (present) continue;
                foreach (var p in published)
                    if (Math.Abs(p.beat - f) <= MatchEps)
                    {
                        merged ??= new List<MidiGenerator.AccentPoint>(heard);
                        merged.Add(p);
                        break;
                    }
            }
            if (merged == null) return heard;
            merged.Sort((x, y) => x.beat.CompareTo(y.beat));
            return merged;
        }

        /// <summary>
        /// D10: the claims a follower publishes after planning — the instants
        /// where it made a NEW hit, weight 1, isFill copied from the accents.
        /// </summary>
        public static List<MidiGenerator.AccentPoint> ClaimsOf(
            IEnumerable<Atom> planned, IReadOnlyList<MidiGenerator.AccentPoint> published)
        {
            var beats = new List<double>();
            foreach (var a in planned)
                if (a.isAttack && !Has(beats, a.start)) beats.Add(a.start);
            beats.Sort();
            var claims = new List<MidiGenerator.AccentPoint>(beats.Count);
            foreach (var b in beats)
            {
                bool fill = false;
                if (published != null)
                    foreach (var p in published)
                        if (Math.Abs(p.beat - b) <= MatchEps) { fill = p.isFill; break; }
                claims.Add(new MidiGenerator.AccentPoint { beat = b, weight = 1f, isFill = fill });
            }
            return claims;
        }

        /// <summary>D10: the claimed beats of every role in <paramref name="others"/>
        /// that has already published (null-safe).</summary>
        public static List<double> ClaimedBeats(
            Func<SongConfig.PartConfig, TrackRole, List<MidiGenerator.AccentPoint>> get,
            SongConfig.PartConfig part, params TrackRole[] others)
        {
            var beats = new List<double>();
            if (get == null) return beats;
            foreach (var r in others)
            {
                var list = get(part, r);
                if (list == null) continue;
                foreach (var a in list) if (!Has(beats, a.beat)) beats.Add(a.beat);
            }
            beats.Sort();
            return beats;
        }

        // ── MGP-BAND-CONNECTION-4 (R4-1): the unison gesture ───────────────
        // The chords compose first, so the unison is always "the bass strikes
        // the chords' new hits" (their claims). Whose hits they ARE is decided
        // on the chords' side (HeardInUnisonBars). Pure, no rng.

        /// <summary>A bar budget that is already spent: only forced beats strike.</summary>
        public const int NoBudget = 1 << 20;

        /// <summary>
        /// The bass's side of the unison. Every claim of the chords that falls in a
        /// unison bar becomes a forced beat (added to <paramref name="forced"/>) and,
        /// when the bass does not hear an accent there, an accent of weight 1.
        /// Unless <paramref name="keepOwnHits"/>, the bar's own budget is spent
        /// (<paramref name="barBudget"/>), so in that bar the bass strikes exactly
        /// where the chords do. A unison bar without claims is left alone. Returns
        /// <paramref name="heard"/> itself when no accent had to be added.
        /// </summary>
        public static List<MidiGenerator.AccentPoint> CopyClaimsInUnisonBars(
            List<MidiGenerator.AccentPoint> heard,
            IReadOnlyList<MidiGenerator.AccentPoint> claims,
            Func<int, bool> isUnisonBar, int beatsPerBar, bool keepOwnHits,
            List<double> forced, Dictionary<int, int> barBudget, out int copied)
        {
            copied = 0;
            if (heard == null || claims == null || claims.Count == 0 ||
                isUnisonBar == null || forced == null) return heard;
            List<MidiGenerator.AccentPoint> merged = null;
            foreach (var c in claims)
            {
                int bar = BarOf(c.beat, beatsPerBar);
                if (!isUnisonBar(bar)) continue;
                if (!Has(forced, c.beat)) forced.Add(c.beat);
                copied++;
                if (!keepOwnHits && barBudget != null) barBudget[bar] = NoBudget;
                bool present = false;
                foreach (var a in merged ?? heard)
                    if (Math.Abs(a.beat - c.beat) <= MatchEps) { present = true; break; }
                if (present) continue;
                merged ??= new List<MidiGenerator.AccentPoint>(heard);
                merged.Add(new MidiGenerator.AccentPoint { beat = c.beat, weight = 1f, isFill = c.isFill });
            }
            if (copied > 0) forced.Sort();
            if (merged == null) return heard;
            merged.Sort((x, y) => x.beat.CompareTo(y.beat));
            return merged;
        }

        /// <summary>
        /// The chords' side when the unison is led by the bass (or by both): in the
        /// unison bars the chords hear <paramref name="unisonLanes"/> instead of their
        /// own lanes; elsewhere <paramref name="heardOwn"/>. Beat order.
        /// </summary>
        public static List<MidiGenerator.AccentPoint> HeardInUnisonBars(
            List<MidiGenerator.AccentPoint> heardOwn,
            List<MidiGenerator.AccentPoint> published,
            IReadOnlyList<MidiGenerator.RhythmOnset> onsets,
            AccentLanes unisonLanes, Func<int, bool> isUnisonBar, int beatsPerBar)
        {
            if (heardOwn == null || published == null || isUnisonBar == null) return heardOwn;
            var inUnison = FilterByLanes(published, onsets, unisonLanes) ?? published;
            var result = new List<MidiGenerator.AccentPoint>();
            foreach (var a in heardOwn) if (!isUnisonBar(BarOf(a.beat, beatsPerBar))) result.Add(a);
            foreach (var a in inUnison) if (isUnisonBar(BarOf(a.beat, beatsPerBar))) result.Add(a);
            result.Sort((x, y) => x.beat.CompareTo(y.beat));
            return result;
        }

        // ── MGP-COMP-ACCENT-2 (D11=A): Random mode ─────────────────────────
        // The track seed picks one combination from curated lists, so a card
        // explores without knobs. Threshold, bar budget, boost, cut, fill mode,
        // full-chord boost and avoidClaimed stay the card's. Pure: a hash of
        // the track seed, no rng draw, so every other stream is untouched.

        public static readonly AccentFollowMode[] RandomModes =
            { AccentFollowMode.Reinforce, AccentFollowMode.Attacks, AccentFollowMode.AttacksAndGaps };
        public static readonly float[] RandomStabs = { 0f, 0.5f, 0.25f };
        public static readonly AccentLanes[] RandomLanes =
        {
            AccentLanes.All, AccentLanes.Snare | AccentLanes.Cymbals,
            AccentLanes.Kick, AccentLanes.Kick | AccentLanes.Snare,
        };

        /// <summary>The seed the Random mode draws from (stable across platforms).</summary>
        public static int RandomSeed(int trackSeed) =>
            SongOrchestrator.StableHash32($"{trackSeed}|accentRandom");

        /// <summary>
        /// The block a follower renders with. Not Random: <paramref name="card"/>
        /// itself (same reference, so nothing changes). Random: a copy with
        /// mode, stab, lanes, fullChordOnAccent and the fill hits picked by
        /// <paramref name="trackSeed"/>. Null-safe.
        /// </summary>
        public static AccentFollowSettings ResolveRandom(AccentFollowSettings card, int trackSeed,
            out bool fromRandom)
        {
            fromRandom = card != null && card.mode == AccentFollowMode.Random;
            if (!fromRandom) return card;
            uint h = unchecked((uint)RandomSeed(trackSeed));
            int Next(int n) { int v = (int)(h % (uint)n); h /= (uint)n; return v; }
            var c = card.Clone();
            c.mode = RandomModes[Next(RandomModes.Length)];
            c.stabBeats = RandomStabs[Next(RandomStabs.Length)];
            c.lanes = RandomLanes[Next(RandomLanes.Length)];
            c.fullChordOnAccent = Next(2) == 1;
            int fill = Next(4);   // 0 none, 1 entry, 2 close, 3 both
            c.fillEntryHit = (fill & 1) != 0;
            c.fillCloseHit = (fill & 2) != 0;
            return c;
        }
    }
}
