using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-STEP-PATTERN-1: one authored step template of a backing card
    /// (<c>BackingCardConfigSO.stepPatterns</c>), consumed only when the card's
    /// expression is <see cref="ChordExpressionType.StepPattern"/>.
    ///
    /// The template is TEXT, one character per sixteenth-note step:
    /// <c>X</c> accent, <c>x</c> normal, <c>g</c> ghost (muted: short and
    /// soft, same chord notes — D3), <c>.</c> rest. Spaces, tabs, line breaks
    /// and <c>|</c> are ignored, so it can be written in beat groups:
    /// <c>"X g x g  x g X g  g x g X  g x x g"</c>.
    ///
    /// JAZZ-ESTILOS-1: <c>-</c> ties (the previous hit keeps sounding through
    /// this step), and the prefix <c>3:</c> writes the template in eighth-note
    /// triplets (3 steps per quarter, 12 per 4/4 bar), the grid of jazz swing:
    /// <c>"3: X-- ..x -.. ... | ..x -.. X-- ..."</c> is a two-bar Charleston.
    ///
    /// A class (not a struct) so the field initializers below are what a new
    /// inspector element starts from.
    /// </summary>
    [Serializable]
    public class ChordStepPatternEntry
    {
        [Tooltip("One character per sixteenth note: X accent, x normal, g ghost " +
                 "(muted), . rest. Spaces and | are ignored. 16 steps = one 4/4 " +
                 "bar; 32 = two bars; 20 = one 5/4 bar; 12 = one 3/4 or 6/8 bar. " +
                 "- ties the previous hit. Start with 3: to write in eighth " +
                 "triplets (jazz swing): 12 steps = one 4/4 bar.")]
        public string steps = "";

        [Tooltip("Relative weight when the card lists several templates (one is " +
                 "drawn per render). <= 0 excludes the entry.")]
        public float weight = 1f;

        [Tooltip("Sixteenth-note swing, in percent of the eighth: 50 = straight " +
                 "(default), 66 = triplet. Delays the 2nd and 4th sixteenth of " +
                 "each beat. Values below 50 read as 50; above 75, as 75.")]
        [Range(50, 75)]
        public int swingPercent = 50;

        [Tooltip("Strike the template on the power-chord reduction (root + fifth " +
                 "+ octave, the PowerChord reshape) instead of the full voicing. " +
                 "For rock gallops on distorted guitar.")]
        public bool powerChord = false;
    }

    /// <summary>MGP-STEP-PATTERN-1 (D2): the four step kinds.</summary>
    public enum ChordStepKind : byte
    {
        Rest = 0,
        Ghost = 1,
        Normal = 2,
        Accent = 3,
        /// <summary>JAZZ-ESTILOS-1: the previous hit keeps sounding.</summary>
        Tie = 4,
    }

    /// <summary>
    /// MGP-STEP-PATTERN-1: a parsed template resolved against the Part meter —
    /// the immutable value <see cref="ChordArticulator.PlanHits"/> reads. Pure
    /// data: no RNG, no Unity object, no state.
    ///
    /// <b>Step = one real sixteenth note</b>, whatever the meter:
    /// <see cref="StepsPerBeat"/> is 4 when the beat is a quarter and 2 when it
    /// is an eighth (6/8 = 12 steps per bar).
    ///
    /// <b>Bar anchoring.</b> The template is read as a sequence of AUTHORED
    /// bars of <see cref="AuthoredBarSteps"/> steps:
    /// the Part's bar length when the template is a whole number of Part bars
    /// (exact fit); else 16 (a 4/4 template) when its length is a multiple of
    /// 16; else the whole template is one bar. Part bar <c>b</c> plays authored
    /// bar <c>b mod bars</c>; inside the bar, step <c>j</c> reads authored step
    /// <c>j mod AuthoredBarSteps</c>. So a bar shorter than the authored one
    /// TRUNCATES it (3/4 plays the first 12 steps of a 16-step template) and a
    /// longer one WRAPS to the authored bar's step 0 (5/4 plays 16 + the first
    /// 4). Nothing is ever stretched.
    /// </summary>
    public sealed class StepPatternPlan
    {
        /// <summary>Hard cap on template length (8 bars of 4/4).</summary>
        public const int MaxSteps = 128;

        // Template-supplied tiers (Bossa precedent, D-FEEL-ACCENT): factors over
        // the event's base velocity. At base 100 they give 115 / 85 / 42, the
        // values heard and approved in the WebAudio prototype
        // (Music Lab/Análisis/prototipos/funk16.html).
        public const double AccentFactor = 1.15;
        public const double NormalFactor = 0.85;
        public const double GhostFactor = 0.42;

        // Hit length as a share of the step's own slot (prototype: X 90 %,
        // x 55 %, g about 30 ms = 20 % of a step at 100 BPM).
        public const double AccentLength = 0.90;
        public const double NormalLength = 0.55;
        public const double GhostLength = 0.20;

        public const double SwingStraight = 0.50;
        public const double SwingMax = 0.75;

        /// <summary>JAZZ-ESTILOS-1: prefix of a template written in eighth triplets.</summary>
        public const string TripletPrefix = "3:";

        private readonly ChordStepKind[] _steps;

        /// <summary>Canonical text (no spaces), for logs and readback.</summary>
        public string Text { get; }
        public int Length => _steps.Length;
        public int StepsPerBeat { get; }
        public int StepsPerBar { get; }
        public int AuthoredBarSteps { get; }
        public int AuthoredBars { get; }
        /// <summary>0.50 (straight) .. 0.75: where the off sixteenth sits
        /// inside its eighth.</summary>
        public double Swing { get; }
        public bool PowerChord { get; }
        /// <summary>JAZZ-ESTILOS-1: one step = one eighth triplet; <see cref="Swing"/>
        /// does not apply (the grid already swings).</summary>
        public bool Triplet { get; }
        /// <summary>True when the template is a whole number of Part bars.</summary>
        public bool ExactFit { get; }

        private StepPatternPlan(ChordStepKind[] steps, string text, int stepsPerBeat,
                                int beatsPerBar, double swing, bool powerChord, bool triplet)
        {
            _steps = steps;
            Text = text;
            StepsPerBeat = Math.Max(1, stepsPerBeat);
            StepsPerBar = Math.Max(1, beatsPerBar) * StepsPerBeat;
            ExactFit = steps.Length % StepsPerBar == 0;
            Triplet = triplet;
            int fourFour = triplet ? 12 : 16;
            AuthoredBarSteps = ExactFit ? StepsPerBar
                             : steps.Length % fourFour == 0 ? fourFour
                             : steps.Length;
            AuthoredBars = steps.Length / AuthoredBarSteps;
            Swing = Math.Min(SwingMax, Math.Max(SwingStraight, swing));
            PowerChord = powerChord;
        }

        /// <summary>Step kind sounding at Part bar <paramref name="bar"/>,
        /// step <paramref name="stepInBar"/> (see the class remarks).</summary>
        public ChordStepKind KindAt(long bar, int stepInBar)
        {
            int authoredBar = (int)(((bar % AuthoredBars) + AuthoredBars) % AuthoredBars);
            return _steps[authoredBar * AuthoredBarSteps + (stepInBar % AuthoredBarSteps)];
        }

        /// <summary>Sixteenth steps per beat for a beat unit (4 = quarter, 8 =
        /// eighth...). Never below 1.</summary>
        public static int StepsPerBeatFor(int beatUnit)
            => beatUnit > 0 ? Math.Max(1, 16 / beatUnit) : 4;

        /// <summary>JAZZ-ESTILOS-1: triplet steps per beat. 3 on a quarter; when the
        /// beat is an eighth (6/8), the eighths already go in threes: 1 each.</summary>
        public static int TripletStepsPerBeatFor(int beatUnit) => beatUnit >= 8 ? 1 : 3;

        /// <summary>True, with the prefix removed, for a template written in triplets.</summary>
        public static bool StripTripletPrefix(ref string text)
        {
            string t = text?.TrimStart();
            if (t == null || !t.StartsWith(TripletPrefix, StringComparison.Ordinal)) return false;
            text = t.Substring(TripletPrefix.Length);
            return true;
        }

        /// <summary>
        /// Parser. Whitespace and <c>|</c> are ignored. Returns false with a
        /// reason when the text cannot drive a render (empty, unknown
        /// characters, too long, or no sounding step — a template of rests
        /// would silence the bar). <paramref name="warning"/> is also set, with
        /// a true return, for a template that is valid but probably a typo
        /// (length not a whole number of beats).
        /// </summary>
        public static bool TryParse(string text, out ChordStepKind[] steps, out string warning)
        {
            steps = null;
            warning = null;
            bool triplet = StripTripletPrefix(ref text);
            if (string.IsNullOrWhiteSpace(text))
            {
                warning = "the template is empty";
                return false;
            }

            var list = new List<ChordStepKind>(text.Length);
            StringBuilder bad = null;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsWhiteSpace(c) || c == '|') continue;
                switch (c)
                {
                    case 'X': list.Add(ChordStepKind.Accent); break;
                    case 'x': list.Add(ChordStepKind.Normal); break;
                    case 'g': list.Add(ChordStepKind.Ghost); break;
                    case '.': list.Add(ChordStepKind.Rest); break;
                    case '-': list.Add(ChordStepKind.Tie); break;
                    default:
                        if (bad == null) bad = new StringBuilder();
                        else bad.Append(", ");
                        bad.Append('\'').Append(c).Append("' at character ").Append(i + 1);
                        break;
                }
            }

            if (bad != null)
            {
                warning = $"unknown character(s): {bad} (allowed: X x g . - and spaces)";
                return false;
            }
            if (list.Count > MaxSteps)
            {
                warning = $"{list.Count} steps is over the limit of {MaxSteps}";
                return false;
            }
            bool sounds = false;
            for (int i = 0; i < list.Count; i++)
                if (list[i] != ChordStepKind.Rest && list[i] != ChordStepKind.Tie) { sounds = true; break; }
            if (!sounds)
            {
                warning = "the template has no sounding step (only rests or ties)";
                return false;
            }

            int perQuarter = triplet ? 3 : 4;
            if (list.Count % perQuarter != 0)
                warning = $"{list.Count} steps is not a whole number of beats " +
                          $"({perQuarter} steps per quarter); it is used as written";
            steps = list.ToArray();
            return true;
        }

        /// <summary>Builds the plan of one entry for a meter, or null (with a
        /// reason) when the text is invalid.</summary>
        public static StepPatternPlan FromEntry(ChordStepPatternEntry entry, int beatsPerBar,
                                                int beatUnit, out string warning)
        {
            warning = null;
            if (entry == null) { warning = "null entry"; return null; }
            return FromText(entry.steps, beatsPerBar, beatUnit,
                            entry.swingPercent, entry.powerChord, out warning);
        }

        public static StepPatternPlan FromText(string text, int beatsPerBar, int beatUnit,
                                               int swingPercent, bool powerChord,
                                               out string warning)
        {
            if (!TryParse(text, out var steps, out warning)) return null;
            bool triplet = StripTripletPrefix(ref text);
            var sb = new StringBuilder(steps.Length + 2);
            if (triplet) sb.Append(TripletPrefix);
            for (int i = 0; i < steps.Length; i++)
                sb.Append(steps[i] == ChordStepKind.Accent ? 'X'
                        : steps[i] == ChordStepKind.Normal ? 'x'
                        : steps[i] == ChordStepKind.Ghost ? 'g'
                        : steps[i] == ChordStepKind.Tie ? '-' : '.');
            return new StepPatternPlan(steps, sb.ToString(),
                                       triplet ? TripletStepsPerBeatFor(beatUnit) : StepsPerBeatFor(beatUnit),
                                       beatsPerBar, swingPercent / 100.0, powerChord, triplet);
        }

        /// <summary>
        /// The card's template for this render ("the cards are palettes").
        ///
        /// 1. Entries that do not parse, or with weight &lt;= 0, are dropped
        ///    (each parse failure is reported in <paramref name="warnings"/>).
        ///    If every parsing entry has weight &lt;= 0, they all count 1.
        /// 2. If any remaining entry is a whole number of Part bars (exact
        ///    fit), only those compete: a card can carry a 16-step template
        ///    for 4/4 and a 20-step one for 5/4.
        /// 3. Weighted draw. <paramref name="rng"/> is consumed ONLY when two
        ///    or more entries compete (exactly one NextDouble); a single-entry
        ///    card draws nothing.
        ///
        /// Returns null when nothing is playable — the figure then degrades to
        /// Block (never silent).
        /// </summary>
        public static StepPatternPlan Resolve(IReadOnlyList<ChordStepPatternEntry> entries,
                                              int beatsPerBar, int beatUnit, System.Random rng,
                                              List<string> warnings = null)
        {
            if (entries == null || entries.Count == 0)
            {
                warnings?.Add("the card has no step templates (stepPatterns is empty)");
                return null;
            }

            var plans = new List<StepPatternPlan>(entries.Count);
            var weights = new List<double>(entries.Count);
            bool anyPositive = false;
            for (int i = 0; i < entries.Count; i++)
            {
                var plan = FromEntry(entries[i], beatsPerBar, beatUnit, out var w);
                if (w != null) warnings?.Add($"stepPatterns[{i}]: {w}");
                if (plan == null) continue;
                double weight = entries[i].weight;
                plans.Add(plan);
                weights.Add(weight);
                if (weight > 0) anyPositive = true;
            }
            if (plans.Count == 0) return null;

            if (!anyPositive)
            {
                warnings?.Add("every step template has weight <= 0; all count 1");
                for (int i = 0; i < weights.Count; i++) weights[i] = 1.0;
            }

            bool anyExact = false;
            for (int i = 0; i < plans.Count; i++)
                if (weights[i] > 0 && plans[i].ExactFit) { anyExact = true; break; }

            var pool = new List<int>(plans.Count);
            double total = 0;
            for (int i = 0; i < plans.Count; i++)
            {
                if (weights[i] <= 0) continue;
                if (anyExact && !plans[i].ExactFit) continue;
                pool.Add(i);
                total += weights[i];
            }

            if (pool.Count == 1 || rng == null) return plans[pool[0]];

            double roll = rng.NextDouble() * total;
            for (int k = 0; k < pool.Count; k++)
            {
                roll -= weights[pool[k]];
                if (roll < 0) return plans[pool[k]];
            }
            return plans[pool[pool.Count - 1]];
        }
    }
}
