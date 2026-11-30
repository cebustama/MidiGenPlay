using System;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// WH-1b (D3=A / D4=A): the harmonic-rhythm block of the Backing card.
    /// It decides WHEN each chord change sounds; the chord track publishes the
    /// resolved block in the part context (D1=B) and the bass follows it
    /// (BasslineCardConfigSO.followHarmonicRhythm). All knobs at their default
    /// = no plan = byte-identical to the previous output.
    /// See <see cref="HarmonicRhythmPlanner"/>.
    /// </summary>
    [Serializable]
    public class HarmonicRhythmSettings
    {
        public enum Anticipation { Off = 0, Eighth = 1, Sixteenth = 2, SwingEighth = 3 }
        /// <summary>WH-1d (D5): where the lead-in (bass dead note, ghost kick) sounds before a push.</summary>
        public enum Lead { Off = 0, OnBeat = 1, BeatBefore = 2, Sixteenth = 3 }
        public enum LeadEvery { EveryChange = 0, AlternateChanges = 1 }
        public enum Breath { Off = 0, Sixteenth = 1, Eighth = 2 }

        [Tooltip("WH-1b. Every chord change except the first of the render " +
                 "sounds early by this much, tied over the barline (the " +
                 "'push'). From the second pass on, the first chord is pushed " +
                 "too. Off (default) = the chords change on the beat. Eighth " +
                 "is the approved one; Sixteenth needs drums that push too " +
                 "(ear test S, WH-1d). SwingEighth (WH-1d) pushes by a third " +
                 "of a beat: the swung & for swing grooves.")]
        public Anticipation anticipation = Anticipation.Off;

        [Tooltip("WH-1b. Re-strike a sustained chord on the & of 3 (in other " +
                 "meters, the & of the next-to-last beat). Rhythmic figures " +
                 "(PerBeat, Offbeat, arpeggios) are left alone.")]
        public bool restrike = false;

        [Tooltip("WH-1b. Silence just before each change (a breath). Off " +
                 "(default), Sixteenth or Eighth. The previous chord always " +
                 "keeps at least an eighth.")]
        public Breath breath = Breath.Off;

        [Tooltip("WH-1b. Share of the changes that are pushed (0..1, 1 = all). " +
                 "Which ones is a hash of the seed, not a draw: same seed, " +
                 "same pushes.")]
        [Range(0f, 1f)]
        public float density = 1f;

        [Tooltip("WH-1d (D5). A soft lead-in before each push: a dead note " +
                 "on the bass and a ghost kick on drums that mark the plan. " +
                 "OnBeat = on the beat before the push (the 4), BeatBefore = " +
                 "one beat before the push (the & of 3; the clearest in the " +
                 "ear test), Sixteenth = a sixteenth before. Off (default) = " +
                 "none. Needs an anticipation.")]
        public Lead lead = Lead.Off;

        [Tooltip("WH-1d. Lead-in on every pushed change, or on every other " +
                 "one (it can feel overdone with sixteenth pushes).")]
        public LeadEvery leadEvery = LeadEvery.EveryChange;

        /// <summary>True when any knob changes the output.</summary>
        public bool IsActive =>
            anticipation != Anticipation.Off || restrike || breath != Breath.Off;

        public static double AnticipationBeats(Anticipation a) =>
            a == Anticipation.Eighth ? 0.5 : a == Anticipation.Sixteenth ? 0.25
          : a == Anticipation.SwingEighth ? 1.0 / 3.0 : 0.0;

        public static double BreathBeats(Breath b) =>
            b == Breath.Eighth ? 0.5 : b == Breath.Sixteenth ? 0.25 : 0.0;
    }
}
