using System;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// WH-1d (D2 / D3 / D8): how a drum card marks the harmonic-rhythm plan the
    /// part's chord card publishes (HarmonicRhythmSettings). It only acts when
    /// a plan exists — no chord card has one by default — so the defaults are
    /// byte-identical. Approved by ear on 2026-11-28
    /// (Documentation~/research/2026-11-28-wh1d-pruebas/resultados-2026-11-28.md).
    /// See <see cref="DrumPushPlanner"/>.
    /// </summary>
    [Serializable]
    public class HarmonicRhythmMarkSettings
    {
        public enum Kick { Off = 0, Move = 1, Add = 2 }
        public enum Crash { Off = 0, EveryChange = 1, AlternateChanges = 2, PhraseStart = 3 }
        public enum HatOnOne { Keep = 0, Mute = 1 }

        [Tooltip("WH-1d. The kick on a pushed change. Add (default) = a kick on " +
                 "the push and the one on the beat stays; Move = the kick on " +
                 "the beat moves to the push (the 1 is left empty); Off = the " +
                 "kick does not mark it.")]
        public Kick kick = Kick.Add;

        [Tooltip("WH-1d. A crash on the push: every change, every other change, " +
                 "or only the first change of each phrase. Off (default) = " +
                 "level 1; a crash gives the drums more presence (level 2). A " +
                 "crash already on the beat (after a fill, or in the groove) " +
                 "always moves to the push.")]
        public Crash crash = Crash.Off;

        [Tooltip("WH-1d. Mute the hi-hat / ride on the beat after the push, so the " +
                 "push breathes.")]
        public HatOnOne hatOnOne = HatOnOne.Keep;

        [Tooltip("WH-1d. Snare in unison with the kick on the push (the short " +
                 "band 'hit').")]
        public bool snareUnison = false;

        [Tooltip("WH-1d. Open hi-hat one beat before the push, as a set-up (rock).")]
        public bool openHatPrep = false;

        [Tooltip("WH-1d. Snare set-up on the two eighths before the push (big " +
                 "band / swing).")]
        public bool setupSnare = false;

        [Tooltip("WH-1d (D5). A ghost kick on the plan's lead-in point, when the " +
                 "chord card sets one (HarmonicRhythmSettings.lead).")]
        public bool leadIn = true;

        /// <summary>True when the drums change anything given a plan.</summary>
        public bool Marks =>
            kick != Kick.Off || crash != Crash.Off || hatOnOne != HatOnOne.Keep ||
            snareUnison || openHatPrep || setupSnare || leadIn;
    }
}
