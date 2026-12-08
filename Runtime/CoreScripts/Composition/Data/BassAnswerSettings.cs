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
        public enum AnswerOctave { Same = 0, Up = 1, SecondBarUp = 2 }
        /// <summary>MGP-BAND-CONNECTION-4 (R4-3). Plain = the echo of V7x: chord tones
        /// that follow the voice up and down, plain notes. CardStyle = the echo keeps
        /// the card's style: with a voice that barely changes note it draws the arch
        /// on the voice's rhythm, and a card whose phrase technique is Slap plays it
        /// in slap.</summary>
        public enum EchoStyle { Plain = 0, CardStyle = 1 }

        [Tooltip("On (default) = when the melody leaves turns (its card: Listen to the " +
                 "band > Turns with bass), the bass answers in bars 3–4 of each phrase. " +
                 "Off = the bass keeps playing its card there. Without a melody that " +
                 "leaves turns nothing changes (byte-identical).")]
        public AnswerMode mode = AnswerMode.On;

        [Tooltip("Arch = eighths root, 3rd, 5th, octave and back. Walk = quarters root, " +
                 "3rd, 5th and a half-step approach to the next root. Phrases = this " +
                 "card's Phrases mode (Music Lab's phrases, anchored on the drums, with " +
                 "the phrase style and technique below) inside the window. Echo = the " +
                 "rhythm the voice just sang in bars 1–2, on chord tones; the bass then " +
                 "composes after the voice.")]
        public BassAnswerPlanner.Phrase phrase = BassAnswerPlanner.Phrase.Arch;

        [Tooltip("Both Bars = the answer fills bars 3 and 4. First Bar = only bar 3; in " +
                 "bar 4 the bass goes back to its card.")]
        public AnswerLength length = AnswerLength.BothBars;

        [Tooltip("Same = the card's register. Up = the answer an octave above (folded " +
                 "under the instrument's ceiling). Second Bar Up = bar 3 low, bar 4 an " +
                 "octave above.")]
        public AnswerOctave octave = AnswerOctave.Same;

        [Tooltip("Inside a drum fill. Rest (default) = the answer goes silent: voice, " +
                 "bass and drums take turns. Pedal = it holds one fixed note, the root. " +
                 "Play = it keeps answering over the fill.")]
        public BassAnswerPlanner.FillMode fills = BassAnswerPlanner.FillMode.Rest;

        [Tooltip("Only for Echo. Plain (default) = chord tones that follow the voice, " +
                 "plain notes. Card Style = the echo keeps this card's style: when the " +
                 "voice barely changes note the bass draws its own arch on the voice's " +
                 "rhythm, and with Phrase Technique = Slap the echo is slapped. The " +
                 "connection level's echo is always Card Style.")]
        public EchoStyle echoStyle = EchoStyle.Plain;

        [Tooltip("Velocity of the answer's notes on the beat (the off-beat and passing " +
                 "notes are 16 lower). In Phrases and Echo, what exceeds 100 is added " +
                 "to each note.")]
        [Range(40, 127)]
        public int velocity = 120;

        public bool IsActive => mode == AnswerMode.On;

        /// <summary>The answer echoes the voice, so this bass composes AFTER the melody
        /// (SongOrchestrator PASS 1d) when a melody leaves turns.</summary>
        public bool EchoesVoice => IsActive && phrase == BassAnswerPlanner.Phrase.Echo;

        /// <summary>MGP-BAND-CONNECTION-1: the block that rules at this connection level.
        /// Conversation = On with the card's phrase (Echo becomes Arch); Echo = On with
        /// a WHOLE Echo (both bars, playing over the fill); any other level = this block
        /// (same object).</summary>
        public BassAnswerSettings At(BandConnection level)
        {
            // MGP-BAND-CONNECTION-2: a floor never lowers the card. An answer that is
            // already On stays as it is under AtLeastConversation (its Echo included).
            if (level == BandConnection.AtLeastConversation && IsActive) return this;
            bool echo = level == BandConnection.Echo || level == BandConnection.AtLeastEcho;
            if (!echo && level != BandConnection.Conversation && level != BandConnection.AtLeastConversation) return this;
            // a floor keeps a card that already echoes exactly as it is.
            if (level == BandConnection.AtLeastEcho && IsActive && phrase == BassAnswerPlanner.Phrase.Echo) return this;
            var c = (BassAnswerSettings)MemberwiseClone();
            c.mode = AnswerMode.On;
            // CONEXION-1 (gig, 2026-12-02): an echo cut by the fill does not read as an
            // echo. When the LEVEL asks for it, the echo is whole: both bars, over the fill.
            // Slice 4 (R4-3): and it keeps the card's style (escalera 6: a plain echo
            // over a slap card and a flat voice went down instead of up).
            if (echo) { c.fills = BassAnswerPlanner.FillMode.Play; c.length = AnswerLength.BothBars; c.echoStyle = EchoStyle.CardStyle; }
            c.phrase = echo ? BassAnswerPlanner.Phrase.Echo
                     : phrase == BassAnswerPlanner.Phrase.Echo ? BassAnswerPlanner.Phrase.Arch : phrase;
            return c;
        }

        /// <summary>The planner options for this block and the melody's turns.</summary>
        public BassAnswerPlanner.Options ToOptions(BassAnswerPlanner.Turns turns) => new BassAnswerPlanner.Options
        {
            phrase = phrase,
            phraseBars = turns.phraseBars,
            from = turns.from,
            bars = length == AnswerLength.FirstBar ? Math.Min(1, turns.bars) : turns.bars,
            octave = octave == AnswerOctave.Same ? 0 : 12,
            octaveFrom = octave == AnswerOctave.SecondBarUp ? 1 : 0,
            fill = fills,
            echoContour = echoStyle == EchoStyle.CardStyle
                ? BassAnswerPlanner.EchoContour.Auto : BassAnswerPlanner.EchoContour.Voice,
            vel = velocity,
            velOff = Math.Max(1, velocity - 16),
        };
    }
}
