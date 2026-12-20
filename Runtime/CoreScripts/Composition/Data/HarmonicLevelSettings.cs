using System;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-HARM-LEVEL-1 (V3): the harmonic level of a part, set by the host per render
    /// (<c>SongConfig.PartConfig.HarmonicLevel</c>). Null or intensity 0 (default) =
    /// the progression as written, byte-identical to the previous output.
    /// See <see cref="ProgressionLevelArranger"/> and <see cref="ProgressionLevelApply"/>.
    /// </summary>
    [Serializable]
    public class HarmonicLevelSettings
    {
        [Tooltip("The workshop's intensity ladder. 0 = as written · 1 = colour only " +
                 "(sevenths) · 2 = level 2 (colour + one ornament per lap) · 3 = level 3 " +
                 "(ninths, ii–V, borrowed chords) · 4 = level 3 from the first lap · " +
                 "5 = up to three ornaments per lap · 6 = one in every slot that fits.")]
        [Range(0, ProgressionLevelArranger.MaxIntensity)] public int intensity = 0;

        [Tooltip("Off = the rules take their ornaments in a fixed order (the same " +
                 "arrangement every time). On = the seed shuffles the order and draws " +
                 "the ornaments by weight, so replaying the card varies the chords.")]
        public bool useSeed = false;
        public int seed = 0;

        [Tooltip("Laps of the progression already played before this render. A host " +
                 "that renders one loop at a time passes its loop index, so 'ornaments " +
                 "from lap 2' means the second loop of the song.")]
        [Min(0)] public int lapOffset = 0;

        [Tooltip("The last lap of this render may end with a turnaround back to the " +
                 "first chord. Turn off when the loop is not the last one.")]
        public bool turnaround = true;

        /// <summary>The knobs of levels 2 and 3. Null = the workshop's factory knobs.</summary>
        [NonSerialized] public HarmonicLevelProfileSO profile;

        public bool IsActive => intensity > 0;
    }
}
