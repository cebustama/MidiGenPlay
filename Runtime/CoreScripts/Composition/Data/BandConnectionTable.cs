using System;
using UnityEngine;
using static MidiGenPlay.Composition.BasslineCardConfigSO;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-BAND-CONNECTION-3 (CONEXION-1, slice 3, R1 = B): what each connection step
    /// (0 independent, 1 listening, 2 conversation, 3 as one) means for the musicians
    /// that FOLLOW the band — the chords' and the bass's Accent Follow, whether the
    /// bass follows the chords' push, and how the drums mark the push. A plain
    /// serializable class with the ear-approved table as its default, so a future
    /// style can ship its own (the "style" axis); <c>PartConfig.ConnectionTable</c>
    /// null = <see cref="Default"/>.
    ///
    /// The voice and the bass's answer are NOT here: they keep their own resolvers
    /// (<see cref="MelodyCardConfigSO.ListenAt"/>, <see cref="BassAnswerSettings.At"/>).
    ///
    /// Resolution (Orchestration SSoT §5.7):
    /// <list type="bullet">
    /// <item>ByCards → the card's block, same object (byte-identical).</item>
    /// <item>A command (Independent … Echo) → the step's block, whole: the level
    /// overrides the card, also downwards. For benches and tests.</item>
    /// <item>A floor (AtLeast…) → only adds (R2): a card that does not strike by itself
    /// (Off / Reinforce) takes the step's block; one that strikes keeps its block and
    /// each field is raised to the step (mode and budget the higher, lanes the union,
    /// fill and full-chord hits the or); the other fields stay the card's.</item>
    /// <item>Style modes (Phrases, Random) are never touched (R6, D7).</item>
    /// </list>
    /// </summary>
    [Serializable]
    public class BandConnectionTable
    {
        [Serializable]
        public class Step
        {
            [Tooltip("The chords' Accent Follow at this step (Backing card block).")]
            public AccentFollowSettings chords = new AccentFollowSettings();
            [Tooltip("The bass's Accent Follow at this step (Bassline card block).")]
            public AccentFollowSettings bass = new AccentFollowSettings();
            [Tooltip("The bass follows the chords' harmonic-rhythm push at this step.")]
            public bool bassFollowsPush;
            [Tooltip("How the drums mark the push at this step.")]
            public HarmonicRhythmMarkSettings drums = new HarmonicRhythmMarkSettings();

            [Header("Slice 4 (MGP-BAND-CONNECTION-4)")]
            [Tooltip("The unison gesture: in which bars the bass strikes exactly where " +
                     "the chords strike, and whose hits they are. Off = none.")]
            public UnisonSettings unison = new UnisonSettings();
            [Tooltip("What the drums do with a fill that falls inside the bass's answer " +
                     "(the voice left a turn). Card = the fill as composed. Close With " +
                     "Answer = the fill plays the rhythm of the answer.")]
            public TurnFill turnFill = TurnFill.Card;
            [Tooltip("Below this tempo, an answer that the LEVEL turned on keeps playing " +
                     "under the drum fill instead of resting (a slow rest reads as a hole). " +
                     "0 = never.")]
            public int answerPlaysFillBelowBpm = 0;

            [Header("The voice's rule (MGP-BASS-RULE-1)")]
            [Tooltip("When the melody sings by a rule: in which of its breaths ANY bass answers " +
                     "with a burst, whatever its card says. None = only the cards that ask for it.")]
            public BassRuleAnswer bassRuleAnswer = BassRuleAnswer.None;
        }

        /// <summary>Where the unison gesture falls.</summary>
        public enum UnisonWhere { Off = 0, PhraseEnd = 1, EveryBar = 2 }

        /// <summary>Whose hits the unison plays. Chords = the bass copies the chords'
        /// hits. Bass = in the unison bars the chords strike on the bass's lanes and
        /// budget (the bass copies them back, so both coincide). Both = the chords
        /// strike on both lanes with both budgets.</summary>
        public enum UnisonLead { Chords = 0, Bass = 1, Both = 2 }

        /// <summary>What the drums do with a fill inside the bass's answer.</summary>
        public enum TurnFill { Card = 0, CloseWithAnswer = 1 }

        /// <summary>
        /// MGP-BAND-CONNECTION-4 (R4-1): the unison as a punctual gesture. In a unison
        /// bar the bass strikes exactly the chords' new hits (their claims) instead of
        /// its own. Style data, off in the default table (in the Card Bench it was not
        /// heard as a step). Heard so far: disco = PhraseEnd works either way; in funk,
        /// lead = Chords was preferred to lead = Bass (CONEXION-R4 3 and 4).
        /// </summary>
        [Serializable]
        public class UnisonSettings
        {
            public UnisonWhere where = UnisonWhere.Off;
            public UnisonLead lead = UnisonLead.Chords;
            [Tooltip("Length of the phrase in bars (PhraseEnd = its last bar).")]
            [Min(1)] public int phraseBars = 4;

            public bool IsUnisonBar(int bar)
            {
                if (where == UnisonWhere.EveryBar) return bar >= 0;
                if (where != UnisonWhere.PhraseEnd) return false;
                int n = Math.Max(1, phraseBars);
                return bar >= 0 && bar % n == n - 1;
            }

            public UnisonSettings Clone() => (UnisonSettings)MemberwiseClone();
        }

        [Tooltip("Steps 0..3. A missing step falls back to the default table's.")]
        public Step[] steps = new Step[0];

        /// <summary>The table the CONEXION-1 ear tests approved (2026-12-02,
        /// research/2026-12-02-conexion-pruebas, build_banda.py) with the two ear
        /// corrections: step 1 strikes NEW hits, few (R3 = A: one per bar), and step 3
        /// is left as heard (slice 4 completes it).</summary>
        public static BandConnectionTable Default => new BandConnectionTable { steps = DefaultSteps() };

        /// <summary>R4-4: the Balada (84 BPM) is slow, 100 is not (ear page U–Z).</summary>
        public const int SlowAnswerBpm = 90;

        private static Step[] DefaultSteps()
        {
            var nada = new HarmonicRhythmMarkSettings
            {
                kick = HarmonicRhythmMarkSettings.Kick.Off, crash = HarmonicRhythmMarkSettings.Crash.Off,
                leadIn = false,
            };
            return new[]
            {
                // 0 · independent: nobody follows; the drums do not mark the push.
                new Step
                {
                    chords = new AccentFollowSettings { mode = AccentFollowMode.Off, maxAttacksPerBar = 2 },
                    bass = new AccentFollowSettings { mode = AccentFollowMode.Off },
                    bassFollowsPush = false,
                    drums = nada,
                },
                // 1 · listening: a few new hits (one per bar each), the bass follows
                // the push, an added kick on it.
                new Step
                {
                    chords = Chords(lanes: AccentLanes.Snare, max: 1),
                    bass = Bass(AccentFollowMode.Attacks, AccentLanes.Kick, max: 1),
                    bassFollowsPush = true,
                    drums = new HarmonicRhythmMarkSettings
                    {
                        kick = HarmonicRhythmMarkSettings.Kick.Add, crash = HarmonicRhythmMarkSettings.Crash.Off,
                        leadIn = false,
                    },
                },
                // 2 · conversation: the hits are shared (bass with the kick, chords
                // with the snare, never on top of each other); crash on alternate
                // changes and the lead-in.
                new Step
                {
                    chords = Chords(lanes: AccentLanes.Snare, max: 2),
                    bass = Bass(AccentFollowMode.Attacks, AccentLanes.Kick, max: 4),
                    bassFollowsPush = true,
                    drums = new HarmonicRhythmMarkSettings
                    {
                        kick = HarmonicRhythmMarkSettings.Kick.Add,
                        crash = HarmonicRhythmMarkSettings.Crash.AlternateChanges, leadIn = true,
                    },
                    // slice 4 (R4-4): in a slow song the answer does not rest in the fill.
                    answerPlaysFillBelowBpm = SlowAnswerBpm,
                    bassRuleAnswer = BassRuleAnswer.EveryBreath,   // Claudio, 2026-12-26: "prefiero todas"
                },
                // 3 · as one: + cymbals / toms, fill entry and close together, the
                // whole chord on the accent; crash on every change, snare set-up and
                // open hi-hat (R4 = A: stays here until protagonism changes the music).
                new Step
                {
                    chords = With(Chords(lanes: AccentLanes.Snare | AccentLanes.Cymbals, max: 2),
                                  c => { c.fillEntryHit = true; c.fillCloseHit = true;
                                         c.fullChordOnAccent = true; c.fullChordBoost = 8; }),
                    bass = With(Bass(AccentFollowMode.Attacks, AccentLanes.Kick | AccentLanes.Toms, max: 4),
                                c => { c.fillEntryHit = true; c.fillCloseHit = true; }),
                    bassFollowsPush = true,
                    drums = new HarmonicRhythmMarkSettings
                    {
                        kick = HarmonicRhythmMarkSettings.Kick.Add,
                        crash = HarmonicRhythmMarkSettings.Crash.EveryChange,
                        openHatPrep = true, setupSnare = true, leadIn = true,
                    },
                    // slice 4: a fill inside the answer plays the answer's rhythm.
                    // The unison stays OFF in the default table: with the game's sounds
                    // it was not heard as a step (CONEXION-R4, 2026-12-08: funk "no noto
                    // la diferencia", rock "me gusta más A"). It is style data: a style's
                    // table turns it on (disco = PhraseEnd).
                    turnFill = TurnFill.CloseWithAnswer,
                    bassRuleAnswer = BassRuleAnswer.EveryBreath,
                },
            };
        }

        private static AccentFollowSettings Chords(AccentLanes lanes, int max) => new AccentFollowSettings
        {
            mode = AccentFollowMode.AttacksAndGaps, stabBeats = 0.5f, lanes = lanes,
            avoidClaimedAccents = true, maxAttacksPerBar = max,
        };

        private static AccentFollowSettings Bass(AccentFollowMode mode, AccentLanes lanes, int max) => new AccentFollowSettings
        {
            mode = mode, lanes = lanes, avoidClaimedAccents = true, maxAttacksPerBar = max,
        };

        private static AccentFollowSettings With(AccentFollowSettings s, Action<AccentFollowSettings> f) { f(s); return s; }

        // ── Level → step ──────────────────────────────────────────────────────────

        /// <summary>The step 0..3 a level asks for, and whether it is a floor.
        /// ByCards = -1 (the cards rule).</summary>
        public static int StepOf(BandConnection level, out bool floor)
        {
            floor = level.IsFloor();
            switch (level)
            {
                case BandConnection.Independent: return 0;
                case BandConnection.Listening: case BandConnection.AtLeastListening: return 1;
                case BandConnection.Conversation: case BandConnection.AtLeastConversation: return 2;
                case BandConnection.Echo: case BandConnection.AtLeastEcho: return 3;
                default: floor = false; return -1;
            }
        }

        /// <summary>The step's row: this table's when it has it, else the default's.</summary>
        public Step At(int step)
        {
            if (steps != null && step >= 0 && step < steps.Length && steps[step] != null) return steps[step];
            var d = DefaultSteps();
            return d[Mathf.Clamp(step, 0, d.Length - 1)];
        }

        private static Step Row(BandConnectionTable table, int step) => (table ?? Default).At(step);

        // ── Resolvers ─────────────────────────────────────────────────────────────

        /// <summary>The Accent Follow block that rules a Backing (<paramref name="isBass"/>
        /// false) or Bassline track at this level. Never writes the card.</summary>
        public static AccentFollowSettings AccentAt(AccentFollowSettings card, bool isBass,
            BandConnection level, BandConnectionTable table = null)
        {
            int step = StepOf(level, out bool floor);
            if (step < 0) return card;
            if (card != null && (card.mode == AccentFollowMode.Phrases || card.mode == AccentFollowMode.Random))
                return card;   // R6: style, not connection
            var row = Row(table, step);
            var lv = isBass ? row.bass : row.chords;
            if (lv == null) return card;
            if (!floor || card == null || !Strikes(card.mode))
                return LowerOrTake(card, lv, floor);
            return RaiseTo(card, lv);
        }

        // A command, a missing card, or a floor over a card that only reinforces (or is
        // Off): the step's block — unless, under a floor, the step asks for no more than
        // the card already does.
        private static AccentFollowSettings LowerOrTake(AccentFollowSettings card, AccentFollowSettings lv, bool floor) =>
            floor && card != null && Rank(lv.mode) <= Rank(card.mode) ? card : lv.Clone();

        /// <summary>R2: a striking card raised field by field to the step. Returns the
        /// card itself when nothing rises.</summary>
        public static AccentFollowSettings RaiseTo(AccentFollowSettings card, AccentFollowSettings lv)
        {
            var mode = Rank(lv.mode) > Rank(card.mode) ? lv.mode : card.mode;
            int max = Math.Max(card.maxAttacksPerBar, lv.maxAttacksPerBar);
            var lanes = card.lanes | lv.lanes;
            bool entry = card.fillEntryHit || lv.fillEntryHit;
            bool close = card.fillCloseHit || lv.fillCloseHit;
            bool full = card.fullChordOnAccent || lv.fullChordOnAccent;
            int fullBoost = Math.Max(card.fullChordBoost, lv.fullChordBoost);
            if (mode == card.mode && max == card.maxAttacksPerBar && lanes == card.lanes &&
                entry == card.fillEntryHit && close == card.fillCloseHit &&
                full == card.fullChordOnAccent && fullBoost == card.fullChordBoost)
                return card;
            var c = card.Clone();
            c.mode = mode; c.maxAttacksPerBar = max; c.lanes = lanes;
            c.fillEntryHit = entry; c.fillCloseHit = close;
            c.fullChordOnAccent = full; c.fullChordBoost = fullBoost;
            return c;
        }

        /// <summary>Whether the bass follows the chords' push at this level.</summary>
        public static bool BassFollowsPushAt(bool card, BandConnection level, BandConnectionTable table = null)
        {
            int step = StepOf(level, out bool floor);
            if (step < 0) return card;
            bool lv = Row(table, step).bassFollowsPush;
            return floor ? card || lv : lv;
        }

        /// <summary>How the drums mark the push at this level. Never writes the card.</summary>
        public static HarmonicRhythmMarkSettings DrumMarksAt(HarmonicRhythmMarkSettings card,
            BandConnection level, BandConnectionTable table = null)
        {
            int step = StepOf(level, out bool floor);
            if (step < 0) return card;
            var lv = Row(table, step).drums;
            if (lv == null) return card;
            if (!floor || card == null) return Copy(lv);
            // R2: Move is the card's style and stays; Off rises to the step's kick.
            var kick = card.kick == HarmonicRhythmMarkSettings.Kick.Off ? lv.kick : card.kick;
            var crash = CrashRank(lv.crash) > CrashRank(card.crash) ? lv.crash : card.crash;
            bool snare = card.snareUnison || lv.snareUnison;
            bool open = card.openHatPrep || lv.openHatPrep;
            bool setup = card.setupSnare || lv.setupSnare;
            bool lead = card.leadIn || lv.leadIn;
            if (kick == card.kick && crash == card.crash && snare == card.snareUnison &&
                open == card.openHatPrep && setup == card.setupSnare && lead == card.leadIn)
                return card;
            var c = Copy(card);
            c.kick = kick; c.crash = crash; c.snareUnison = snare;
            c.openHatPrep = open; c.setupSnare = setup; c.leadIn = lead;
            return c;
        }

        // ── Slice 4 ───────────────────────────────────────────────────────────────

        /// <summary>The unison that rules a follower at this level, or null (none).
        /// ByCards = null: cards have no unison, so they are byte-identical. A style
        /// card (Phrases / Random) is never touched (R6). A floor only adds: see
        /// <see cref="UnisonKeepsOwnHits"/>.</summary>
        public static UnisonSettings UnisonAt(AccentFollowSettings card, BandConnection level,
            BandConnectionTable table = null)
        {
            int step = StepOf(level, out _);
            if (step < 0) return null;
            if (card != null && (card.mode == AccentFollowMode.Phrases || card.mode == AccentFollowMode.Random))
                return null;
            var u = Row(table, step).unison;
            return u != null && u.where != UnisonWhere.Off ? u : null;
        }

        /// <summary>The step's bass row (for a unison led by the bass: the chords
        /// strike on its lanes and budget). Null at ByCards.</summary>
        public static AccentFollowSettings BassRowAt(BandConnection level, BandConnectionTable table = null)
        {
            int step = StepOf(level, out _);
            return step < 0 ? null : Row(table, step).bass;
        }

        /// <summary>In a unison bar the bass plays ONLY the chords' hits — unless the
        /// level is a floor and the card strikes by itself: then it keeps its own hits
        /// and adds the chords' (a floor never takes a hit away from the card).</summary>
        public static bool UnisonKeepsOwnHits(AccentFollowSettings card, BandConnection level) =>
            level.IsFloor() && card != null && Strikes(card.mode);

        /// <summary>What the drums do with a fill inside the answer at this level.
        /// ByCards = Card (no card says otherwise).</summary>
        public static TurnFill TurnFillAt(BandConnection level, BandConnectionTable table = null)
        {
            int step = StepOf(level, out _);
            return step < 0 ? TurnFill.Card : Row(table, step).turnFill;
        }

        /// <summary>MGP-BASS-RULE-1: in which breaths of a voice that sings by a rule this level
        /// makes any bass answer. ByCards = None. A level only adds to the card.</summary>
        public static BassRuleAnswer BassRuleAnswerAt(BandConnection level, BandConnectionTable table = null)
        {
            int step = StepOf(level, out _);
            return step < 0 ? BassRuleAnswer.None : Row(table, step).bassRuleAnswer;
        }

        /// <summary>The bass's answer block at this level and tempo:
        /// <see cref="BassAnswerSettings.At"/>, and when the LEVEL is what turned the
        /// answer on (a copy came back) and the song is slower than the step's
        /// threshold, a resting answer plays under the fill instead. A card that rules
        /// (ByCards, or a floor over a card that already answers) is returned as it is,
        /// same object.</summary>
        public static BassAnswerSettings AnswerAt(BassAnswerSettings card, BandConnection level, int bpm,
            BandConnectionTable table = null)
        {
            if (card == null) return null;
            var a = card.At(level);
            if (ReferenceEquals(a, card)) return a;
            int step = StepOf(level, out _);
            if (step < 0) return a;
            int below = Row(table, step).answerPlaysFillBelowBpm;
            if (below > 0 && bpm > 0 && bpm < below && a.fills == BassAnswerPlanner.FillMode.Rest)
                a.fills = BassAnswerPlanner.FillMode.Play;   // `a` is At()'s own copy
            return a;
        }

        // ── Orders ────────────────────────────────────────────────────────────────

        public static bool Strikes(AccentFollowMode m) =>
            m == AccentFollowMode.Attacks || m == AccentFollowMode.AttacksAndGaps;

        /// <summary>Off &lt; Reinforce &lt; Attacks &lt; Attacks + Gaps (Phrases / Random
        /// are style and never ranked against them).</summary>
        public static int Rank(AccentFollowMode m)
        {
            switch (m)
            {
                case AccentFollowMode.Reinforce: return 1;
                case AccentFollowMode.Attacks: return 2;
                case AccentFollowMode.AttacksAndGaps: return 3;
                default: return 0;
            }
        }

        /// <summary>Off &lt; first change of the phrase &lt; alternate changes &lt; every change.</summary>
        public static int CrashRank(HarmonicRhythmMarkSettings.Crash c)
        {
            switch (c)
            {
                case HarmonicRhythmMarkSettings.Crash.PhraseStart: return 1;
                case HarmonicRhythmMarkSettings.Crash.AlternateChanges: return 2;
                case HarmonicRhythmMarkSettings.Crash.EveryChange: return 3;
                default: return 0;
            }
        }

        private static HarmonicRhythmMarkSettings Copy(HarmonicRhythmMarkSettings s) => new HarmonicRhythmMarkSettings
        {
            kick = s.kick, crash = s.crash, hatOnOne = s.hatOnOne, snareUnison = s.snareUnison,
            openHatPrep = s.openHatPrep, setupSnare = s.setupSnare, leadIn = s.leadIn,
        };
    }
}
