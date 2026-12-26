#if UNITY_EDITOR || MGP_PURE_TESTS
// MGP-MEL-RUNS-1 (SCAT-1) — runs by step into the phrase ends. Pure (no Unity API): the same file also runs
// outside Unity from Documentation~/research/2026-12-23-scat-pruebas/paridad.
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;

namespace MidiGenPlay.Tests.Editor
{
    public class MelodyRunsTests
    {
        static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 }, Minor = { 0, 2, 3, 5, 7, 8, 10 };
        static readonly int[] Prog = { 1, 4, 0, 5 };
        const double Tol = 1e-6;

        static P.Settings Scat() => new P.Settings
        {
            figure = P.Figure.ZigZag, density = 0.55, syncopation = 0.5, rests = 0.25, swing = 1, blueNotes = 0.15,
            form = P.Form.QuestionAnswer, fitLength = true, runs = 1,
        };

        static List<P.Note> Run(P.Settings s, int seed, int[] scale, int bars = 8) =>
            P.Plan(s.Clone(), seed, bars, scale, (bar, beat) => Prog[(int)Math.Floor(beat / 4 + 1e-9) % 4],
                (bar, beat) => new[] { 0, 2, 4 }.Select(k => ((P.DegreeToMidi(scale, 0, Prog[(int)Math.Floor(beat / 4 + 1e-9) % 4] + k) % 12) + 12) % 12).ToArray());

        static IEnumerable<(P.Settings s, int seed, int[] scale)> Sweep()
        {
            foreach (var scale in new[] { Major, Minor })
                foreach (P.RunGrid grid in Enum.GetValues(typeof(P.RunGrid)))
                    foreach (P.RunShape shape in Enum.GetValues(typeof(P.RunShape)))
                        for (int seed = 1; seed <= 25; seed++)
                        { var s = Scat(); s.runGrid = grid; s.runShape = shape; yield return (s, seed, scale); }
        }

        static int LongestShortRow(List<P.Note> ns)
        {
            int best = 1, r = 1;
            for (int i = 1; i < ns.Count; i++) { r = ns[i].beat - ns[i - 1].beat <= 0.7 ? r + 1 : 1; best = Math.Max(best, r); }
            return best;
        }

        [Test]
        public void Runs_AreHeard_AndWithoutThemThereAreNone()
        {
            foreach (var (s, seed, scale) in Sweep())
            {
                Assert.That(LongestShortRow(Run(s, seed, scale)), Is.GreaterThanOrEqualTo(5), $"{s.runGrid} {s.runShape} {seed}");
                var off = s.Clone(); off.runs = 0;
                Assert.That(LongestShortRow(Run(off, seed, scale)), Is.LessThan(5), $"off {seed}");
            }
        }

        [Test]
        public void Runs_KeepThePhraseEnds_AndNeverOverlapInside()
        {
            foreach (var (s, seed, scale) in Sweep())
            {
                var off = s.Clone(); off.runs = 0;
                var a = Run(off, seed, scale).Where(n => n.phraseEnd).Select(n => (n.beat, n.degree, n.alter, n.dur));
                var on = Run(s, seed, scale);
                Assert.That(on.Where(n => n.phraseEnd).Select(n => (n.beat, n.degree, n.alter, n.dur)), Is.EqualTo(a), $"{s.runGrid} {s.runShape} {seed}");
                for (int i = 1; i < on.Count; i++)
                {
                    Assert.That(on[i].beat, Is.GreaterThan(on[i - 1].beat), $"seed {seed} note {i}");
                    Assert.That(on[i - 1].dur, Is.GreaterThan(0), $"seed {seed} note {i}");
                }
                foreach (var e in on.Where(n => n.phraseEnd))
                {
                    var prev = on.Last(n => n.beat < e.beat - Tol);
                    Assert.That(Math.Abs(prev.degree - e.degree), Is.EqualTo(1), $"seed {seed}: the run lands by step");
                    Assert.That(prev.beat + prev.dur, Is.LessThanOrEqualTo(e.beat + Tol), $"seed {seed}");
                }
            }
        }

        [Test]
        public void Approach_ComesInBySemitone()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var s = Scat(); s.runApproach = true;
                var ns = Run(s, seed, Major);
                foreach (var e in ns.Where(n => n.phraseEnd))
                {
                    var prev = ns.Last(n => n.beat < e.beat - Tol);
                    int gap = P.DegreeToMidi(Major, 0, e.degree) + e.alter - P.DegreeToMidi(Major, 0, prev.degree) - prev.alter;
                    Assert.That(Math.Abs(gap), Is.EqualTo(1), $"seed {seed}");
                }
            }
        }

        [Test]
        public void Chance_IsReproducible_AndEveryTwoKeepsTheQuestions()
        {
            int with = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                var s = Scat(); s.runs = 0.5;
                var a = Run(s, seed, Major);
                Assert.That(Run(s, seed, Major).Select(n => (n.beat, n.degree, n.velocity)), Is.EqualTo(a.Select(n => (n.beat, n.degree, n.velocity))));
                if (LongestShortRow(a) >= 5) with++;
                var answers = Scat(); answers.runEvery = 2; var off = Scat(); off.runs = 0;
                Assert.That(Run(answers, seed, Major).Where(n => n.beat < 4).Select(n => (n.beat, n.degree)),
                    Is.EqualTo(Run(off, seed, Major).Where(n => n.beat < 4).Select(n => (n.beat, n.degree))), $"seed {seed}: the question stays");
            }
            Assert.That(with, Is.InRange(150, 200));   // 4 phrase ends at 50 % each
        }

        // MGP-MEL-RUNS-2 (UN-LOOP-1)
        static P.Settings Mix() { var s = Scat(); s.runMix = true; s.runGrid = P.RunGrid.Any; return s; }

        [Test]
        public void Mix_ChangesPlaceAndNumberOfNotes()
        {
            var counts = new HashSet<int>(); var rhythms = new HashSet<string>(); var starts = new HashSet<double>();
            for (int seed = 1; seed <= 60; seed++)
            {
                var ns = Run(Mix(), seed, Major);
                Assert.That(LongestShortRow(ns), Is.GreaterThanOrEqualTo(4), $"seed {seed}: at least one run");
                counts.Add(ns.Count); rhythms.Add(string.Join(" ", ns.Select(n => n.beat.ToString("0.##"))));
                for (int i = 0, r = 1; i + 1 < ns.Count; i++)
                    if (ns[i + 1].beat - ns[i].beat <= 0.7) { if (++r == 4) starts.Add(Math.Floor(ns[i - 2].beat) % 8); } else r = 1;
            }
            Assert.That(counts.Count, Is.GreaterThanOrEqualTo(15));
            Assert.That(rhythms.Count, Is.GreaterThanOrEqualTo(58));
            Assert.That(starts.Count, Is.GreaterThanOrEqualTo(5), "runs start on many beats of the two bars");
        }

        [Test]
        public void Mix_IsReproducible_InRegister_AndNeverOverlaps()
        {
            foreach (var scale in new[] { Major, Minor })
                foreach (int bars in new[] { 1, 2, 4, 8, 10, 12, 16 })
                    for (int seed = 1; seed <= 150; seed++)
                    {
                        var ns = Run(Mix(), seed, scale, bars);
                        Assert.That(Run(Mix(), seed, scale, bars).Select(n => (n.beat, n.dur, n.degree, n.alter, n.velocity)), Is.EqualTo(ns.Select(n => (n.beat, n.dur, n.degree, n.alter, n.velocity))));
                        for (int i = 0; i < ns.Count; i++)
                        {
                            Assert.That(ns[i].dur, Is.GreaterThan(0), $"{bars} {seed} {i}");
                            Assert.That(ns[i].beat, Is.InRange(-Tol, bars * 4 - Tol), $"{bars} {seed} {i}");
                            if (i > 0) Assert.That(ns[i].beat, Is.GreaterThan(ns[i - 1].beat), $"{bars} {seed} {i}");
                        }
                    }
        }

        // MGP-MEL-HEAT-1 (UN-LOOP-1)
        static P.Settings Hot(int heat, bool sixteenths = true) { var s = Mix(); s.heat = heat; s.heatSixteenths = sixteenths; return s; }
        static bool HasSixteenths(List<P.Note> ns) => Enumerable.Range(0, Math.Max(0, ns.Count - 3)).Any(i => Enumerable.Range(0, 3).All(k => Math.Abs(ns[i + k + 1].beat - ns[i + k].beat - 0.25) < Tol));

        [Test]
        public void Heat_EachStepHasMoreNotes_AndTheLastOnesAreFaster()
        {
            var notes = new double[4]; var fast = new int[4];
            for (int heat = 0; heat <= 3; heat++)
                for (int seed = 1; seed <= 300; seed++)
                {
                    var ns = Run(Hot(heat), seed, Major);
                    notes[heat] += ns.Count / 300.0;
                    if (HasSixteenths(ns)) fast[heat]++;
                }
            TestContext.Progress.WriteLine($"notes by heat: {string.Join(" / ", notes.Select(x => x.ToString("0.0")))} · with sixteenths: {string.Join(" / ", fast)} of 300");
            for (int h = 1; h <= 3; h++) Assert.That(notes[h], Is.GreaterThan(notes[h - 1] * 1.05), $"heat {h}");
            Assert.That(fast[2], Is.GreaterThan(fast[1] + 200));
        }

        [Test]
        public void Heat_IsReproducible_InRegister_NeverOverlaps_AndSlowGridWhenAsked()
        {
            foreach (var scale in new[] { Major, Minor })
                foreach (int bars in new[] { 1, 2, 4, 8, 10, 12, 16 })
                    for (int heat = 1; heat <= 4; heat++)
                        for (int seed = 1; seed <= 60; seed++)
                        {
                            var ns = Run(Hot(heat, false), seed, scale, bars); var again = Run(Hot(heat, false), seed, scale, bars);
                            Assert.That(again.Select(n => (n.beat, n.dur, n.degree, n.alter)), Is.EqualTo(ns.Select(n => (n.beat, n.dur, n.degree, n.alter))));
                            foreach (var line in new[] { ns, Run(Hot(heat), seed, scale, bars) })
                                for (int i = 0; i < line.Count; i++)
                                {
                                    Assert.That(line[i].dur, Is.GreaterThan(0), $"{bars} {heat} {seed} {i}");
                                    Assert.That(line[i].beat, Is.InRange(-Tol, bars * 4 - Tol), $"{bars} {heat} {seed} {i}");
                                    Assert.That(line[i].degree, Is.InRange(-9, 18), $"{bars} {heat} {seed} {i}");
                                    if (i > 0) Assert.That(line[i].beat, Is.GreaterThan(line[i - 1].beat), $"{bars} {heat} {seed} {i}");
                                }
                        }
        }

        [Test]
        public void Heat_WithoutRunMix_ChangesNothing_AndARuleBurstsFaster()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var cold = Scat(); cold.runs = 0; var hot = cold.Clone(); hot.heat = 3;
                Assert.That(Run(hot, seed, Major).Select(n => (n.beat, n.degree)), Is.EqualTo(Run(cold, seed, Major).Select(n => (n.beat, n.degree))));
                var rule = new P.Settings { figure = P.Figure.Rule, ruleBurst = 3 }; var hotRule = rule.Clone(); hotRule.heat = 1;
                Assert.That(Run(hotRule, seed, Major).Count, Is.GreaterThan(Run(rule, seed, Major).Count));
            }
        }

        [Test]
        public void OtherLengths_FiguresAndRiff_DoNotBreak()
        {
            foreach (int bars in new[] { 1, 2, 4, 10, 12, 16 })
                foreach (P.Figure f in Enum.GetValues(typeof(P.Figure)))
                    foreach (P.Form form in Enum.GetValues(typeof(P.Form)))
                        for (int seed = 1; seed <= 6; seed++)
                        {
                            var s = Scat(); s.figure = f; s.form = form;
                            var ns = Run(s, seed, Major, bars);
                            Assert.That(ns.All(n => n.beat >= -Tol && n.beat < bars * 4 && n.dur > 0 && n.velocity >= 1 && n.velocity <= 127), $"{bars} {f} {form} {seed}");
                            if (f != P.Figure.Riff && f != P.Figure.Rule) continue;
                            var off = s.Clone(); off.runs = 0;
                            Assert.That(ns.Select(n => (n.beat, n.degree)), Is.EqualTo(Run(off, seed, Major, bars).Select(n => (n.beat, n.degree))));
                        }
        }
    }
}
#endif
