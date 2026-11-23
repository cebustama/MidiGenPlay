using System;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-BASS-JAZZ-1: the jazz walking-bass block of a bassline card. Read by
    /// <see cref="JazzWalkPlanner"/>. <see cref="enabled"/> = false (default)
    /// leaves the Improvised Walk byte-identical. Append-only fields.
    /// </summary>
    [Serializable]
    public class JazzWalkSettings
    {
        /// <summary>J8: what the fill bar's last two beats do. Append-only.</summary>
        public enum TurnFill { Off = 0, Eighths = 1, Triplets = 2 }

        [Tooltip("Turn the jazz walk on. Off = the plain Improvised Walk.")]
        public bool enabled = false;

        [Tooltip("J3. Chance that a weak beat (2 or 4) takes a scale step instead of a chord tone.")]
        [Range(0f, 1f)] public float passingTones = 0.5f;

        [Tooltip("J4. Chance of a chromatic enclosure (above, then below the next root) on the last two hits.")]
        [Range(0f, 1f)] public float enclosures = 0.25f;

        [Tooltip("J4. Chance that the approach is the 5th of the next chord instead of a half or whole step.")]
        [Range(0f, 1f)] public float fifthApproach = 0.2f;

        [Tooltip("J5. Chance, per beat, of a ghosted triplet pickup before it (the swing rake).")]
        [Range(0f, 1f)] public float skips = 0.15f;

        [Tooltip("J6. Even, legato quarters with the lift on 2 and 4 (instead of the 1-and-3 curve).")]
        public bool jazzDynamics = true;

        [Tooltip("J7. Chance that a chord's line keeps one direction (climb or fall); the band edges turn it.")]
        [Range(0f, 1f)] public float contour = 0.6f;

        [Tooltip("J8. The fill bar: the last two beats run up to the next root in eighths or triplets.")]
        public TurnFill turnFill = TurnFill.Triplets;

        [Tooltip("J9. The first N bars of the part in two-feel (half notes). 0 = always four-feel.")]
        [Min(0)] public int twoFeelBars = 0;

        /// <summary>J10 (jazz-funk): where the rhythm comes from. Append-only.</summary>
        public enum RhythmSource { Grid = 0, Pocket = 1 }

        [Tooltip("J10. Grid = the arpeggio grid (Improvised Walk). Pocket = the card's pocket " +
                 "(SelfPocket: its 16th pattern; SlapPocket: the drummer's kick and snare): the jazz " +
                 "pitches ride the funk rhythm. Ghosts stay dead notes on the sounding pitch, pops " +
                 "are its octave. Two-feel, turn fill, skips and jazz dynamics do not apply there.")]
        public RhythmSource rhythmSource = RhythmSource.Grid;

        public JazzWalkSettings Clone() => (JazzWalkSettings)MemberwiseClone();
    }
}
