#if UNITY_EDITOR
// NORMALIZA-COMPAS-1 — fitting a grid drum pattern to a Part in another meter.
//
//   1. Pure map (DrumMeterFit.BuildMap): where every hit lands in 5/4, 3/4,
//      6/8, 7/8 and 12/8; repeat from step 0 (N1), cut (N2), real time across
//      beat units (N3); two-bar patterns; determinism.
//   2. Stretch (N4): the old proportional mapping, pinned verbatim (the snare
//      of beat 2 lands on 2.25, the one of beat 4 on 4.75).
//   3. Composer seam (RhythmTrackComposer.FitPatternToMeter): same beats per
//      measure returns the SAME asset (byte-identical), velocities survive,
//      the asset is never mutated, and the published onsets sit on the beat.
//
// See runtime/SSoT_Composer_Rhythm_Track.md (meter fit).

using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Standards;
using MidiGenPlay;
using MidiGenPlay.Composition;
using NUnit.Framework;
using UnityEngine;
using TimeSignature = MidiGenPlay.MusicTheory.MusicTheory.TimeSignature;

namespace MidiGenPlay.Tests.Editor
{
    public class DrumMeterFitTests
    {
        // ------------------------------------------------------------------
        // Pure helpers
        // ------------------------------------------------------------------

        /// <summary>Destination steps that sound, for a source lane given as
        /// active absolute steps.</summary>
        private static int[] Fit(
            int[] srcActiveSteps, int measures,
            int srcBeats, int srcSub, int srcUnit,
            int dstBeats, int dstUnit,
            MeterFitMode mode, out int dstSub)
        {
            var set = new HashSet<int>(srcActiveSteps);
            var map = DrumMeterFit.BuildMap(
                measures, srcBeats, srcSub, srcUnit, dstBeats, dstUnit, mode,
                i => set.Contains(i), out dstSub);
            return Enumerable.Range(0, map.Length)
                .Where(d => map[d] >= 0 && set.Contains(map[d]))
                .ToArray();
        }

        // 4/4 rock on a sixteenth grid: kick on 1 and 3, snare on 2 and 4.
        private static readonly int[] Kick44 = { 0, 8 };
        private static readonly int[] Snare44 = { 4, 12 };
        private static readonly int[] Hat44 = { 0, 2, 4, 6, 8, 10, 12, 14 };

        // ------------------------------------------------------------------
        // 1. KeepBeats
        // ------------------------------------------------------------------

        [Test]
        public void KeepBeats_FourFourOnFiveFour_HitsStayOnTheirBeats_AndBeatFiveRepeatsBeatOne()
        {
            var snare = Fit(Snare44, 1, 4, 4, 4, 5, 4, MeterFitMode.KeepBeats, out int sub);
            var kick = Fit(Kick44, 1, 4, 4, 4, 5, 4, MeterFitMode.KeepBeats, out _);
            var hat = Fit(Hat44, 1, 4, 4, 4, 5, 4, MeterFitMode.KeepBeats, out _);

            Assert.AreEqual(4, sub);
            CollectionAssert.AreEqual(new[] { 4, 12 }, snare, "snare on beats 2 and 4");
            CollectionAssert.AreEqual(new[] { 0, 8, 16 }, kick, "kick on 1, 3 and the repeated 1 (beat 5)");
            CollectionAssert.AreEqual(new[] { 0, 2, 4, 6, 8, 10, 12, 14, 16, 18 }, hat, "hats never stop");
        }

        [Test]
        public void KeepBeats_FourFourOnThreeFour_CutsAtTheBarLine()
        {
            var snare = Fit(Snare44, 1, 4, 4, 4, 3, 4, MeterFitMode.KeepBeats, out int sub);
            var kick = Fit(Kick44, 1, 4, 4, 4, 3, 4, MeterFitMode.KeepBeats, out _);

            Assert.AreEqual(4, sub);
            CollectionAssert.AreEqual(new[] { 4 }, snare);
            CollectionAssert.AreEqual(new[] { 0, 8 }, kick);
        }

        [Test]
        public void KeepBeats_FourFourOnSixEight_RealTime_FirstThreeQuarters()
        {
            // Sixteenths: 4 per quarter in 4/4, 2 per eighth in 6/8.
            var snare = Fit(Snare44, 1, 4, 4, 4, 6, 8, MeterFitMode.KeepBeats, out int sub);
            var kick = Fit(Kick44, 1, 4, 4, 4, 6, 8, MeterFitMode.KeepBeats, out _);

            Assert.AreEqual(2, sub, "the sixteenth grid is kept: 2 steps per eighth");
            CollectionAssert.AreEqual(new[] { 4 }, snare, "snare on the 2nd quarter = eighth 3");
            CollectionAssert.AreEqual(new[] { 0, 8 }, kick, "kick on quarters 1 and 3 = eighths 1 and 5");
        }

        [Test]
        public void KeepBeats_FourFourOnTwelveEight_WholeBarThenTwoQuarters()
        {
            var kick = Fit(Kick44, 1, 4, 4, 4, 12, 8, MeterFitMode.KeepBeats, out int sub);
            var snare = Fit(Snare44, 1, 4, 4, 4, 12, 8, MeterFitMode.KeepBeats, out _);

            Assert.AreEqual(2, sub);
            CollectionAssert.AreEqual(new[] { 0, 8, 16 }, kick);
            CollectionAssert.AreEqual(new[] { 4, 12, 20 }, snare);
        }

        [Test]
        public void KeepBeats_FourFourOnSevenEight_CutsMidBeat()
        {
            var hat = Fit(Hat44, 1, 4, 4, 4, 7, 8, MeterFitMode.KeepBeats, out int sub);
            Assert.AreEqual(2, sub);
            CollectionAssert.AreEqual(new[] { 0, 2, 4, 6, 8, 10, 12 }, hat, "seven eighths, one hat each");
        }

        [Test]
        public void KeepBeats_QuarterGridOnSixEight_OneStepEveryTwoEighths()
        {
            // subdivisions 1 in 4/4 (quarters) -> 1 step per eighth; a quarter = 2 steps.
            var all = Fit(new[] { 0, 1, 2, 3 }, 1, 4, 1, 4, 6, 8, MeterFitMode.KeepBeats, out int sub);
            Assert.AreEqual(1, sub);
            CollectionAssert.AreEqual(new[] { 0, 2, 4 }, all);
        }

        [Test]
        public void KeepBeats_SixEightOnFourFour_EighthsStayEighths_AndWrap()
        {
            // 6/8 with 2 steps per eighth; dotted-quarter pulse on eighths 1 and 4.
            var pulse = Fit(new[] { 0, 6 }, 1, 6, 2, 8, 4, 4, MeterFitMode.KeepBeats, out int sub);
            Assert.AreEqual(4, sub, "sixteenth grid in 4/4");
            CollectionAssert.AreEqual(new[] { 0, 6, 12 }, pulse, "eighths 1 and 4, then the pattern restarts on eighth 7");
        }

        [Test]
        public void KeepBeats_ThreeFourOnSixEight_IsExact()
        {
            var kick = Fit(new[] { 0, 4, 8 }, 1, 3, 4, 4, 6, 8, MeterFitMode.KeepBeats, out int sub);
            Assert.AreEqual(2, sub);
            CollectionAssert.AreEqual(new[] { 0, 4, 8 }, kick);
        }

        [Test]
        public void KeepBeats_TwoBarPattern_EachBarFeedsItsOwnBar()
        {
            // Bar 1: kick on 1. Bar 2: kick on 2. Sixteenth grid.
            var kick = Fit(new[] { 0, 16 + 4 }, 2, 4, 4, 4, 5, 4, MeterFitMode.KeepBeats, out _);
            // 5/4 bars are 20 steps. Bar 1: 0 and the repeated beat 1 (16). Bar 2: beat 2 (20 + 4).
            CollectionAssert.AreEqual(new[] { 0, 16, 24 }, kick);
        }

        [Test]
        public void KeepBeats_TripletGrid_KeepsTriplets()
        {
            var sw = Fit(new[] { 0, 2, 3, 5 }, 1, 4, 3, 4, 5, 4, MeterFitMode.KeepBeats, out int sub);
            Assert.AreEqual(3, sub);
            CollectionAssert.AreEqual(new[] { 0, 2, 3, 5, 12, 14 }, sw);
        }

        [Test]
        public void Deterministic_SameInputsSameMap()
        {
            foreach (var mode in new[] { MeterFitMode.KeepBeats, MeterFitMode.Stretch })
            {
                var a = Fit(Hat44, 2, 4, 4, 4, 5, 4, mode, out int sa);
                var b = Fit(Hat44, 2, 4, 4, 4, 5, 4, mode, out int sb);
                Assert.AreEqual(sa, sb);
                CollectionAssert.AreEqual(a, b);
            }
        }

        // ------------------------------------------------------------------
        // 2. Stretch (the old behaviour, pinned)
        // ------------------------------------------------------------------

        [Test]
        public void Stretch_FourFourOnFiveFour_IsTheOldFourAgainstFive()
        {
            var snare = Fit(Snare44, 1, 4, 4, 4, 5, 4, MeterFitMode.Stretch, out int sub);
            var kick = Fit(Kick44, 1, 4, 4, 4, 5, 4, MeterFitMode.Stretch, out _);

            Assert.AreEqual(4, sub);
            // Beat 2 -> step 5 (beat 2.25); beat 4 -> step 15 (beat 4.75).
            CollectionAssert.AreEqual(new[] { 5, 15 }, snare);
            CollectionAssert.AreEqual(new[] { 0, 10 }, kick);
        }

        [Test]
        public void Stretch_MatchesTheOldFormula_OnEveryStep()
        {
            // The pre-NORMALIZA code: dstIn = RoundToInt((float)(sIn / srcSteps * dstSteps)).
            foreach (var (srcBeats, dstBeats, sub) in new[] { (4, 5, 4), (4, 3, 4), (4, 6, 4), (4, 7, 2), (3, 5, 3), (5, 4, 4) })
            {
                int srcSteps = srcBeats * sub, dstSteps = dstBeats * sub;
                for (int s = 0; s < srcSteps; s++)
                {
                    int expected = Mathf.Clamp(
                        Mathf.RoundToInt((float)((double)s / srcSteps * dstSteps)), 0, dstSteps - 1);
                    var got = Fit(new[] { s }, 1, srcBeats, sub, 4, dstBeats, 4, MeterFitMode.Stretch, out _);
                    CollectionAssert.AreEqual(new[] { expected }, got,
                        $"{srcBeats}->{dstBeats} sub={sub} step {s}");
                }
            }
        }

        // ------------------------------------------------------------------
        // 3. Composer seam
        // ------------------------------------------------------------------

        private static DrumPatternData Rock44()
        {
            var d = ScriptableObject.CreateInstance<DrumPatternData>();
            d.name = "Rock44";
            d.DisplayName = d.name;
            d.TimeSignature = TimeSignature.FourFour;
            d.beatsPerMeasure = 4;
            d.subdivisions = 4;
            d.Measures = 1;
            d.bpmMin = 90;
            d.bpmMax = 140;
            d.lanes = new List<DrumPatternData.Lane>
            {
                Lane(GeneralMidiPercussion.AcousticBassDrum, 100, (0, 0), (8, 90)),
                Lane(GeneralMidiPercussion.AcousticSnare, 110, (4, 0), (12, 120)),
            };
            return d;
        }

        private static DrumPatternData.Lane Lane(
            GeneralMidiPercussion inst, int defVel, params (int step, int vel)[] hits)
        {
            var lane = new DrumPatternData.Lane
            {
                instrument = inst,
                defaultVelocity = defVel,
                steps = new List<DrumPatternData.StepState>(),
            };
            for (int s = 0; s < 16; s++)
            {
                int i = System.Array.FindIndex(hits, h => h.step == s);
                lane.steps.Add(i >= 0
                    ? DrumPatternData.StepState.On(hits[i].vel)
                    : DrumPatternData.StepState.Off);
            }
            return lane;
        }

        private static int[] Active(DrumPatternData.Lane lane) =>
            Enumerable.Range(0, lane.steps.Count).Where(i => lane.steps[i].active).ToArray();

        [Test]
        public void SameBeatsPerMeasure_ReturnsTheSameAsset()
        {
            var src = Rock44();
            Assert.AreSame(src, RhythmTrackComposer.FitPatternToMeter(src, TimeSignature.FourFour));
            Assert.AreSame(src, RhythmTrackComposer.FitPatternToMeter(
                src, TimeSignature.FourFour, MeterFitMode.Stretch));
        }

        [Test]
        public void FiveFour_KeepBeats_CloneOnTheBeat_VelocitiesKept_AssetUntouched()
        {
            var src = Rock44();
            var fitted = RhythmTrackComposer.FitPatternToMeter(src, TimeSignature.FiveFour);

            Assert.AreNotSame(src, fitted);
            Assert.AreEqual(TimeSignature.FiveFour, fitted.TimeSignature);
            Assert.AreEqual(5, fitted.beatsPerMeasure);
            Assert.AreEqual(4, fitted.subdivisions);
            Assert.AreEqual(1, fitted.Measures);
            Assert.AreEqual(90, fitted.bpmMin);
            Assert.AreEqual(140, fitted.bpmMax);

            CollectionAssert.AreEqual(new[] { 0, 8, 16 }, Active(fitted.lanes[0]));
            CollectionAssert.AreEqual(new[] { 4, 12 }, Active(fitted.lanes[1]));
            Assert.AreEqual(90, fitted.lanes[0].steps[8].velocity, "per-step velocity survives");
            Assert.AreEqual(120, fitted.lanes[1].steps[12].velocity);
            Assert.AreEqual(100, fitted.lanes[0].defaultVelocity);

            // The asset is not mutated.
            Assert.AreEqual(4, src.beatsPerMeasure);
            Assert.AreEqual(16, src.lanes[0].steps.Count);
            CollectionAssert.AreEqual(new[] { 0, 8 }, Active(src.lanes[0]));
        }

        [Test]
        public void FiveFour_Stretch_IsTheOldOutput()
        {
            var fitted = RhythmTrackComposer.FitPatternToMeter(
                Rock44(), TimeSignature.FiveFour, MeterFitMode.Stretch);

            Assert.AreEqual(4, fitted.subdivisions);
            CollectionAssert.AreEqual(new[] { 0, 10 }, Active(fitted.lanes[0]));
            CollectionAssert.AreEqual(new[] { 5, 15 }, Active(fitted.lanes[1]));
        }

        [Test]
        public void SixEight_KeepBeats_SixteenthGridKept()
        {
            var fitted = RhythmTrackComposer.FitPatternToMeter(Rock44(), TimeSignature.SixEight);

            Assert.AreEqual(6, fitted.beatsPerMeasure);
            Assert.AreEqual(2, fitted.subdivisions);
            Assert.AreEqual(12, fitted.lanes[0].steps.Count);
            CollectionAssert.AreEqual(new[] { 0, 8 }, Active(fitted.lanes[0]));
            CollectionAssert.AreEqual(new[] { 4 }, Active(fitted.lanes[1]));
        }

        [Test]
        public void CardDefault_IsKeepBeats()
        {
            var card = ScriptableObject.CreateInstance<RhythmCardConfigSO>();
            Assert.AreEqual(MeterFitMode.KeepBeats, card.meterFit);
        }
    }
}
#endif
