using System;
using System.Collections.Generic;
using UnityEngine;
using static MidiGenPlay.Composition.BasslineCardConfigSO;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-BASS-ACCENT-1 — the bass follows the accents the Rhythm track
    /// publishes (<c>ctx.GetAccentsForPart(part, TrackRole.Rhythm)</c>).
    ///
    /// Pure and RNG-free (D6=A): a function of the bass's own planned hits
    /// ("atoms": one sounding note or chord each, already through the
    /// articulation engine) and the published accents. The composer expands
    /// each chord event into atoms, calls <see cref="PlanEvent"/>, and emits
    /// the result as 1-hit Block segments.
    ///
    /// Rules (D1=A+B, D3=A, D4=B; numbers from Music Lab, 2026-11-12):
    /// <list type="bullet">
    /// <item>An accent is STRONG when <c>weight ≥ threshold</c>.</item>
    /// <item>Reinforce: an atom that STARTS on a strong accent (±<see cref="MatchEps"/>)
    /// gets <c>+boost</c>; any other atom gets <c>−offCut</c>, never pushed
    /// below <see cref="OffCutFloor"/> by the cut. Fill accents reinforce too.</item>
    /// <item>Attacks (mode Attacks only): a strong accent strictly INSIDE an
    /// atom that may be re-struck (<see cref="Atom.canAttack"/>: the decoupled
    /// single-note figure — long note or pulse; never walk or pocket hits)
    /// splits it there: same notes, velocity <c>original + boost</c>. At least
    /// <see cref="MinGapBeats"/> from the atom's start, its end and any other
    /// new attack. Per bar at most <c>maxAttacksPerBar</c> new attacks; inside
    /// one event the heaviest win, ties to the earlier. The bar budget is
    /// shared across the events of a bar (events are planned in order).</item>
    /// <item>Fill accents (<c>isFill</c>) never create attacks in Gap mode.</item>
    /// <item>A piece followed by a new attack is shortened to
    /// <see cref="RearticulateFraction"/> of its span so the re-strike is heard.</item>
    /// </list>
    /// </summary>
    public static class BassAccentFollow
    {
        public const double MatchEps = 1e-4;
        public const double MinGapBeats = 0.25;
        public const double RearticulateFraction = 0.9;
        public const int OffCutFloor = 50;

        public struct Settings
        {
            public AccentFollowMode mode;
            public float threshold;
            public int maxAttacksPerBar;
            public int boost;
            public int offCut;
            public AccentFillMode fillMode;

            public static Settings FromCard(BasslineCardConfigSO card)
            {
                if (card == null) return new Settings
                {
                    mode = AccentFollowMode.Off, threshold = AccentDeriver.StrongThreshold,
                    maxAttacksPerBar = 4, boost = 16, offCut = 8, fillMode = AccentFillMode.Gap,
                };
                return new Settings
                {
                    mode = card.accentFollow,
                    threshold = card.accentThreshold,
                    maxAttacksPerBar = Mathf.Max(0, card.accentMaxAttacksPerBar),
                    boost = Mathf.Max(0, card.accentVelocityBoost),
                    offCut = Mathf.Max(0, card.accentOffVelocityCut),
                    fillMode = card.accentFillMode,
                };
            }
        }

        /// <summary>One planned bass hit. <see cref="source"/> is an opaque
        /// index the caller uses to recover the notes.</summary>
        public struct Atom
        {
            public double start;
            public double dur;
            public int velocity;
            public int source;
            public bool canAttack;
            /// <summary>Output only: true for a re-strike created here.</summary>
            public bool isAttack;
            /// <summary>Output only: true when the atom starts on a strong accent
            /// (reinforced) or is a new attack.</summary>
            public bool onAccent;
        }

        public static bool IsStrong(MidiGenerator.AccentPoint a, float threshold) =>
            a.weight >= threshold - 1e-6f;

        public static int BarOf(double beat, int beatsPerBar) =>
            (int)Math.Floor(beat / Math.Max(1, beatsPerBar) + 1e-9);

        /// <summary>
        /// Plans one chord event. <paramref name="atoms"/> must be sorted by
        /// start. <paramref name="attacksPerBar"/> carries the per-bar budget
        /// across events (caller-owned; one dictionary per render).
        /// </summary>
        public static List<Atom> PlanEvent(
            IReadOnlyList<Atom> atoms,
            IReadOnlyList<MidiGenerator.AccentPoint> accents,
            Settings s,
            int beatsPerBar,
            Dictionary<int, int> attacksPerBar)
        {
            var result = new List<Atom>();
            if (atoms == null || atoms.Count == 0) return result;
            if (s.mode == AccentFollowMode.Off || accents == null || accents.Count == 0)
            {
                result.AddRange(atoms);
                return result;
            }

            // Strong accents, beat-sorted (published lists are; don't rely on it).
            var strong = new List<MidiGenerator.AccentPoint>();
            foreach (var a in accents)
                if (IsStrong(a, s.threshold)) strong.Add(a);
            strong.Sort((x, y) => x.beat.CompareTo(y.beat));

            bool OnStrong(double beat)
            {
                foreach (var a in strong)
                    if (Math.Abs(a.beat - beat) <= MatchEps) return true;
                return false;
            }

            // --- attacks: choose (atom index, beat) pairs ---
            var chosen = new List<(int atom, double beat)>();
            if (s.mode == AccentFollowMode.Attacks && s.maxAttacksPerBar > 0)
            {
                var cands = new List<(int atom, double beat, float w, int bar)>();
                for (int i = 0; i < atoms.Count; i++)
                {
                    var at = atoms[i];
                    if (!at.canAttack) continue;
                    double end = at.start + at.dur;
                    foreach (var a in strong)
                    {
                        if (a.isFill && s.fillMode == AccentFillMode.Gap) continue;
                        if (a.beat < at.start + MinGapBeats - MatchEps) continue;
                        if (a.beat > end - MinGapBeats + MatchEps) continue;
                        cands.Add((i, a.beat, a.weight, BarOf(a.beat, beatsPerBar)));
                    }
                }

                cands.Sort((x, y) =>
                {
                    int c = y.w.CompareTo(x.w);
                    return c != 0 ? c : x.beat.CompareTo(y.beat);
                });

                foreach (var c in cands)
                {
                    attacksPerBar.TryGetValue(c.bar, out int used);
                    if (used >= s.maxAttacksPerBar) continue;
                    bool tooClose = false;
                    foreach (var ch in chosen)
                        if (Math.Abs(ch.beat - c.beat) < MinGapBeats - MatchEps) { tooClose = true; break; }
                    if (tooClose) continue;
                    chosen.Add((c.atom, c.beat));
                    attacksPerBar[c.bar] = used + 1;
                }
            }

            // --- emit ---
            for (int i = 0; i < atoms.Count; i++)
            {
                var at = atoms[i];
                bool on = OnStrong(at.start);
                int v0 = on ? Math.Min(127, at.velocity + s.boost) : CutVelocity(at.velocity, s.offCut);

                var cuts = new List<double>();
                foreach (var ch in chosen) if (ch.atom == i) cuts.Add(ch.beat);
                cuts.Sort();

                if (cuts.Count == 0)
                {
                    at.velocity = v0; at.onAccent = on; at.isAttack = false;
                    result.Add(at);
                    continue;
                }

                double end = at.start + at.dur;
                var starts = new List<double> { at.start };
                starts.AddRange(cuts);
                for (int k = 0; k < starts.Count; k++)
                {
                    double ps = starts[k];
                    double pe = k + 1 < starts.Count ? starts[k + 1] : end;
                    double dur = k + 1 < starts.Count ? (pe - ps) * RearticulateFraction : pe - ps;
                    result.Add(new Atom
                    {
                        start = ps,
                        dur = dur,
                        velocity = k == 0 ? v0 : Math.Min(127, at.velocity + s.boost),
                        source = at.source,
                        canAttack = at.canAttack,
                        isAttack = k > 0,
                        onAccent = k > 0 || on,
                    });
                }
            }
            return result;
        }

        public static int CutVelocity(int v, int cut)
        {
            if (cut <= 0) return v;
            return Math.Max(v - cut, Math.Min(v, OffCutFloor));
        }
    }
}
