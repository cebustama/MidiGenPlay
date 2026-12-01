using System;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// V7x (MGP-BASS-ANSWER-1): the bass card's "answer the voice" block. It only
    /// acts when a melody of the part leaves turns
    /// (<see cref="MelodyListenSettings.turnsWithBass"/>): the bass then answers in
    /// the bars where the voice is silent. No melody with turns = byte-identical,
    /// whatever this block says. The planner is <see cref="BassAnswerPlanner"/>.
    /// </summary>
    [Serializable]
    public class BassAnswerSettings
    {
        public enum AnswerMode { Off = 0, On = 1 }
        public enum AnswerLength { BothBars = 0, FirstBar = 1 }

        [Tooltip("On (default) = when the melody leaves turns (its card: Listen to the " +
                 "band > Turns with bass), the bass answers in bars 3–4 of each phrase. " +
                 "Off = the bass keeps playing its card there. Without a melody that " +
                 "leaves turns nothing changes (byte-identical).")]
        public AnswerMode mode = AnswerMode.On;

        [Tooltip("Arch = eighths root, 3rd, 5th, octave and back. Walk = quarters root, " +
                 "3rd, 5th and a half-step approach to the next root. Phrases = this " +
                 "card's Phrases mode (Music Lab's phrases, anchored on the drums, with " +
                 "the phrase style below) inside the window.")]
        public BassAnswerPlanner.Phrase phrase = BassAnswerPlanner.Phrase.Arch;

        [Tooltip("Both Bars = the answer fills bars 3 and 4. First Bar = only bar 3; in " +
                 "bar 4 the bass goes back to its card.")]
        public AnswerLength length = AnswerLength.BothBars;

        [Tooltip("The answer plays an octave above the card's register (folded under " +
                 "the instrument's ceiling).")]
        public bool octaveUp = false;

        [Tooltip("The answer goes silent inside a drum fill: voice, bass and drums take turns.")]
        public bool yieldToFills = false;

        [Tooltip("Velocity of the answer's notes on the beat (the off-beat and passing " +
                 "notes are 16 lower).")]
        [Range(40, 127)]
        public int velocity = 100;

        public bool IsActive => mode == AnswerMode.On;

        /// <summary>The planner options for this block and the melody's turns.</summary>
        public BassAnswerPlanner.Options ToOptions(BassAnswerPlanner.Turns turns) => new BassAnswerPlanner.Options
        {
            phrase = phrase,
            phraseBars = turns.phraseBars,
            from = turns.from,
            bars = length == AnswerLength.FirstBar ? Math.Min(1, turns.bars) : turns.bars,
            octave = octaveUp ? 12 : 0,
            yieldFill = yieldToFills,
            vel = velocity,
            velOff = Math.Max(1, velocity - 16),
        };
    }
}
