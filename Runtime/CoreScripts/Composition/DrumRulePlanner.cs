using System;
using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Standards;

namespace MidiGenPlay.Composition
{
    /// <summary>MGP-DRUM-RULE-1: what these drums do when the part's melody sings by a rule.</summary>
    public enum DrumRuleFollow
    {
        /// <summary>Nothing (default): byte-identical.</summary>
        Off = 0,
        /// <summary>The kick plays the count the voice sings (<see cref="MelodyFigurePlanner.RuleCount"/>).</summary>
        Count = 1,
        /// <summary>The count, plus a burst in every breath of the voice. The burst replaces the card's fills.</summary>
        CountAndAnswer = 2,
    }

    /// <summary>
    /// MGP-DRUM-RULE-1 (CUENTA-1) — the drums copy the count of the mathematical singing and
    /// answer in its breaths. Pure planning over the drum surface (<see cref="DrumFillPlanner.Hit"/>),
    /// like <see cref="DrumPushPlanner"/>; no rng. Ear page:
    /// Documentation~/research/2026-12-24-banda-regla-pruebas, cases B and F.
    /// </summary>
    public static class DrumRulePlanner
    {
        private const double Eps = 1e-6;
        public const int KickVelocity = 100;
        public const int DownbeatVelocity = 112;
        public const int AnswerVelocityStart = 84;
        public const int AnswerVelocityEnd = 112;
        private const int GridSpb = 4;   // sixteenths

        /// <summary>
        /// The bars where the voice stops and breathes, or null when the part has no melody that
        /// sings by a rule. Reads the cards only, so the drums can keep composing first (PASS 0).
        /// </summary>
        public static List<int> StopBarsOf(SongConfig.PartConfig part)
        {
            if (part?.Tracks == null ||
                part.TimeSignature != MusicTheory.MusicTheory.TimeSignature.FourFour) return null;
            foreach (var t in part.Tracks)
                if (t != null && t.Role == TrackRole.Melody &&
                    t.Parameters?.Style is MelodyCardConfigSO m && m.SingsByRule && m.patternOverride == null)
                    return MelodyFigurePlanner.RuleStopBars(m.figureSettings, Math.Max(1, part.Measures));
            return null;
        }

        /// <summary>
        /// The surface with the kick on the count in every bar and, with <paramref name="answer"/>, six
        /// sixteenths in each breath (five snares and a kick) instead of whatever was there.
        /// <paramref name="fills"/> (may be null) keep their own kicks. The input is not mutated.
        /// </summary>
        public static List<DrumFillPlanner.Hit> Apply(
            IReadOnlyList<DrumFillPlanner.Hit> surface,
            IReadOnlyList<int> stopBars,
            int bars,
            bool answer,
            IReadOnlyList<DrumFillPlanner.FillChoice> fills)
        {
            const int bpb = MelodyFigurePlanner.BeatsPerBar;
            var h = surface?.ToList() ?? new List<DrumFillPlanner.Hit>();

            var kick = First(h, DrumFillPlanner.IsKick, GeneralMidiPercussion.AcousticBassDrum);
            var snare = First(h, IsSnare, GeneralMidiPercussion.AcousticSnare);

            bool InFill(double beat) => fills != null && fills.Any(c =>
                beat >= c.measure * bpb + c.startBeat - Eps && beat < (c.measure + 1) * bpb - Eps);
            bool InAnswer(double beat) => answer && stopBars != null && stopBars.Any(b =>
                beat >= b * bpb + MelodyFigurePlanner.RuleStopBeats - Eps && beat < (b + 1) * bpb - Eps);

            h.RemoveAll(x => InAnswer(x.Beat) || (DrumFillPlanner.IsKick(x.instrument) && !InFill(x.Beat)));

            for (int b = 0; b < bars; b++)
            {
                double beat = b * bpb;
                foreach (double slot in MelodyFigurePlanner.RuleCount)
                {
                    if (!InFill(beat) && !InAnswer(beat))
                        h.Add(DrumPushPlanner.MakeHit(kick, beat,
                            Math.Abs(beat - b * bpb) < Eps ? DownbeatVelocity : KickVelocity, GridSpb));
                    beat += slot;
                }
            }

            if (answer && stopBars != null)
            {
                int n = (int)Math.Round((bpb - MelodyFigurePlanner.RuleStopBeats) * GridSpb);
                foreach (int b in stopBars)
                    for (int i = 0; i < n; i++)
                        h.Add(DrumPushPlanner.MakeHit(i == n - 1 ? kick : snare,
                            b * bpb + MelodyFigurePlanner.RuleStopBeats + i / (double)GridSpb,
                            AnswerVelocityStart + (AnswerVelocityEnd - AnswerVelocityStart) * i / Math.Max(1, n - 1),
                            GridSpb));
            }

            return h.Select((x, i) => (x, i)).OrderBy(t => t.x.Beat).ThenBy(t => t.i).Select(t => t.x).ToList();
        }

        /// <summary>The answers as fills, so the published accents carry the fill flag there and the
        /// listeners leave room.</summary>
        public static IEnumerable<DrumFillPlanner.FillChoice> AnswersAsFills(IReadOnlyList<int> stopBars) =>
            stopBars.Select(b => new DrumFillPlanner.FillChoice
            {
                measure = b, startBeat = (int)MelodyFigurePlanner.RuleStopBeats,
                procedural = true, proceduralVariant = -1,
            });

        private static GeneralMidiPercussion First(List<DrumFillPlanner.Hit> h,
            Func<GeneralMidiPercussion, bool> f, GeneralMidiPercussion otherwise)
        {
            int i = h.FindIndex(x => f(x.instrument));
            return i >= 0 ? h[i].instrument : otherwise;
        }

        private static bool IsSnare(GeneralMidiPercussion p)
            => p == GeneralMidiPercussion.AcousticSnare || p == GeneralMidiPercussion.ElectricSnare;
    }
}
