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

        // ---- JAZZ-ESTILOS-1b: the melody over a blues
        private static readonly int[] Mixolydian = { 0, 2, 4, 5, 7, 9, 10 };
        // bebop blues as (root degree, chord pitch classes from the tonic) per half bar, 12 bars
        private static readonly (int root, int[] pcs)[] Bebop = Half(
            "I I IV IV I I v I IV IV # # I I iii VI ii ii V V I VI ii V");

        private static (int, int[])[] Half(string s) => s.Split(' ').Select(x => x switch
        {
            "I" => (0, new[] { 0, 4, 7, 10 }), "IV" => (3, new[] { 5, 9, 0, 3 }), "v" => (4, new[] { 7, 10, 2, 5 }),
            "#" => (3, new[] { 6, 9, 0, 3 }), "iii" => (2, new[] { 4, 7, 11, 2 }), "VI" => (5, new[] { 9, 1, 4, 7 }),
            "ii" => (1, new[] { 2, 5, 9, 0 }), _ => (4, new[] { 7, 11, 2, 5 }),
        }).ToArray();

        private static System.Collections.Generic.List<MelodyFigurePlanner.Note> Sing(int seed, bool land, double call = 10) =>
            MelodyFigurePlanner.Plan(new MelodyFigurePlanner.Settings
            {
                form = MelodyFigurePlanner.Form.AAB, motifBars = 4, callBeats = call, landHome = land, climax = false,
                density = 0.5, syncopation = 0.45, rests = 0.2, swing = 1, holds = 0.25, slides = 0.4, blueNotes = 0.5, randomFigure = true,
            }, seed, 12, Mixolydian, (bar, beat) => Bebop[(int)(beat / 2)].root, (bar, beat) => Bebop[(int)(beat / 2)].pcs);

        private static int Pc(MelodyFigurePlanner.Note n) =>
            ((MelodyFigurePlanner.DegreeToMidi(Mixolydian, 0, n.degree) + n.alter) % 12 + 12) % 12;

        [Test]
        public void LandHome_EndsOnTheTonicOverTheLastI_AndLeavesTheTurnaround()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                var notes = Sing(seed, true);
                var last = notes[notes.Count - 1];
                Assert.That(Pc(last), Is.Zero, $"seed {seed}");
                Assert.That(last.beat, Is.InRange(40, 41.75), $"seed {seed}");                 // bar 11, over the I
                Assert.That(last.beat + last.dur, Is.LessThanOrEqualTo(42 + Tol), $"seed {seed}");
                var pen = notes[notes.Count - 2];
                Assert.That(pen.beat + pen.dur, Is.LessThanOrEqualTo(last.beat + Tol), $"seed {seed}");
                Assert.That(System.Math.Abs(pen.degree - last.degree), Is.EqualTo(1), $"seed {seed}");
            }
        }

        [Test]
        public void CallBeats_LeavesTheEndOfEachLineToTheBand()
        {
            for (int seed = 0; seed < 100; seed++)
                foreach (var n in Sing(seed, true).Where(n => n.beat < 32))
                    Assert.That(n.beat % 16, Is.LessThan(10), $"seed {seed}");
        }

        [Test]
        public void BlueSeventh_NeverTurnsTheMixolydianSeventhIntoASixth()
        {
            for (int seed = 0; seed < 200; seed++)
                foreach (var n in Sing(seed, true).Where(n => n.blue))
                    Assert.That(Pc(n), Is.EqualTo(3).Or.EqualTo(6), $"seed {seed}");
        }

        [Test]
        public void FitLength_OnlyTouchesTwelveAndTenBars()
        {
            System.Collections.Generic.List<MelodyFigurePlanner.Note> Go(bool fit, int bars, int seed) =>
                MelodyFigurePlanner.Plan(new MelodyFigurePlanner.Settings { fitLength = fit, rise = 7, swing = 1, blueNotes = 0.5 }, seed, bars,
                    Mixolydian, (bar, beat) => Bebop[(int)(beat / 2) % 24].root, (bar, beat) => Bebop[(int)(beat / 2) % 24].pcs);
            for (int seed = 0; seed < 50; seed++)
            {
                foreach (int bars in new[] { 4, 8, 16 }) Assert.That(Go(true, bars, seed), Is.EqualTo(Go(false, bars, seed)), $"{bars} bars");
                var twelve = Go(true, 12, seed);
                Assert.That(Pc(twelve[twelve.Count - 1]), Is.Zero);
                Assert.That(twelve[twelve.Count - 1].beat, Is.LessThan(42));
            }
            Assert.That(MelodyFigurePlanner.Refits(new MelodyFigurePlanner.Settings { fitLength = true }, 10), Is.True);
            Assert.That(MelodyFigurePlanner.Refits(new MelodyFigurePlanner.Settings(), 12), Is.False);
        }

        [Test]
        public void StepPattern_EntersTheRollOnlyWhenTheCardListsIt()
        {
            ChordExpressionWeight W(ChordExpressionType f, float w) => new ChordExpressionWeight { figure = f, weight = w };
            var listed = RandomArticulationRoller.BuildWeightTable(new[] { W(ChordExpressionType.Staccato, 3), W(ChordExpressionType.StepPattern, 1) });
            Assert.That(listed.figures, Is.EqualTo(new[] { ChordExpressionType.Staccato, ChordExpressionType.StepPattern }));
            Assert.That(listed.cumulative, Is.EqualTo(new[] { 3.0, 4.0 }));
            Assert.That(RandomArticulationRoller.BuildWeightTable(null).figures, Has.No.Member(ChordExpressionType.StepPattern));
            Assert.That(RandomArticulationRoller.BuildWeightTable(new[] { W(ChordExpressionType.PowerChord, 1) }).usedFallback, Is.True);
        }

        [Test]
        public void CompsInTriplets_FollowsTheRolledFigure()
        {
            var card = ScriptableObject.CreateInstance<BackingCardConfigSO>();
            card.chordExpression = ChordExpressionType.Random;
            card.randomRerollChance = 0f;
            card.randomFigureWeights.Add(new ChordExpressionWeight { figure = ChordExpressionType.Staccato, weight = 3 });
            card.randomFigureWeights.Add(new ChordExpressionWeight { figure = ChordExpressionType.StepPattern, weight = 1 });
            card.stepPatterns.Add(new ChordStepPatternEntry { steps = Charleston });
            int yes = Enumerable.Range(0, 2000).Count(s => ChordTrackComposer.CompsInTriplets(card,
                SongOrchestrator.ResolveTrackSeedPart(s, 0, TrackRole.Backing, "bob"), MidiGenPlay.MusicTheory.MusicTheory.TimeSignature.FourFour));
            Assert.That(yes, Is.InRange(400, 600));
            card.randomRerollChance = 1f;
            Assert.That(ChordTrackComposer.CompsInTriplets(card, 1, MidiGenPlay.MusicTheory.MusicTheory.TimeSignature.FourFour), Is.False);
        }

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

        // MGP-MODE-PIN-1: the notes that sound, from the root, with a card that adopts the progression's own mode.
        private static (int[] pcs, Tonality after) ModeRender(Tonality mode, bool pinned)
        {
            var prog = Dbg1Fixtures.Progression("Mode", (ScaleDegree.Tonic, ChordQuality.Major7));
            prog.tonalities = new System.Collections.Generic.List<Tonality> { Tonality.Ionian };
            var card = ScriptableObject.CreateInstance<BackingCardConfigSO>();
            card.adoptProgressionTonality = true;
            card.progressionOverride = prog;
            card.chordExpression = ChordExpressionType.PerBeat;
            var part = Dbg1Fixtures.Part(Dbg1Fixtures.Track(TrackRole.Backing, Dbg1Fixtures.Instrument(), null, card));
            part.Tonality = mode;
            part.TonalityPinned = pinned;
            int root = (int)part.RootNote;
            var r = Dbg1Fixtures.Orchestrator(Dbg1Fixtures.Settings())
                .GenerateSinglePart(part, part.Tracks.Select(t => t.Role).ToList(), 0, bpmOverride: 120, seedOverride: 5);
            var pcs = r.stemsByMusician.Values.First().GetNotes()
                .Select(n => ((int)n.NoteNumber - root + 120) % 12).Distinct().OrderBy(x => x).ToArray();
            return (pcs, part.Tonality);
        }

        [Test]
        public void PinnedMode_ReallySoundsInTheOtherMode_EvenWhenTheCardAdoptsItsOwn()
        {
            var adopted = ModeRender(Tonality.Dorian, false);
            Assert.That(adopted.pcs, Is.EqualTo(new[] { 0, 4, 7, 11 }), "without the pin the card's mode wins");
            Assert.That(adopted.after, Is.EqualTo(Tonality.Ionian));
            var pinned = ModeRender(Tonality.Dorian, true);
            Assert.That(pinned.pcs, Is.EqualTo(new[] { 0, 3, 7, 10 }));
            Assert.That(pinned.after, Is.EqualTo(Tonality.Dorian));
            Assert.That(ModeRender(Tonality.Ionian, true).pcs, Is.EqualTo(adopted.pcs));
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
