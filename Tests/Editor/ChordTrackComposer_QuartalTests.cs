// CUARTAS-1 — the composer seam of the quartal voicings: off is inert, on emits the plan, the slide re-strikes.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using MidiGenPlay;
using MidiGenPlay.Composition;
using static MidiGenPlay.MusicTheory.MusicTheory;
using DwmNoteName = Melanchall.DryWetMidi.MusicTheory.NoteName;

namespace MidiGenPlay.Tests.Editor
{
    public class ChordTrackComposer_QuartalTests
    {
        private static readonly DwmNoteName[] CMajor =
        { DwmNoteName.C, DwmNoteName.D, DwmNoteName.E, DwmNoteName.F, DwmNoteName.G, DwmNoteName.A, DwmNoteName.B };

        private static ChordProgressionData Cadence() => Dbg1Fixtures.Progression("Quartal",
            (ScaleDegree.Supertonic, ChordQuality.Minor7), (ScaleDegree.Dominant, ChordQuality.Dominant7),
            (ScaleDegree.Tonic, ChordQuality.Major7), (ScaleDegree.Tonic, ChordQuality.Major7));

        private static ChordProgressionData LongMinor() // Dm7, four bars
        {
            var p = Dbg1Fixtures.Progression("QuartalVamp", (ScaleDegree.Supertonic, ChordQuality.Minor7));
            p.Measures = 4;
            p.events[0].lengthSteps = 64;
            return p;
        }

        private static List<(long t, int n, long d)> Render(ChordProgressionData prog, QuartalSettings q, int measures = 1)
        {
            var card = ScriptableObject.CreateInstance<BackingCardConfigSO>();
            if (q != null) card.quartal = q;
            var settings = Dbg1Fixtures.Settings();
            var part = Dbg1Fixtures.Part(Dbg1Fixtures.Track(TrackRole.Backing, Dbg1Fixtures.Instrument(), prog, card));
            part.Measures = measures;
            var ctx = new MidiGenerator.GenContext { Settings = settings, rng = new System.Random(7), trackSeed = 7 };
            return new ChordTrackComposer(settings, voicer: null).Compose(part, part.Tracks[0], 120, 0, ctx).GetNotes()
                .Select(n => (n.Time, (int)n.NoteNumber, n.Length)).OrderBy(x => x.Time).ThenBy(x => x.Item2).ToList();
        }

        private static QuartalSettings On(QuartalSettings.Slide slide = QuartalSettings.Slide.Off, bool minorOnly = false)
            => new QuartalSettings { chance = 1f, size = QuartalSettings.Size.Four, slide = slide, minorOnly = minorOnly };

        [Test]
        public void DefaultsOff_AndTheOtherFieldsAreInert()
        {
            Assert.AreEqual(0f, ScriptableObject.CreateInstance<BackingCardConfigSO>().quartal.chance);
            var tweaked = On(QuartalSettings.Slide.HalfBar, true);
            tweaked.chance = 0f;
            CollectionAssert.AreEqual(Render(Cadence(), null), Render(Cadence(), tweaked));
        }

        [Test]
        public void On_EmitsThePlannedStacks()
        {
            var notes = Render(Cadence(), On());
            var plan = ChordTrackComposer.PlanQuartalIfEnabled(Cadence(), CMajor, Dbg1Fixtures.Instrument(), On(), 7);
            var starts = notes.Select(x => x.t).Distinct().OrderBy(t => t).ToList();
            Assert.AreEqual(4, starts.Count);
            for (int i = 0; i < 4; i++)
                CollectionAssert.AreEqual(plan.voicings[i].Select(n => (int)n.NoteNumber).ToArray(),
                    notes.Where(x => x.t == starts[i]).Select(x => x.n).ToArray(), $"chord {i}");
        }

        [Test]
        public void MinorOnly_LeavesTheOthersToTheVoicer()
        {
            var plan = ChordTrackComposer.PlanQuartalIfEnabled(Cadence(), CMajor, Dbg1Fixtures.Instrument(), On(minorOnly: true), 7);
            CollectionAssert.AreEqual(new[] { true, false, false, false }, plan.voicings.Select(v => v != null).ToArray());
            Assert.AreEqual(4, Render(Cadence(), On(minorOnly: true)).Select(x => x.t).Distinct().Count());
        }

        [Test]
        public void Slide_AlternatesHomeAndOneStepUp()
        {
            var notes = Render(LongMinor(), On(QuartalSettings.Slide.AlternateBars), 4);
            var bars = notes.GroupBy(x => x.t).OrderBy(g => g.Key).Select(g => g.Select(x => x.n).ToArray()).ToList();
            Assert.AreEqual(4, bars.Count, "one strike per bar with Block");
            CollectionAssert.AreEqual(bars[0], bars[2]);
            CollectionAssert.AreEqual(QuartalPlanner.StepUp(bars[0], 2), bars[1]);
            CollectionAssert.AreEqual(bars[1], bars[3]);
        }

        [Test]
        public void Chance_IsAShareOfTheSeeds()
        {
            var q = On();
            q.chance = 0.5f;
            q.size = QuartalSettings.Size.Seeded;
            var plans = Enumerable.Range(0, 2000).Select(i => ChordTrackComposer.PlanQuartalIfEnabled(
                Cadence(), CMajor, Dbg1Fixtures.Instrument(),
                q, SongOrchestrator.ResolveTrackSeedPart(i, 0, TrackRole.Backing, "bob"))).Where(p => p != null).ToList();
            Assert.That(plans.Count, Is.InRange(880, 1120));
            foreach (int size in new[] { 3, 4, 5 })
                Assert.That(plans.Count(p => p.size == size) / (float)plans.Count, Is.InRange(0.27f, 0.40f), $"size {size}");
        }
    }
}
