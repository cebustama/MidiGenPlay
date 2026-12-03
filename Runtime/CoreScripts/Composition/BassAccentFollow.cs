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
    /// MGP-COMP-ACCENT-1 (V4): the planning moved to the shared
    /// <see cref="AccentFollowPlanner"/>; this class keeps the ACCENT-1 API.
    /// The bass composer calls the shared planner directly so it gets the V4
    /// options (lanes, gaps, stab, fill hits, claims).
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
                return FromBlock(card.accentFollowSettings ?? new AccentFollowSettings());
            }

            /// <summary>MGP-BAND-CONNECTION-3: the same, from a block the connection
            /// level resolved.</summary>
            public static Settings FromBlock(AccentFollowSettings b)
            {
                return new Settings
                {
                    mode = b.mode,
                    threshold = b.threshold,
                    maxAttacksPerBar = Mathf.Max(0, b.maxAttacksPerBar),
                    boost = Mathf.Max(0, b.velocityBoost),
                    offCut = Mathf.Max(0, b.offVelocityCut),
                    fillMode = b.fillMode,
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
            AccentFollowPlanner.IsStrong(a, threshold);

        public static int BarOf(double beat, int beatsPerBar) =>
            AccentFollowPlanner.BarOf(beat, beatsPerBar);

        /// <summary>The ACCENT-1 settings as a V4 shared block (every V4 option
        /// at its default, i.e. off).</summary>
        public static AccentFollowSettings ToBlock(Settings s) => new AccentFollowSettings
        {
            mode = s.mode,
            threshold = s.threshold,
            maxAttacksPerBar = s.maxAttacksPerBar,
            velocityBoost = s.boost,
            offVelocityCut = s.offCut,
            fillMode = s.fillMode,
        };

        /// <summary>
        /// Plans one chord event. <paramref name="atoms"/> must be sorted by
        /// start. <paramref name="attacksPerBar"/> carries the per-bar budget
        /// across events (caller-owned; one dictionary per render).
        /// MGP-COMP-ACCENT-1: delegates to <see cref="AccentFollowPlanner"/>
        /// with the V4 options off — the ACCENT-1 plan exactly.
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
            // ACCENT-1 semantics: any non-Off mode reinforces (Phrases never
            // reaches here from the composer).
            if (s.mode == AccentFollowMode.Off || accents == null || accents.Count == 0)
            {
                result.AddRange(atoms);
                return result;
            }
            var block = ToBlock(s);
            if (block.mode == AccentFollowMode.Phrases) block.mode = AccentFollowMode.Reinforce;

            var input = new List<AccentFollowPlanner.Atom>(atoms.Count);
            foreach (var a in atoms)
                input.Add(new AccentFollowPlanner.Atom
                {
                    start = a.start, dur = a.dur, velocity = a.velocity, source = a.source,
                    noteIndex = AccentFollowPlanner.FullChord, canAttack = a.canAttack,
                });
            var planned = AccentFollowPlanner.PlanEvent(input, accents, block,
                new AccentFollowPlanner.EventInfo { keepAtomOrder = true },
                beatsPerBar, attacksPerBar);
            foreach (var p in planned)
                result.Add(new Atom
                {
                    start = p.start, dur = p.dur, velocity = p.velocity, source = p.source,
                    canAttack = p.canAttack, isAttack = p.isAttack, onAccent = p.onAccent,
                });
            return result;
        }

        public static int CutVelocity(int v, int cut) => AccentFollowPlanner.CutVelocity(v, cut);
    }
}
