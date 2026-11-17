#if UNITY_EDITOR
// PATRON-BPM-1 (D-BPM-1 = A): each drum pattern can carry a comfortable tempo
// range; the palette pick keeps only the patterns whose range holds the part BPM.
// Locks:
//   - no ranges in the palette = the pre-batch pick, byte for byte (same item AND
//     same rng state after the pick), compared against PaletteSelector directly;
//   - with ranges, only fitting patterns are picked (patterns without a range fit);
//   - nothing fits = pick among all (FellBack), same pick as unfiltered;
//   - D2 = A: the filter never changes how much rng is consumed;
//   - D4 = A: a weight-0 entry never "fits";
//   - one-sided ranges; D5 = A: the card's explicit override is never filtered.

using System.Collections.Generic;
using Melanchall.DryWetMidi.Standards;
using NUnit.Framework;
using UnityEngine;
using MidiGenPlay;
using MidiGenPlay.Composition;
using TimeSignature = MidiGenPlay.MusicTheory.MusicTheory.TimeSignature;

namespace MidiGenPlay.Tests.Editor
{
    public class PatternTempoFilterTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private DrumPatternData P(string name, int bpmMin = 0, int bpmMax = 0, int kicks = 2)
        {
            var p = ScriptableObject.CreateInstance<DrumPatternData>();
            p.name = name;
            p.TimeSignature = TimeSignature.FourFour;
            p.beatsPerMeasure = 4;
            p.subdivisions = 2;
            p.Measures = 1;
            p.bpmMin = bpmMin;
            p.bpmMax = bpmMax;
            var steps = new List<DrumPatternData.StepState>();
            for (int i = 0; i < 8; i++)
                steps.Add(i < kicks * 2 && i % 2 == 0
                    ? DrumPatternData.StepState.On() : DrumPatternData.StepState.Off);
            p.lanes = new List<DrumPatternData.Lane>
            {
                new DrumPatternData.Lane
                {
                    instrument = GeneralMidiPercussion.BassDrum1,
                    defaultVelocity = 100,
                    steps = steps,
                }
            };
            _created.Add(p);
            return p;
        }

        private DrumPatternPaletteSO Palette(bool preferExact, params (DrumPatternData p, float w)[] entries)
        {
            var pal = ScriptableObject.CreateInstance<DrumPatternPaletteSO>();
            pal.name = "TestPalette";
            pal.preferExactTimeSignatureMatches = preferExact;
            pal.entries = new List<DrumPatternPaletteSO.WeightedEntry>();
            foreach (var (p, w) in entries)
                pal.entries.Add(new DrumPatternPaletteSO.WeightedEntry { pattern = p, weight = w });
            _created.Add(pal);
            return pal;
        }

        // The pre-batch PatternFinder.Pick body, verbatim, as the reference.
        private static DrumPatternData ReferencePick(
            DrumPatternPaletteSO palette, TimeSignature ts, System.Random rng)
        {
            int groupCount = PaletteSelector.DefaultGroupingCount(ts);
            var cands = new List<Candidate<DrumPatternData>>();
            foreach (var e in palette.entries)
            {
                if (e == null || e.pattern == null) continue;
                cands.Add(new Candidate<DrumPatternData>(
                    e.pattern, e.weight, PatternFinder.FeaturesFor(e.pattern, groupCount)));
            }
            return PaletteSelector.Pick(cands, ts, palette.preferExactTimeSignatureMatches,
                4, rng, false, "PATTERN_PICK", palette.GetDisplayName());
        }

        // ---------------- byte-identical without ranges ----------------

        [Test]
        public void NoRanges_PickAndRngState_IdenticalToPreBatch([Values(false, true)] bool preferExact)
        {
            var pal = Palette(preferExact,
                (P("A", kicks: 1), 1f), (P("B", kicks: 2), 3f), (P("C", kicks: 4), 2f),
                (P("Zero"), 0f), (P("D", kicks: 3), 0.5f));

            foreach (int bpm in new[] { 0, 70, 100, 150, 190, 240 })
                for (int seed = 0; seed < 300; seed++)
                {
                    var rRef = new System.Random(seed);
                    var rNew = new System.Random(seed);
                    var expected = ReferencePick(pal, TimeSignature.FourFour, rRef);
                    var actual = PatternFinder.Pick(pal, TimeSignature.FourFour, 4, rNew,
                        bpm, out var info);

                    Assert.AreSame(expected, actual, $"bpm={bpm} seed={seed}");
                    Assert.AreEqual(rRef.Next(), rNew.Next(), $"rng state bpm={bpm} seed={seed}");
                    Assert.AreEqual(TempoFilterStatus.NoRanges, info.status);
                }
        }

        [Test]
        public void LegacyOverload_StillMatchesPreBatch()
        {
            var pal = Palette(false, (P("A", 90, 120), 1f), (P("B", 140, 0), 2f));
            for (int seed = 0; seed < 200; seed++)
            {
                var rRef = new System.Random(seed);
                var rNew = new System.Random(seed);
                Assert.AreSame(ReferencePick(pal, TimeSignature.FourFour, rRef),
                    PatternFinder.Pick(pal, TimeSignature.FourFour, 4, rNew));
                Assert.AreEqual(rRef.Next(), rNew.Next());
            }
        }

        // ---------------- with ranges ----------------

        [Test]
        public void WithRanges_OnlyFittingPatternsArePicked()
        {
            var slow = P("Slow", 0, 125);
            var fast = P("Fast", 140, 0);
            var any = P("Any");
            var pal = Palette(false, (slow, 1f), (fast, 1f), (any, 1f));

            var seenAt100 = new HashSet<DrumPatternData>();
            var seenAt190 = new HashSet<DrumPatternData>();
            for (int seed = 0; seed < 400; seed++)
            {
                seenAt100.Add(PatternFinder.Pick(pal, TimeSignature.FourFour, 4,
                    new System.Random(seed), 100, out var i100));
                seenAt190.Add(PatternFinder.Pick(pal, TimeSignature.FourFour, 4,
                    new System.Random(seed), 190, out var i190));
                Assert.AreEqual(TempoFilterStatus.Filtered, i100.status);
                Assert.AreEqual(2, i100.fitCount);
                Assert.AreEqual(3, i100.totalCount);
                Assert.AreEqual(100, i100.partBpm);
            }
            CollectionAssert.AreEquivalent(new[] { slow, any }, seenAt100);
            CollectionAssert.AreEquivalent(new[] { fast, any }, seenAt190);
        }

        [Test]
        public void NothingFits_FallsBackToAll_SamePickAsUnfiltered()
        {
            var pal = Palette(false, (P("A", 90, 120), 1f), (P("B", 80, 110, kicks: 4), 2f));
            for (int seed = 0; seed < 200; seed++)
            {
                var rRef = new System.Random(seed);
                var rNew = new System.Random(seed);
                var expected = ReferencePick(pal, TimeSignature.FourFour, rRef);
                var actual = PatternFinder.Pick(pal, TimeSignature.FourFour, 4, rNew, 190, out var info);
                Assert.AreSame(expected, actual);
                Assert.AreEqual(rRef.Next(), rNew.Next());
                Assert.AreEqual(TempoFilterStatus.FellBack, info.status);
                Assert.AreEqual(0, info.fitCount);
                Assert.AreEqual(2, info.totalCount);
            }
        }

        [Test]
        public void Filter_ConsumesRngExactlyLikeNoFilter()
        {
            var pal = Palette(true, (P("A", 0, 125), 1f), (P("B", 140, 0), 1f), (P("C"), 3f));
            for (int seed = 0; seed < 300; seed++)
            {
                var rRef = new System.Random(seed);
                var rNew = new System.Random(seed);
                ReferencePick(pal, TimeSignature.FourFour, rRef);
                PatternFinder.Pick(pal, TimeSignature.FourFour, 4, rNew, 100, out _);
                Assert.AreEqual(rRef.NextDouble(), rNew.NextDouble(), $"seed={seed}");
            }
        }

        [Test]
        public void WeightZero_NeverFits()
        {
            var off = P("Off");                // no range, but weight 0
            var outOfRange = P("Out", 0, 90);  // weight 1, does not fit 120
            var on = P("On", 100, 140);        // weight 1, fits
            var pal = Palette(false, (off, 0f), (outOfRange, 1f), (on, 1f));
            for (int seed = 0; seed < 300; seed++)
            {
                var picked = PatternFinder.Pick(pal, TimeSignature.FourFour, 4,
                    new System.Random(seed), 120, out var info);
                Assert.AreSame(on, picked, $"seed={seed}");
                Assert.AreEqual(1, info.fitCount);
            }
        }

        [Test]
        public void FitsBpm_OneSidedAndInclusive()
        {
            var none = P("None");
            var min = P("Min", 90, 0);
            var max = P("Max", 0, 125);
            var both = P("Both", 90, 125);

            Assert.IsFalse(none.HasBpmRange);
            Assert.IsTrue(none.FitsBpm(1) && none.FitsBpm(300));
            Assert.IsTrue(min.FitsBpm(90) && min.FitsBpm(300) && !min.FitsBpm(89));
            Assert.IsTrue(max.FitsBpm(125) && max.FitsBpm(1) && !max.FitsBpm(126));
            Assert.IsTrue(both.FitsBpm(90) && both.FitsBpm(125) && !both.FitsBpm(89) && !both.FitsBpm(126));
            Assert.AreEqual("90–125", both.BpmRangeLabel);
            Assert.AreEqual("≥ 90", min.BpmRangeLabel);
            Assert.AreEqual("≤ 125", max.BpmRangeLabel);
            Assert.AreEqual("", none.BpmRangeLabel);
        }

        [Test]
        public void DeepCloneRuntime_KeepsRange()
        {
            var c = P("R", 90, 125).DeepCloneRuntime();
            _created.Add(c);
            Assert.AreEqual(90, c.bpmMin);
            Assert.AreEqual(125, c.bpmMax);
        }

        // ---------------- card level ----------------

        [Test]
        public void Card_PaletteFiltered_OverrideNeverFiltered()
        {
            var slow = P("Slow", 0, 125);
            var fast = P("Fast", 140, 0);
            var card = ScriptableObject.CreateInstance<RhythmCardConfigSO>();
            _created.Add(card);
            card.patternPalette = Palette(false, (slow, 1f), (fast, 1f));

            for (int seed = 0; seed < 100; seed++)
            {
                var picked = card.PickPatternOverride(new System.Random(seed),
                    TimeSignature.FourFour, null, out var info, false, 190);
                _created.Add(picked);
                Assert.AreEqual("Fast", info.sourceAssetName);
                Assert.AreEqual(TempoFilterStatus.Filtered, info.tempo.status);
            }

            card.patternOverride = slow; // out of range at 190, but explicit: wins
            var o = card.PickPatternOverride(new System.Random(1),
                TimeSignature.FourFour, null, out var oInfo, false, 190);
            _created.Add(o);
            Assert.AreEqual("Slow", oInfo.sourceAssetName);
            Assert.IsFalse(oInfo.fromPalette);
            Assert.AreEqual(TempoFilterStatus.NoRanges, oInfo.tempo.status);
        }
    }
}
#endif
