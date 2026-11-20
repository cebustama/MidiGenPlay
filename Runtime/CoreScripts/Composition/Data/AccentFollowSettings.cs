using System;
using UnityEngine;
using static MidiGenPlay.Composition.BasslineCardConfigSO;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-COMP-ACCENT-1 (V4, D3=B / D8=B): which drum lanes a follower
    /// listens to. Flags; append-only bit values, never renumbered.
    /// <see cref="All"/> (default) = the published accents verbatim.
    /// </summary>
    [Flags]
    public enum AccentLanes
    {
        None = 0,
        Kick = 1 << 0,       // AcousticBassDrum, BassDrum1
        Snare = 1 << 1,      // snares, side stick, hand clap
        Toms = 1 << 2,       // every tom
        Cymbals = 1 << 3,    // crash, ride, ride bell, china, splash
        HiHat = 1 << 4,      // closed, pedal, open hi-hat
        Percussion = 1 << 5, // everything else (congas, cowbell, shakers…)
        All = Kick | Snare | Toms | Cymbals | HiHat | Percussion,
    }

    /// <summary>
    /// MGP-COMP-ACCENT-1 (V4, D3=B): the accent-follow block SHARED by the
    /// bass card (<see cref="BasslineCardConfigSO"/>) and the backing card
    /// (<see cref="BackingCardConfigSO"/>), and later the melody (2c). One
    /// meaning per field for every follower; the planner is
    /// <see cref="AccentFollowPlanner"/>. Every field added in V4 defaults to
    /// the pre-V4 behaviour, so a card that only sets the ACCENT-1 fields
    /// renders byte-identical.
    /// </summary>
    [Serializable]
    public class AccentFollowSettings
    {
        [Tooltip("Follow the drummer's published accents. Off (default) = " +
                 "byte-identical to previous output. Reinforce = notes that " +
                 "fall on a strong accent get +Velocity Boost. Attacks = " +
                 "Reinforce, and sustained notes are re-struck on strong " +
                 "accents that fall inside them. Attacks + Gaps = Attacks, and " +
                 "a short new hit where a strong accent falls in silence. " +
                 "Random = the track seed picks mode, stab, lanes, full chord " +
                 "and fill hits (the rest of this block stays). " +
                 "Phrases = bass only (Music Lab phrases). Needs a Rhythm track " +
                 "on a GRID pattern in the same part.")]
        public AccentFollowMode mode = AccentFollowMode.Off;

        [Tooltip("Accent weight (0..1) from which an accent counts as strong. " +
                 "Kick/snare/crash at full velocity weigh 1.0; a closed hat " +
                 "0.3. Default 0.6. Soft grooves (bossa) need ~0.35.")]
        [Range(0.05f, 1f)]
        public float threshold = 0.6f;

        [Tooltip("Maximum NEW hits per bar (re-strikes and gap hits). " +
                 "Simultaneous hits count once. The heaviest accents win; ties " +
                 "go to the earlier one. Fill entry/close hits are free.")]
        [Range(0, 16)]
        public int maxAttacksPerBar = 4;

        [Tooltip("Velocity added to notes on a strong accent and to new hits. " +
                 "Clamped to 127. Default 16 (Music Lab, 2026-11-12).")]
        [Range(0, 64)]
        public int velocityBoost = 16;

        [Tooltip("Velocity removed from notes NOT on a strong accent; never " +
                 "below 50. Default 8. 0 = untouched.")]
        [Range(0, 64)]
        public int offVelocityCut = 8;

        [Tooltip("Accents of a drum FILL. Gap (default) = no new hits inside " +
                 "a fill (reinforce still applies). Follow = like any accent.")]
        public AccentFillMode fillMode = AccentFillMode.Gap;

        [Header("V4 (MGP-COMP-ACCENT-1)")]
        [Tooltip("Length of a re-strike or gap hit, in beats. 0 (default) = " +
                 "sustain to the next hit (pre-V4). 0.5 = a half-beat stab " +
                 "(the favourite in the V4 listening test), 0.25 = a short " +
                 "stab.")]
        [Range(0f, 2f)]
        public float stabBeats = 0f;

        [Tooltip("Arpeggio / register figures: a hit on a strong accent plays " +
                 "the FULL chord instead of its single note or subset.")]
        public bool fullChordOnAccent = false;

        [Tooltip("Velocity added to those full-chord hits instead of Velocity " +
                 "Boost (a chord already sounds louder than one note). " +
                 "Default 0.")]
        [Range(0, 64)]
        public int fullChordBoost = 0;

        [Tooltip("A forced hit on the first accent of every drum fill " +
                 "(marks where the fill starts). Ignores the threshold, the " +
                 "bar budget and Fill Mode.")]
        public bool fillEntryHit = false;

        [Tooltip("A forced hit on the last accent of every drum fill (the " +
                 "band closes with the drummer). Ignores the threshold, the " +
                 "bar budget and Fill Mode.")]
        public bool fillCloseHit = false;

        [Tooltip("Drum lanes this track listens to. All (default) = every " +
                 "published accent (pre-V4). E.g. bass = Kick, chords = Snare " +
                 "+ Cymbals: they complement each other (V4 test, cases Q/S).")]
        public AccentLanes lanes = AccentLanes.All;

        [Tooltip("When another track that composed earlier already struck an " +
                 "accent with a NEW hit, skip it so the two don't double up " +
                 "(D10). Off = share accents on purpose (unison hits). Fill " +
                 "entry/close hits are always shared.")]
        public bool avoidClaimedAccents = true;

        public AccentFollowSettings Clone() => (AccentFollowSettings)MemberwiseClone();
    }
}
