using System;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// V7 (MGP-MEL-LISTEN-1, D4 = B): the melody's own "listen to the band" block
    /// on <see cref="MelodyCardConfigSO"/>. Figure mode only (D1 = C). Off (default)
    /// = byte-identical. The planner is <see cref="MelodyListenPlanner"/>; the
    /// behaviours are the ones that won the V7 ear page
    /// (research/2026-11-30-v7-pruebas/resultados-2026-11-30.md).
    /// Designed so a future coordination <c>level</c> (V8) can fill these knobs
    /// from a table; <c>level</c> itself is not in V7.
    /// </summary>
    /// <summary>
    /// MGP-BAND-CONNECTION-1: how much the voice and the bass interact in ONE part
    /// (<c>SongConfig.PartConfig.Connection</c>), set by the host per render. It is a
    /// command, not a ceiling: from Independent up it overrides what the melody card's
    /// listen block and the bass card's answer block say about mode, turns and echo;
    /// every other field of those blocks is kept. ByCards (default) = the cards rule,
    /// byte-identical. It does not touch what the bass and the chords hear of the drums.
    /// </summary>
    public enum BandConnection
    {
        /// <summary>The cards decide (default, byte-identical).</summary>
        ByCards = 0,
        /// <summary>The melody does not listen; nobody leaves turns.</summary>
        Independent = 1,
        /// <summary>The melody listens (its block's fields, mode forced On), no turns.</summary>
        Listening = 2,
        /// <summary>Turns: the bass answers with its card's phrase (Echo becomes Arch).</summary>
        Conversation = 3,
        /// <summary>Turns: the bass answers echoing the voice.</summary>
        Echo = 4,

        // MGP-BAND-CONNECTION-2 (CONEXION-1, D3 = floor). The same three steps as a FLOOR
        // instead of a command: the level only adds to what the cards already do. A card
        // that listens, leaves turns or echoes keeps doing it at a lower floor; a card
        // that does not is raised to the step. What a game should send (a card the player
        // earned never plays worse); the command levels above are for benches and tests.
        /// <summary>Floor: the melody listens (its card's turns are kept).</summary>
        AtLeastListening = 5,
        /// <summary>Floor: turns, and the bass answers (a card that echoes keeps its echo).</summary>
        AtLeastConversation = 6,
        /// <summary>Floor: turns, and the bass answers echoing the voice (same as Echo).</summary>
        AtLeastEcho = 7,
    }

    public static class BandConnectionLevels
    {
        /// <summary>True for the floor levels (AtLeast…): the cards are never lowered.</summary>
        public static bool IsFloor(this BandConnection level) => level >= BandConnection.AtLeastListening;

        /// <summary>The floor that matches a step 1..3 (Listening, Conversation, Echo);
        /// anything else = ByCards.</summary>
        public static BandConnection Floor(int step) =>
            step == 1 ? BandConnection.AtLeastListening :
            step == 2 ? BandConnection.AtLeastConversation :
            step >= 3 ? BandConnection.AtLeastEcho : BandConnection.ByCards;
    }

    [Serializable]
    public class MelodyListenSettings
    {
        public enum ListenMode { Off = 0, On = 1 }

        /// <summary>K/L/M/N of the ear page: 1 = push with the band, 2 = push and
        /// also go silent on the lead-in and breathe with the band.</summary>
        public enum PushLevel { Off = 0, Push = 1, PushLeadBreath = 2 }

        [Tooltip("Off (default) = byte-identical. On = the melody listens to the drums " +
                 "(accents, fills), the chords and bass (their claimed hits) and the " +
                 "harmonic-rhythm plan, and moves, cuts or holds its own notes. Figure " +
                 "mode only. With it on, the melody composes after the bass (pass 1c).")]
        public ListenMode mode = ListenMode.Off;

        [Tooltip("Accent weight (0..1) from which a drum accent counts as strong " +
                 "(same meaning as Accent Follow). Default 0.6.")]
        [Range(0.05f, 1f)]
        public float threshold = 0.6f;

        [Header("Drums")]
        [Tooltip("Breathe in the fill (d): no note starts inside a drum fill; the one " +
                 "that crosses it is cut at its start. The fill plays in the singer's breath.")]
        public bool breatheInFills = true;

        [Tooltip("Chance (0..1) of breathing in each fill. Seeded with the figure seed: " +
                 "the same song breathes in the same fills. 1 = every fill.")]
        [Range(0f, 1f)]
        public float breatheChance = 1f;

        [Tooltip("Land after the fill (e): the note on the crash that closes a fill is " +
                 "louder (+20) and held two beats. Needs more contrast to be heard (ear page C).")]
        public bool landAfterFill = false;

        [Tooltip("Magnet (b): an attack within a sixteenth of a strong accent jumps onto it.")]
        public bool magnet = false;

        [Tooltip("Hold on the crash (c): the note on a strong crash (on 1 or 3) is held " +
                 "to the next strong beat; the short notes in between go.")]
        public bool holdOnCrash = false;

        [Tooltip("Anticipate the kick (f): the note on beat 3 with a strong kick moves to " +
                 "the 'and' of 2. All = every bar; Half = odd bars only (bar 2, 4…).")]
        public MelodyListenPlanner.KickAnticipation anticipateKick = MelodyListenPlanner.KickAnticipation.Off;

        [Tooltip("Dodge the snare (f′): a long note that falls with a strong snare on 2 " +
                 "or 4 moves to the 'and'. Off by default (Music Lab advises against it).")]
        public bool dodgeSnare = false;

        [Header("Band (chords and bass)")]
        [Tooltip("Push with the band (needs a harmonic-rhythm plan on the Backing card). " +
                 "Push = the note on the 1 of a pushed change moves to where the chord " +
                 "sounds. Push Lead Breath = also silent on the lead-in beat and in the " +
                 "band's breath. With any level, a note inside a push fits the chord " +
                 "that already sounds.")]
        public PushLevel pushWithBand = PushLevel.Push;

        [Tooltip("V7x: velocity added to the note that pushes, so the push is heard with " +
                 "the singer (louder and tenser). 0 = none.")]
        [Range(0, 40)]
        public int pushAttack = 12;

        [Tooltip("V7x: a sixteenth of silence right before the pushed note (the previous " +
                 "note is cut), so its attack comes in clean.")]
        public bool pushBreath = false;

        [Tooltip("Where the chords and bass add their own hits (their Accent Follow " +
                 "claims; off-the-1 only). Avoid = leave a hole (the note moves an " +
                 "eighth later or goes). Double = hit with them in unison. Double Turn = " +
                 "unison only in the turn bar (bar 4 of each phrase). Ignore = no change.")]
        public MelodyListenPlanner.BandHits bandHits = MelodyListenPlanner.BandHits.Avoid;

        [Tooltip("Double / Double Turn: the unison note lasts an eighth, like the chords' stab.")]
        public bool shortUnison = true;

        [Header("Turns (call and response with the bass)")]
        [Tooltip("Voice–bass turns: the voice sings bars 1–2 of every 4-bar phrase and " +
                 "is silent in bars 3–4. A bass card whose 'Answer the voice' block is " +
                 "on (the default) answers there with a phrase of its own (V7x).")]
        public bool turnsWithBass = false;

        public bool IsActive => mode == ListenMode.On;

        /// <summary>MGP-BAND-CONNECTION-1: a copy of this block with the mode On and the
        /// turns as given; every other field as the card has it.</summary>
        public MelodyListenSettings Forced(bool turns)
        {
            var c = (MelodyListenSettings)MemberwiseClone();
            c.mode = ListenMode.On;
            c.turnsWithBass = turns;
            return c;
        }

        /// <summary>The planner options for this block (seed = the figure seed).</summary>
        public MelodyListenPlanner.Options ToOptions(int seed) => new MelodyListenPlanner.Options
        {
            thr = threshold,
            breatheFill = breatheInFills,
            breatheChance = breatheChance,
            seed = seed,
            land = landAfterFill,
            magnet = magnet,
            hold = holdOnCrash,
            antKick = anticipateKick,
            dodgeSnare = dodgeSnare,
            push = pushWithBand >= PushLevel.Push,
            pushAttack = pushAttack,
            pushGap = pushBreath ? 0.25 : 0,
            lead = pushWithBand >= PushLevel.PushLeadBreath,
            breath = pushWithBand >= PushLevel.PushLeadBreath,
            fit = true,
            band = bandHits,
            stab = shortUnison,
            turns = turnsWithBass,
        };
    }
}
