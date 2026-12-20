// JAZZ-ESTILOS-1 — triplet step templates with ties (Charleston) and parts that take the progression's length.
using System.Linq;
using Melanchall.DryWetMidi.Interaction;
using MidiGenPlay;
using MidiGenPlay.Composition;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;

namespace MidiGenPlay.Tests.Editor
{
    public class JazzEstilos1Tests
    {
        private const double Tol = 1e-9;
        private const string Charleston = "3: X-- ..x -.. ... | ..x -.. X-- ...";

        private static StepPatternPlan P(string text, int beats = 4, int unit = 4, int swing = 50)
        {
            var plan = StepPatternPlan.FromText(text, beats, unit, swing, false, out var w);
            Assert.That(plan, Is.Not.Null, w);
            return plan;
        }

        private static (double t, double d, int v)[] Hits(StepPatternPlan plan, double start, double dur) =>
            ChordArticulator.PlanHits(ChordExpressionType.StepPattern, ArpeggioRate.Eighth, start, dur, 4, 3, 100,
                stepPattern: plan).Select(h => (h.StartBeats, h.DurBeats, h.Velocity)).ToArray();

        [Test]
        public void Charleston_FallsOnTheSwungEighths()
        {
            var plan = P(Charleston);
            Assert.That(plan.Triplet && plan.ExactFit, Is.True);
            Assert.That(plan.AuthoredBars, Is.EqualTo(2));
            var h = Hits(plan, 0, 8);
            Assert.That(h.Select(x => x.t), Is.EqualTo(new[] { 0, 5 / 3.0, 4 + 2 / 3.0, 6 }).Within(Tol));
            Assert.That(h.Select(x => x.d), Is.EqualTo(new[] { 2.9 / 3, 1.55 / 3, 1.55 / 3, 2.9 / 3 }).Within(Tol));
            Assert.That(h.Select(x => x.v), Is.EqualTo(new[] { 115, 85, 85, 115 }));
        }

        [Test]
        public void Charleston_OverPushedChords_PlaysTheNextChordEarly()
        {
            // Two chords per bar for two bars, each change pushed a swung eighth early by the real planner.
            var plan = P(Charleston);
            var hr = HarmonicRhythmPlanner.Plan(
                Enumerable.Range(0, 4).Select(i => new HarmonicRhythmPlanner.Event(i * 2, 2)).ToList(), 4,
                HarmonicRhythmPlanner.FromCard(new HarmonicRhythmSettings
                    { anticipation = HarmonicRhythmSettings.Anticipation.SwingEighth, density = 1f }, 4, 7).Value, 4);
            var onsets = new[] { 0, 5 / 3.0, 4 + 2 / 3.0, 6 };
            for (int i = 0; i < 4; i++)
            {
                var (s, d) = ChordTrackComposer.PushedWindow(hr[i], i * 2, 2);
                var h = Hits(plan, s, d);
                Assert.That(h.Length, Is.EqualTo(1), $"chord {i}");
                Assert.That(h[0].t, Is.EqualTo(onsets[i]).Within(Tol), $"chord {i}");
                Assert.That(h[0].d, Is.LessThan(1), $"chord {i}: no Block fallback");
            }
        }

        [Test]
        public void Swing_DoesNotMoveATripletTemplate()
            => Assert.That(Hits(P(Charleston, swing: 66), 0, 8), Is.EqualTo(Hits(P(Charleston), 0, 8)));

        [Test]
        public void Ties_AlsoWorkOnSixteenths_AndAreClippedAtTheChord()
        {
            var h = Hits(P("X-.. x--- .... ...."), 0, 1.5);
            Assert.That(h.Select(x => x.t), Is.EqualTo(new[] { 0, 1.0 }).Within(Tol));
            Assert.That(h.Select(x => x.d), Is.EqualTo(new[] { 0.475, 0.5 }).Within(Tol));
        }

        [Test]
        public void Parser_TiesAloneDoNotSound_AndTextKeepsThePrefix()
        {
            Assert.That(StepPatternPlan.TryParse("3: --- ...", out _, out _), Is.False);
            Assert.That(P("3: X-- ...").Text, Is.EqualTo("3:X--..."));
            Assert.That(P("X . . .").Triplet, Is.False);
        }

        [Test]
        public void SixEight_ReadsTripletsAsItsOwnEighths()
        {
            var plan = P("3: X-- x--", 6, 8);
            Assert.That(plan.StepsPerBeat, Is.EqualTo(1));
            Assert.That(plan.ExactFit, Is.True);
        }

        [TestCase(8, 12, 12)] [TestCase(8, 10, 10)] [TestCase(8, 8, 8)] [TestCase(8, 4, 8)] [TestCase(8, 2, 8)]
        [TestCase(8, 5, 10)] [TestCase(4, 12, 4)] [TestCase(16, 12, 12)] [TestCase(8, 24, 8)] [TestCase(12, 12, 12)] [TestCase(8, 0, 8)]
        public void AdoptedMeasures_TakesWholeTurns(int part, int prog, int expected)
            => Assert.That(SongOrchestrator.AdoptedMeasures(part, prog), Is.EqualTo(expected));

        private static (long ticks, int onsets, int after) Render(bool adopt, int progMeasures)
        {
            var prog = Dbg1Fixtures.Progression("Len", (ScaleDegree.Tonic, ChordQuality.Dominant7));
            prog.Measures = progMeasures;
            prog.events[0].lengthSteps = 16 * progMeasures;
            var card = ScriptableObject.CreateInstance<BackingCardConfigSO>();
            card.adoptProgressionLength = adopt;
            card.progressionOverride = prog;
            card.chordExpression = ChordExpressionType.PerBeat;
            var part = Dbg1Fixtures.Part(Dbg1Fixtures.Track(TrackRole.Backing, Dbg1Fixtures.Instrument(), null, card));
            part.Measures = 8;
            var settings = Dbg1Fixtures.Settings();
            var orch = Dbg1Fixtures.Orchestrator(settings);
            var r = orch.GenerateSinglePart(part, part.Tracks.Select(t => t.Role).ToList(), 0, bpmOverride: 120, seedOverride: 5);
            int onsets = r.stemsByMusician.Values.First().GetNotes().Select(n => n.Time).Distinct().Count();
            return (r.partTicks, onsets, part.Measures);
        }

        [Test]
        public void TwelveBars_RenderWhole_AndTheHostLengthComesBack()
        {
            var off = Render(false, 12);
            var on = Render(true, 12);
            Assert.That(on.ticks, Is.EqualTo(off.ticks * 12 / 8));
            Assert.That(off.onsets, Is.EqualTo(32));
            Assert.That(on.onsets, Is.EqualTo(48));
            Assert.That(on.after, Is.EqualTo(8));
            Assert.That(Render(true, 4), Is.EqualTo(Render(false, 4)));
        }
    }
}
