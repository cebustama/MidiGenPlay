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

    /// <summary>MGP-BASS-RULE-2: how far apart the entries of the canon are.</summary>
    public enum RuleEntry { OneBar = 0, HalfBar = 1 }

    /// <summary>MGP-BASS-RULE-2: the chords' right hand plays the voice upside down, from here on.</summary>
    public enum RuleMirror
    {
        /// <summary>No mirror (default): byte-identical.</summary>
        Off = 0,
        WholePart = 1,
        SecondBar = 2,
        SecondHalf = 3,
    }

    /// <summary>
    /// MGP-BASS-RULE-1 (CANON-1) — the bass follows the mathematical singing: in canon, or with a
    /// burst in its breaths; and the chords cover the floor a canon leaves empty. Pure, no rng.
    /// Ear page: Documentation~/research/2026-12-24-banda-regla-pruebas, cases C and F.
    /// </summary>
    public static class BassRulePlanner
    {
        private const double Eps = 1e-6;
        private const int Bpb = MelodyFigurePlanner.BeatsPerBar;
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

        // ---- the entries (MGP-BASS-RULE-2; ear page research/2026-12-26-banda-regla-3-pruebas) ----

        public static double BeatsOf(RuleEntry entry) => entry == RuleEntry.HalfBar ? Bpb / 2.0 : Bpb;

        /// <summary>The card of the second voice when it sings in canon with the rule; null = nobody does.</summary>
        public static HarmonyCardConfigSO SecondVoiceOf(SongConfig.PartConfig part) =>
            part?.Tracks == null || DrumRulePlanner.StopBarsOf(part) == null ? null
                : part.Tracks.Where(t => t != null && t.Role == TrackRole.Harmony)
                      .Select(t => t.Parameters?.Style as HarmonyCardConfigSO)
                      .FirstOrDefault(h => h != null && h.ruleCanon);

        /// <summary>Beats between the voice and the bass in canon. After a second voice in canon the bass is the
        /// third entry, at the same distance again. In a part too short for that, it comes in sooner.</summary>
        public static double BassDelay(SongConfig.PartConfig part, BasslineCardConfigSO card)
        {
            var second = SecondVoiceOf(part);
            double delay = second != null ? 2 * BeatsOf(second.ruleEntry) : BeatsOf(card != null ? card.canonEntry : RuleEntry.OneBar);
            double len = Math.Max(1, part?.Measures ?? 1) * (double)Bpb;
            while (delay * 2 > len + Eps && delay > Bpb / 2.0) delay /= 2;
            return delay;
        }

        /// <summary>The voice's own line, <paramref name="delay"/> beats later, whole octaves away if the
        /// instrument does not reach. What does not fit in the part leaves.</summary>
        public static List<BNote> SecondVoice(IReadOnlyList<BNote> sung, double len, double delay, int lowest, int highest)
        {
            var notes = new List<BNote>();
            if (sung == null || sung.Count == 0) return notes;
            int shift = ShiftInto(sung.Min(n => n.m), sung.Max(n => n.m), lowest, highest);
            foreach (var n in sung.OrderBy(n => n.s))
                if (n.s + delay < len - Shortest)
                    notes.Add(new BNote { s = n.s + delay, d = Math.Min(n.d, len - n.s - delay - Gap), m = n.m + shift, v = n.v });
            return notes;
        }

        /// <summary>Whole octaves that bring a line into a range; when it is wider than the range, the top wins.</summary>
        private static int ShiftInto(int low, int high, int lowest, int highest)
        {
            int shift = 0;
            while (low + shift < lowest && high + shift + 12 <= highest) shift += 12;
            while (high + shift > highest && low + shift - 12 >= 0) shift -= 12;
            return shift;
        }

        // ---- the mirror (MGP-BASS-RULE-2) ----

        /// <summary>The beat where the mirror comes in; negative = there is none.</summary>
        public static double MirrorFrom(RuleMirror mirror, int bars) =>
            mirror == RuleMirror.Off ? -1 : mirror == RuleMirror.SecondBar ? Bpb
                : mirror == RuleMirror.SecondHalf ? Math.Max(1, bars) / 2 * Bpb : 0;

        /// <summary>
        /// The voice upside down inside the scale, with its rhythm: home becomes the 5th above, and the line
        /// lands on both sides of the octave (degree g → octave + 5th − g), so it sits above the voice.
        /// Notes that start before <paramref name="from"/> wait.
        /// </summary>
        public static List<BNote> Mirror(IReadOnlyList<BNote> sung, double from, int tonicPc,
            IReadOnlyList<int> scale, int lowest, int highest)
        {
            var notes = new List<BNote>();
            if (sung == null || sung.Count == 0 || scale == null || scale.Count == 0 || from < 0) return notes;
            int L = scale.Count, low = sung.Min(n => n.m);
            int tonic = low - (((low - tonicPc) % 12) + 12) % 12;      // the home at or under the lowest note sung
            int fifth = Enumerable.Range(0, L).Where(i => scale[i] == 7).DefaultIfEmpty(Math.Min(4, L - 1)).First();

            int Degree(int midi)   // the nearest degree: a rule sings none outside the scale
            {
                int oct = (midi - tonic) / 12, rest = (midi - tonic) % 12, best = 0;
                for (int i = 1; i < L; i++) if (Math.Abs(scale[i] - rest) < Math.Abs(scale[best] - rest)) best = i;
                return oct * L + best;
            }
            foreach (var n in sung.OrderBy(n => n.s))
                if (n.s >= from - Eps)
                    notes.Add(new BNote { s = n.s, d = n.d, m = MelodyFigurePlanner.DegreeToMidi(scale, tonic, L + fifth - Degree(n.m)), v = 78 });
            if (notes.Count == 0) return notes;
            int shift = ShiftInto(notes.Min(n => n.m), notes.Max(n => n.m), lowest, highest);
            foreach (var n in notes) n.m += shift;
            return notes;
        }

        // ---- the notes ----

        /// <summary>MGP-BASS-RULE-2: a chord as the bass hears it.</summary>
        public readonly struct Harmony
        {
            public readonly int RootPc;
            /// <summary>The pitch classes of the chord, the root among them.</summary>
            public readonly IReadOnlyList<int> Pcs;
            public Harmony(int rootPc, IReadOnlyList<int> pcs) { RootPc = rootPc; Pcs = pcs; }

            /// <summary>A step or a seventh from the root, and not a note of the chord.</summary>
            public bool Clashes(int midi)
            {
                int pc = ((midi % 12) + 12) % 12, i = (((pc - RootPc) % 12) + 12) % 12;
                return (i == 1 || i == 2 || i == 10 || i == 11) && !Pcs.Contains(pc);
            }
        }

        /// <summary>The nearest note of the chord to one that clashes with its root (the lower one first).</summary>
        private static int Settle(int midi, Harmony chord, int floor, int ceiling)
        {
            if (!chord.Clashes(midi)) return midi;
            for (int k = 1; k <= 6; k++)
                foreach (int m in new[] { midi - k, midi + k })
                    if (m >= floor && m <= ceiling && chord.Pcs.Contains(((m % 12) + 12) % 12)) return m;
            return midi;
        }

        /// <summary>The lowest note of that pitch class at or above the floor.</summary>
        public static int LowestAtOrAbove(int pc, int floor) => floor + (((pc - floor) % 12) + 12) % 12;

        /// <summary>
        /// The voice, <paramref name="delay"/> beats later, in the bass's register: the whole line moves by octaves (its
        /// contour never folds) to the lowest place above <paramref name="floor"/>, and one octave up
        /// with <paramref name="octaveUp"/> if it fits under <paramref name="ceiling"/>. Until it comes in,
        /// the bass holds the root of each bar. With <paramref name="avoidClashes"/>, a note a step or a
        /// seventh from the root of the chord that sounds takes the nearest chord tone, and one that the next
        /// chord would turn into a clash ends there (<paramref name="changes"/>: the beats where a chord comes in).
        /// </summary>
        public static List<BNote> Canon(IReadOnlyList<BNote> sung, double len, double delay, Func<double, Harmony> chordAt,
            int floor, int ceiling, bool octaveUp, bool avoidClashes = false, IReadOnlyList<double> changes = null)
        {
            var notes = new List<BNote>();
            if (sung == null || sung.Count == 0) return notes;
            int low = sung.Min(n => n.m), high = sung.Max(n => n.m);
            int shift = LowestAtOrAbove(((low % 12) + 12) % 12, floor) - low;
            while (high + shift > ceiling && low + shift - 12 >= 0) shift -= 12;
            int up = octaveUp && high + shift + 12 <= ceiling ? 12 : 0;

            double wait = Math.Min(len, delay);
            for (double b = 0; b < wait - Eps; b += Bpb)
            {
                int m = LowestAtOrAbove(chordAt(b).RootPc, floor) + up;
                notes.Add(new BNote { s = b, d = Math.Min(Bpb, wait - b) - 0.2, m = m > ceiling ? m - 12 : m, v = 100 });
            }
            foreach (var n in sung.OrderBy(n => n.s))
            {
                double s = n.s + delay;
                if (s >= len - Shortest) continue;
                double d = Math.Min(n.d, len - s - Gap);
                int m = n.m + shift + up;
                if (avoidClashes)
                {
                    m = Settle(m, chordAt(s), floor, ceiling);
                    if (changes != null)
                        foreach (double c in changes)
                            if (c > s + Shortest + Gap && c < s + d - Eps && chordAt(c).Clashes(m)) { d = c - s - Gap; break; }
                }
                notes.Add(new BNote { s = s, d = d, m = m, v = n.v });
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
