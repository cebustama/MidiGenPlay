#if UNITY_EDITOR
// MGP-BASS-JAZZ-1 — the jazz walking bass (ALWTTT MUSICA-1c, 2026-11-22).
// Pinned at the pure seam (JazzWalkPlanner.Plan). The composer wiring is a
// single opt-in branch inside the ImprovisedWalk path; with jazzWalk.enabled
// = false (the default) the existing WALK-2 suites are the byte-identity
// detectors, unmodified.
using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.MusicTheory;
using MidiGenPlay.Composition;
using NUnit.Framework;

namespace MidiGenPlay.Tests.Editor
{
    public class JazzWalkPlannerTests
    {
        static readonly NoteName[] CMaj = { NoteName.C, NoteName.E, NoteName.G };
        static readonly NoteName[] CScale =
            { NoteName.C, NoteName.D, NoteName.E, NoteName.F, NoteName.G, NoteName.A, NoteName.B };

        const int Ceiling = 60, Floor = 28, BandLow = 36, BandHigh = 59;

        static JazzWalkSettings Plain() => new JazzWalkSettings
        {
            enabled = true, passingTones = 0f, enclosures = 0f, fifthApproach = 0f,
            skips = 0f, jazzDynamics = false, contour = 0.6f,
            turnFill = JazzWalkSettings.TurnFill.Off, twoFeelBars = 0,
        };

        static IReadOnlyList<ChordArticulator.Hit> Quarters(double start, double len) =>
            ChordArticulator.PlanHits(ChordExpressionType.ArpeggioUp, ArpeggioRate.PerBeat,
                start, len, 4, 1, 90, default);

        static List<JazzWalkPlanner.PlannedNote> Plan(JazzWalkSettings s, double start, double len,
            NoteName next, int seed, bool approaches = true) =>
            JazzWalkPlanner.Plan(s, Quarters(start, len), CMaj, next, CScale,
                2, Ceiling, Floor, BandLow, BandHigh, 4, 4, seed, 0, approaches);

        static int Pc(int midi) => ((midi % 12) + 12) % 12;

        [Test]
        public void Default_IsOff()
        {
            Assert.That(new JazzWalkSettings().enabled, Is.False, "off by default: the plain walk stays byte-identical");
            Assert.That(new BasslineCardConfigSO().jazzWalk.enabled, Is.False);
        }

        [Test]
        public void SameArguments_SameLine()
        {
            var s = new JazzWalkSettings { enabled = true };
            var a = Plan(s, 12, 4, NoteName.F, 7);
            var b = Plan(s, 12, 4, NoteName.F, 7);
            Assert.That(a.Select(x => (x.Start, x.Dur, x.Pitch, x.Velocity)),
                        Is.EqualTo(b.Select(x => (x.Start, x.Dur, x.Pitch, x.Velocity))));
        }

        [Test]
        public void StrongBeats_ChordTones_WeakBeats_MayPass_LastHit_Approaches()
        {
            var s = Plain(); s.passingTones = 1f;
            for (int seed = 1; seed <= 60; seed++)
            {
                var line = Plan(s, 0, 4, NoteName.F, seed);
                Assert.That(line.Count, Is.EqualTo(4));
                Assert.That(Pc(line[0].Pitch), Is.EqualTo((int)NoteName.C), "root on 1");
                Assert.That(new[] { 0, 4, 7 }, Does.Contain(Pc(line[2].Pitch)), "chord tone on 3");
                int d = (Pc(line[3].Pitch) - (int)NoteName.F + 12) % 12;
                Assert.That(d == 1 || d == 2 || d == 10 || d == 11, $"approach into F (seed {seed})");
                foreach (var n in line) Assert.That(n.Pitch, Is.InRange(Floor, Ceiling));
            }
        }

        [Test]
        public void FifthApproach_LandsOnTheNextChordsFifth()
        {
            var s = Plain(); s.fifthApproach = 1f;
            var line = Plan(s, 0, 4, NoteName.F, 3);
            Assert.That(Pc(line[3].Pitch), Is.EqualTo((int)NoteName.C), "the 5th of F");
        }

        [Test]
        public void Enclosure_AboveThenBelowTheTarget()
        {
            var s = Plain(); s.enclosures = 1f;
            var line = Plan(s, 0, 4, NoteName.F, 5);
            Assert.That(Pc(line[2].Pitch), Is.EqualTo((int)NoteName.G), "the scale tone above F");
            Assert.That(Pc(line[3].Pitch), Is.EqualTo((int)NoteName.E));
        }

        [Test]
        public void TurnFill_Triplets_OnThePhrasesLastBar_RunIntoTheNextRoot()
        {
            var s = Plain(); s.turnFill = JazzWalkSettings.TurnFill.Triplets;
            var line = Plan(s, 12, 4, NoteName.F, 9);   // bar 3 = last of a 4-bar phrase
            Assert.That(line.Count, Is.EqualTo(2 + 6), "two walking quarters + six triplets");
            Assert.That(line[2].Start, Is.EqualTo(14.0).Within(1e-6));
            Assert.That(line[3].Start - line[2].Start, Is.EqualTo(1.0 / 3.0).Within(1e-6));
            Assert.That(Pc(line[7].Pitch), Is.EqualTo((int)NoteName.E).Or.EqualTo((int)NoteName.FSharp),
                "chromatic leading note into F");

            var notTurn = Plan(s, 8, 4, NoteName.F, 9);  // bar 2: no fill
            Assert.That(notTurn.Count, Is.EqualTo(4));
        }

        [Test]
        public void TurnFill_NeedsTheNextChord()
        {
            var s = Plain(); s.turnFill = JazzWalkSettings.TurnFill.Eighths;
            var line = Plan(s, 12, 4, NoteName.F, 9, approaches: false);
            Assert.That(line.Count, Is.EqualTo(4), "a segment that does not end the chord walks on");
        }

        [Test]
        public void TwoFeel_HalfNotes_InTheFirstBars()
        {
            var s = Plain(); s.twoFeelBars = 1;
            var first = Plan(s, 0, 4, NoteName.F, 2);
            Assert.That(first.Select(n => n.Start), Is.EqualTo(new[] { 0.0, 2.0 }));
            Assert.That(first[0].Dur, Is.EqualTo(2.0).Within(1e-3));
            var later = Plan(s, 4, 4, NoteName.F, 2);
            Assert.That(later.Count, Is.EqualTo(4), "four-feel after");
        }

        [Test]
        public void JazzDynamics_LiftOnTwoAndFour_Legato()
        {
            var s = Plain(); s.jazzDynamics = true;
            for (int seed = 1; seed <= 30; seed++)
            {
                var l = Plan(s, 0, 4, NoteName.F, seed);
                Assert.That(l[1].Velocity, Is.GreaterThan(l[0].Velocity));
                Assert.That(l[3].Velocity, Is.GreaterThan(l[2].Velocity));
                Assert.That(l[0].Dur, Is.GreaterThan(0.9).And.LessThan(1.0));
            }
        }

        [Test]
        public void RhythmSource_DefaultsToGrid()
        {
            Assert.That(new JazzWalkSettings().rhythmSource, Is.EqualTo(JazzWalkSettings.RhythmSource.Grid),
                "J10 is opt-in: pocket cards keep their selected note unless the card asks");
        }

        [Test]
        public void Eighths_RootFirst_ApproachLast_InTheBand()
        {
            var s = Plain(); s.passingTones = 0.65f;
            for (int seed = 1; seed <= 40; seed++)
            {
                var grid = ChordArticulator.PlanHits(ChordExpressionType.ArpeggioUp, ArpeggioRate.Eighth,
                    0, 4, 4, 1, 90, default);
                var line = JazzWalkPlanner.Plan(s, grid, CMaj, NoteName.F, CScale,
                    2, Ceiling, Floor, BandLow, BandHigh, 4, 4, seed, 0, true);
                Assert.That(line.Count, Is.EqualTo(8));
                Assert.That(Pc(line[0].Pitch), Is.EqualTo((int)NoteName.C));
                int d = (Pc(line[7].Pitch) - (int)NoteName.F + 12) % 12;
                Assert.That(d == 1 || d == 2 || d == 10 || d == 11, $"approach into F (seed {seed})");
                for (int i = 1; i < line.Count; i++)
                    Assert.That(line[i].Pitch, Is.Not.EqualTo(line[i - 1].Pitch), "a running line, no re-strikes");
            }
        }

        [Test]
        public void Skips_GhostedTripletPickups()
        {
            var s = Plain(); s.skips = 1f;
            var l = Plan(s, 0, 4, NoteName.F, 4);
            var ghosts = l.Where(n => n.Ghost).ToList();
            Assert.That(ghosts.Count, Is.EqualTo(3), "one before beats 2, 3 and 4");
            foreach (var g in ghosts)
            {
                Assert.That(g.Start % 1.0, Is.EqualTo(2.0 / 3.0).Within(1e-6));
                var main = l.First(n => !n.Ghost && n.Start > g.Start);
                Assert.That(g.Velocity, Is.LessThan(main.Velocity));
            }
            for (int i = 1; i < l.Count; i++)
                Assert.That(l[i - 1].Start + l[i - 1].Dur, Is.LessThanOrEqualTo(l[i].Start + 1e-6), "no overlaps");
        }
    }
}
#endif
