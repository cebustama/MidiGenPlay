using System;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// CUARTAS-1: the quartal-voicing block of the Backing card. A card can sound
    /// in fourths always, never or in a share of the songs (seeded, no rng draw).
    /// chance = 0 (default) = byte-identical to the previous output.
    /// See <see cref="QuartalPlanner"/>.
    /// </summary>
    [Serializable]
    public class QuartalSettings
    {
        public enum Size { Seeded = 0, Three = 3, Four = 4, Five = 5 }
        public enum Slide { Off = 0, AlternateBars = 1, HalfBar = 2 }

        [Tooltip("CUARTAS-1. Share of the songs where this card stacks its chords in " +
                 "fourths instead of thirds (0 = never, 1 = always). The song seed " +
                 "decides, so a part keeps its voicing for the whole song.")]
        [Range(0f, 1f)] public float chance = 0f;

        [Tooltip("Notes per chord. Seeded = the song seed picks 3, 4 or 5. " +
                 "Five is the 'So What' chord.")]
        public Size size = Size.Seeded;

        [Tooltip("On minor sevenths of two bars or more, the stack moves one scale " +
                 "step up and comes back. AlternateBars = one bar home, one bar up. " +
                 "HalfBar = up on the first half of each bar (busier).")]
        public Slide slide = Slide.Off;

        [Tooltip("Share of the quartal songs that slide (0..1, seeded).")]
        [Range(0f, 1f)] public float slideChance = 1f;

        [Tooltip("Only minor chords in fourths; the others keep the usual voicing.")]
        public bool minorOnly = false;
    }
}
