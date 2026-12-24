using System;
using System.Collections.Generic;
using System.Linq;
using BNote = MidiGenPlay.Composition.BassAnswerPlanner.BNote;

namespace MidiGenPlay.Composition
{
    /// <summary>MGP-BASS-RULE-1: what this bass does when the part's melody sings by a rule.</summary>
    public enum BassRuleFollow
    {
        /// <summary>Nothing (default): byte-identical when the level asks for nothing either.</summary>
        Off = 0,
        /// <summary>The card's own bass, plus a burst in every breath of the voice.</summary>
        Answer = 1,
        /// <summary>The bass sings the voice's line one bar later instead of its own notes.</summary>
        Canon = 2,
    }

    /// <summary>MGP-BASS-RULE-1: in which breaths a connection level makes ANY bass answer.</summary>
    public enum BassRuleAnswer { None = 0, LastBreath = 1, EveryBreath = 2 }

    /// <summary>
    /// MGP-BASS-RULE-1 (CANON-1) — the bass follows the mathematical singing: in canon, or with a
    /// burst in its breaths; and the chords cover the floor a canon leaves empty. Pure, no rng.
    /// Ear page: Documentation~/research/2026-12-24-banda-regla-pruebas, cases C and F.
    /// </summary>
    public static class BassRulePlanner
    {
        private const double Eps = 1e-6;
        private const int Bpb = MelodyFigurePlanner.BeatsPerBar;
        /// <summary>The canon enters one bar after the voice.</summary>
        public const double CanonDelay = Bpb;
        /// <summary>The answer: six sixteenths, the breath of the voice exactly.</summary>
        public const int AnswerNotes = 6;
        private const double Slot = (Bpb - MelodyFigurePlanner.RuleStopBeats) / AnswerNotes;
        private const double Gap = 0.05, Shortest = 0.125;
        /// <summary>The chords' floor sits in the octave of a normal bass (G1 and up).</summary>
        public const int FloorMidi = 31;

        // ---- who follows (reads the cards only) ----

        /// <summary>The card's own choice. The card in the slot decides, not a variant of its palette:
        /// the chords, which compose first, have to know it.</summary>
        public static BassRuleFollow FollowOf(SongConfig.PartConfig.TrackConfig cfg) =>
            cfg != null && cfg.Role == TrackRole.Bassline && cfg.Parameters?.Style is BasslineCardConfigSO b
                ? b.followRule : BassRuleFollow.Off;

        /// <summary>The bars in whose breath this bass answers; empty = none. The card's Answer is every
        /// breath; a level only adds to a card that is Off; a canon already fills the breath.</summary>
        public static List<int> AnswerBars(BassRuleFollow card, IReadOnlyList<int> stopBars,
            BandConnection level, BandConnectionTable table = null)
        {
            var none = new List<int>();
            if (stopBars == null || stopBars.Count == 0 || card == BassRuleFollow.Canon) return none;
            var when = card == BassRuleFollow.Answer ? BassRuleAnswer.EveryBreath
                                                     : BandConnectionTable.BassRuleAnswerAt(level, table);
            if (when == BassRuleAnswer.EveryBreath) return stopBars.ToList();
            if (when == BassRuleAnswer.LastBreath) none.Add(stopBars[stopBars.Count - 1]);
            return none;
        }

        /// <summary>True when this bass reads the voice, so it composes after it (PASS 1d).</summary>
        public static bool Follows(SongConfig.PartConfig part, SongConfig.PartConfig.TrackConfig cfg)
        {
            if (part == null || cfg == null || cfg.Role != TrackRole.Bassline) return false;
            var card = FollowOf(cfg);
            if (card == BassRuleFollow.Off &&
                BandConnectionTable.BassRuleAnswerAt(part.Connection, part.ConnectionTable) == BassRuleAnswer.None) return false;
            return DrumRulePlanner.StopBarsOf(part) != null;
        }

        /// <summary>True when a bass of the part is in canon and asks the chords for the floor.</summary>
        public static bool ChordsCoverTheFloor(SongConfig.PartConfig part) =>
            part?.Tracks != null &&
            part.Tracks.Any(t => FollowOf(t) == BassRuleFollow.Canon &&
                                 ((BasslineCardConfigSO)t.Parameters.Style).canonChordsTakeFloor) &&
            DrumRulePlanner.StopBarsOf(part) != null;

        // ---- the notes ----

        /// <summary>The lowest note of that pitch class at or above the floor.</summary>
        public static int LowestAtOrAbove(int pc, int floor) => floor + (((pc - floor) % 12) + 12) % 12;

        /// <summary>
        /// The voice, one bar later, in the bass's register: the whole line moves by octaves (its
        /// contour never folds) to the lowest place above <paramref name="floor"/>, and one octave up
        /// with <paramref name="octaveUp"/> if it fits under <paramref name="ceiling"/>. The first bar,
        /// where nobody has sung yet, holds the root of the first chord.
        /// </summary>
        public static List<BNote> Canon(IReadOnlyList<BNote> sung, double len, int firstRootPc,
            int floor, int ceiling, bool octaveUp)
        {
            var notes = new List<BNote>();
            if (sung == null || sung.Count == 0) return notes;
            int low = sung.Min(n => n.m), high = sung.Max(n => n.m);
            int shift = LowestAtOrAbove(((low % 12) + 12) % 12, floor) - low;
            while (high + shift > ceiling && low + shift - 12 >= 0) shift -= 12;
            int up = octaveUp && high + shift + 12 <= ceiling ? 12 : 0;

            notes.Add(new BNote { s = 0, d = Math.Min(len, CanonDelay) - 0.2, m = LowestAtOrAbove(firstRootPc, floor) + up, v = 100 });
            if (notes[0].m > ceiling) notes[0].m -= 12;
            foreach (var n in sung.OrderBy(n => n.s))
            {
                double s = n.s + CanonDelay;
                if (s >= len - Shortest) continue;
                notes.Add(new BNote { s = s, d = Math.Min(n.d, len - s - Gap), m = n.m + shift + up, v = n.v });
            }
            return notes;
        }

        /// <summary>
        /// The card's notes with a burst in the breath of each of <paramref name="bars"/>: the rule's own
        /// jump, landing on the root of the chord that sounds there. What sounded inside the breath leaves;
        /// a note that comes in there early for the next bar (a push) waits for that bar.
        /// The input is not mutated; the burst's notes have <c>src = -1</c> and <c>ans</c>.
        /// </summary>
        public static List<BNote> Answer(IReadOnlyList<BNote> card, IReadOnlyList<int> bars, double len,
            int tonicPc, IReadOnlyList<int> scale, int step, Func<double, int> rootPcAt, int floor, int ceiling)
        {
            var notes = card.Select(n => n.Clone()).ToList();
            int L = scale.Count, tonic = LowestAtOrAbove(tonicPc, floor);
            foreach (int bar in bars)
            {
                double ws = bar * Bpb + MelodyFigurePlanner.RuleStopBeats, we = (bar + 1) * Bpb;
                if (we > len + Eps) continue;
                bool taken = notes.Any(n => n.s >= we - Eps && n.s < we + Shortest);
                var kept = new List<BNote>();
                foreach (var n in notes)
                {
                    double end = n.s + n.d;
                    if (n.s < ws - Eps)
                    {
                        if (end > ws - Gap + Eps) { n.d = ws - Gap - n.s; n.cut = true; }
                        if (n.d >= Shortest - Eps) kept.Add(n);
                    }
                    else if (n.s >= we - Eps) kept.Add(n);
                    else if (!taken && end >= we + Shortest && we < len - Eps) { n.s = we; n.d = end - we; n.cut = true; kept.Add(n); }
                }
                for (int i = 0; i < AnswerNotes; i++)
                {
                    double s = ws + i * Slot;
                    bool last = i == AnswerNotes - 1;
                    int g = ((((i - (AnswerNotes - 1)) * step) % L) + L) % L;
                    int m = last ? tonic + (((rootPcAt(s) - tonicPc) % 12) + 12) % 12 : tonic + scale[g];
                    while (m > ceiling && m - 12 >= 0) m -= 12;
                    kept.Add(new BNote { s = s, d = Slot * 0.9, m = m, v = last ? 112 : 92 + 3 * i, ans = true });
                }
                notes = kept;
            }
            return notes.OrderBy(n => n.s).ToList();
        }

        /// <summary>The floor under a canon: the root of each chord (start, end, root pitch class), struck
        /// again at every whole bar of a long one.</summary>
        public static List<BNote> Floor(IEnumerable<(double start, double end, int rootPc)> chords, int lowest)
        {
            var notes = new List<BNote>();
            int floor = Math.Max(FloorMidi, lowest);
            foreach (var (start, end, pc) in chords)
                for (double b = start; b < end - Shortest; b += Bpb)
                    notes.Add(new BNote { s = b, d = Math.Max(Shortest, Math.Min(Bpb, end - b) - 0.12), m = LowestAtOrAbove(pc, floor), v = b > start ? 84 : 96 });
            return notes;
        }
    }
}
