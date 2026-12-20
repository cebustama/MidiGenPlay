using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-HARM-LEVEL-1 (V3): the knobs of harmonic levels 2 and 3 as an asset — what a
    /// level may do (budget, colour, turnaround, passing chords, borrowed chords). A new
    /// asset holds the workshop's factory knobs (golden v4). One per style profile; the
    /// host picks it through <see cref="HarmonicLevelSettings.profile"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "MidiGenPlay/Harmonic Level Profile")]
    public class HarmonicLevelProfileSO : ScriptableObject
    {
        public ProgressionLevelArranger.Knobs level2 = ProgressionLevelArranger.Level2();
        public ProgressionLevelArranger.Knobs level3 = ProgressionLevelArranger.Level3();
    }
}
