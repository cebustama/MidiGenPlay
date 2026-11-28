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
        public enum Anticipation { Off = 0, Eighth = 1, Sixteenth = 2 }
        public enum Breath { Off = 0, Sixteenth = 1, Eighth = 2 }

        [Tooltip("WH-1b. Every chord change except the first of the render " +
                 "sounds early by this much, tied over the barline (the " +
                 "'push'). From the second pass on, the first chord is pushed " +
                 "too. Off (default) = the chords change on the beat. Eighth " +
                 "is the approved one; Sixteenth needs drums that push too " +
                 "(ear test S, WH-1d).")]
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

        /// <summary>True when any knob changes the output.</summary>
        public bool IsActive =>
            anticipation != Anticipation.Off || restrike || breath != Breath.Off;

        public static double AnticipationBeats(Anticipation a) =>
            a == Anticipation.Eighth ? 0.5 : a == Anticipation.Sixteenth ? 0.25 : 0.0;

        public static double BreathBeats(Breath b) =>
            b == Breath.Eighth ? 0.5 : b == Breath.Sixteenth ? 0.25 : 0.0;
    }
}
