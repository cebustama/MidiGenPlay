// CUARTAS-1 — chords in fourths, the pure planner (Documentation~/research/2026-12-18-cuartas-pruebas).
// No Unity types here: the paridad project runs this same file with dotnet.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using MidiGenPlay.Composition;
using Family = MidiGenPlay.Composition.QuartalPlanner.Family;
using QChord = MidiGenPlay.Composition.QuartalPlanner.Chord;
using Slide = MidiGenPlay.Composition.QuartalSettings.Slide;

namespace MidiGenPlay.Tests.Editor
{
    public class QuartalPlannerTests
    {
        private static readonly int[] CDorian = { 0, 2, 3, 5, 7, 9, 10 };
        private static readonly int[] CIonian = { 0, 2, 4, 5, 7, 9, 11 };
        private static readonly int[] CAeolian = { 0, 2, 3, 5, 7, 8, 10 };

        [Test]
        public void FiveNotes_IsTheSoWhatChord()
        {
            var v = QuartalPlanner.Plan(new[] { new QChord(2, Family.Minor) }, CIonian, 5)[0];
            CollectionAssert.AreEqual(new[] { 5, 5, 5, 4 }, v.Skip(1).Select((x, i) => x - v[i]).ToArray());
            Assert.AreEqual(2, v[0] % 12);
        }

        [Test]
        public void MajorCadence_VoicesBarelyMove() // ear case F: Dm7 – G7 – Cmaj7
        {
            var p = QuartalPlanner.Plan(new[]
            {
                new QChord(2, Family.Minor), new QChord(7, Family.Dominant), new QChord(0, Family.Major),
            }, CIonian, 4);
            CollectionAssert.AreEqual(new[] { 55, 60, 65, 69 }, p[0]);
            CollectionAssert.AreEqual(new[] { 53, 59, 64, 69 }, p[1]);
            CollectionAssert.AreEqual(new[] { 52, 57, 62, 67 }, p[2]);
        }

        [Test]
        public void Dominant_TakesItsTensionsFromTheMode()
        {
            var major = QuartalPlanner.Plan(new[] { new QChord(7, Family.Dominant) }, CIonian, 4)[0];
            var minor = QuartalPlanner.Plan(new[] { new QChord(7, Family.Dominant) }, CAeolian, 4)[0];
            CollectionAssert.AreEquivalent(new[] { 5, 11, 4, 9 }, major.Select(x => x % 12)); // ♭7 3 13 9
            CollectionAssert.AreEquivalent(new[] { 5, 11, 3, 8 }, minor.Select(x => x % 12)); // ♭7 3 ♭13 ♭9
        }

        [Test]
        public void EveryRootFamilyAndSize_FitsTheBandAndIsDeterministic()
        {
            foreach (Family f in System.Enum.GetValues(typeof(Family)))
                for (int root = 0; root < 12; root++)
                    foreach (var scale in new[] { CDorian, CIonian, CAeolian })
                        for (int size = 3; size <= 5; size++)
                        {
                            var ch = new[] { new QChord(root, f), new QChord(0, Family.Minor) };
                            var a = QuartalPlanner.Plan(ch, scale, size);
                            CollectionAssert.AreEqual(a[0], QuartalPlanner.Plan(ch, scale, size)[0]);
                            Assert.GreaterOrEqual(a[0][0], QuartalPlanner.Floor);
                            Assert.LessOrEqual(a[0].Last(), QuartalPlanner.Ceiling);
                            for (int i = 1; i < a[0].Length; i++) Assert.Greater(a[0][i], a[0][i - 1]);
                        }
        }

        [Test]
        public void StepUp_MovesEveryVoiceInTheChordsDorian()
            => CollectionAssert.AreEqual(new[] { 52, 57, 62, 67, 71 }, // E A D G B, the So What riff
                QuartalPlanner.StepUp(new[] { 50, 55, 60, 65, 69 }, 2));

        [Test]
        public void Slides_AlternateBars_HalfBar_AndShortChordsStay()
        {
            var alt = QuartalPlanner.Slides(16, 4, Slide.AlternateBars);
            CollectionAssert.AreEqual(new[] { false, true, false, true }, alt.Select(x => x.up));
            var half = QuartalPlanner.Slides(8, 4, Slide.HalfBar);
            CollectionAssert.AreEqual(new[] { true, false, true, false }, half.Select(x => x.up));
            CollectionAssert.AreEqual(new[] { 0d, 2d, 4d, 6d }, half.Select(x => x.start));
            Assert.AreEqual(1, QuartalPlanner.Slides(4, 4, Slide.AlternateBars).Count);
            Assert.AreEqual(1, QuartalPlanner.Slides(16, 4, Slide.Off).Count);
            CollectionAssert.AreEqual(new[] { 0d, 3d }, QuartalPlanner.Slides(6, 3, Slide.HalfBar).Select(x => x.start));
        }

        [Test]
        public void ShiftFor_KeepsThePianoAndMovesOtherRanges()
        {
            Assert.AreEqual(0, QuartalPlanner.ShiftFor(36, 95));
            Assert.AreEqual(12, QuartalPlanner.ShiftFor(60, 107));
            Assert.AreEqual(-12, QuartalPlanner.ShiftFor(24, 71));
        }
    }
}
