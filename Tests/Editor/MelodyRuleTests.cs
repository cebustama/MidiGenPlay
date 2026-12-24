#if UNITY_EDITOR || MGP_PURE_TESTS
// MGP-MEL-RULE-1 (CANTO-1) — the mathematical singing. Pure (no Unity API): the same file also runs outside
// Unity from Documentation~/research/2026-12-24-canto-motor/paridad.
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;

namespace MidiGenPlay.Tests.Editor
{
    public class MelodyRuleTests
    {
        static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
        const double Tol = 1e-6;

        static P.Settings Rule(int step = 2, bool turn = true, int burst = 0) =>
            new P.Settings { figure = P.Figure.Rule, ruleStep = step, ruleTurn = turn, ruleBurst = burst };

        static List<P.Note> Plan(P.Settings s, int bars = 8, int seed = 7) => P.Plan(s, seed, bars, Major, (bar, beat) => 0);

        static int[] Bar(List<P.Note> ns, int bar) => ns.Where(n => n.bar == bar).Select(n => n.degree).ToArray();

        [Test]
        public void EveryPhrase_StopsAndBreathes_WhateverTheSpeed()
        {
            foreach (int step in new[] { 2, 3 })
                foreach (int burst in new[] { 0, 2, 3, 4 })
                    foreach (int bars in new[] { 1, 2, 3, 4, 5, 6, 8, 9, 10, 12, 16 })
                    {
                        string id = $"step {step} burst {burst} bars {bars}";
                        var ns = Plan(Rule(step, true, burst), bars);
                        for (int i = 1; i < ns.Count; i++)
                            Assert.That(ns[i].beat, Is.GreaterThanOrEqualTo(ns[i - 1].beat + ns[i - 1].dur - Tol), $"{id} note {i}");
                        foreach (var e in ns.Where(n => n.phraseEnd))
                            Assert.That(ns.Any(n => n.beat > e.beat + Tol && n.beat < (e.bar + 1) * 4 - Tol), Is.False, $"{id}: rests after {e.beat}");
                        int sinceStop = 0;
                        for (int b = 0; b < bars; b++)
                        {
                            sinceStop = ns.Any(n => n.phraseEnd && n.bar == b) ? 0 : sinceStop + 1;
                            Assert.That(sinceStop, Is.LessThanOrEqualTo(4), $"{id}: no drilling at bar {b}");
                        }
                        Assert.That(ns.Last().phraseEnd && ns.Last().degree == 0 && ns.Last().bar == bars - 1, id);
                        Assert.That(ns.All(n => n.degree >= 0 && n.degree <= 7), $"{id}: one octave");
                    }
        }

        [Test]
        public void TheSecondPhrase_IsTheFirstUpsideDown_AndComesBack()
        {
            foreach (int step in new[] { 2, 3 })
            {
                var ns = Plan(Rule(step));
                for (int b = 0; b < 2; b++)
                    Assert.That(Bar(ns, b + 4), Is.EqualTo(Bar(ns, b).Select(g => 7 - g)), $"step {step} bar {b}");
                Assert.That(Bar(ns, 6), Is.EqualTo(Bar(ns, 2)), "back before the stop");
                Assert.That(Bar(ns, 3), Is.EqualTo(new[] { 4 })); Assert.That(Bar(ns, 7), Is.EqualTo(new[] { 0 }));
            }
            var four = Plan(Rule(), 4); var straight = Plan(Rule(2, false), 4);
            Assert.That(Bar(four, 2), Is.EqualTo(Bar(straight, 2).Select(g => 7 - g)), "one phrase alone also turns");
        }

        [Test]
        public void Bursts_OnlyInTheBarBeforeTheStop_AndTheAnswerIsTheFastest()
        {
            foreach (var (burst, question, answer) in new[] { (2, 2, 2), (3, 2, 3), (4, 3, 4) })
            {
                var ns = Plan(Rule(2, true, burst));
                foreach (int b in new[] { 0, 1, 4, 5 }) Assert.That(Bar(ns, b).Length, Is.EqualTo(5), $"burst {burst} bar {b}");
                Assert.That(Bar(ns, 2).Length, Is.EqualTo(5 * question)); Assert.That(Bar(ns, 6).Length, Is.EqualTo(5 * answer));
            }
        }

        [Test]
        public void NoDraws_ExceptWhenTheSeedPicksTheJump()
        {
            var a = Plan(Rule(2, true, 3), 8, 1).Select(n => (n.beat, n.degree, n.velocity)).ToList();
            Assert.That(Plan(Rule(2, true, 3), 8, 99).Select(n => (n.beat, n.degree, n.velocity)), Is.EqualTo(a));
            var jumps = Enumerable.Range(1, 40).Select(sd => Plan(Rule(0), 8, sd)[1].degree).Distinct().OrderBy(x => x);
            Assert.That(jumps, Is.EqualTo(new[] { 2, 3 }));
            Assert.That((int)P.Figure.Rule, Is.EqualTo(8), "appended: the serialized figures keep their numbers");
            var off = new P.Settings();
            Assert.That(off.figure != P.Figure.Rule && off.ruleBurst == 0);
        }

        [Test]
        public void TheStops_AreTonesOfTheirChord()
        {
            int[][] chords = { new[] { 0, 4, 7 }, new[] { 9, 0, 4 }, new[] { 5, 9, 0 }, new[] { 7, 11, 2 } };
            int[] roots = { 0, 5, 3, 4 };
            var ns = P.Plan(Rule(3, true, 3), 7, 8, Major, (bar, beat) => roots[bar % 4], (bar, beat) => chords[bar % 4]);
            foreach (var e in ns.Where(n => n.phraseEnd))
                Assert.That(chords[e.bar % 4], Does.Contain((((P.DegreeToMidi(Major, 0, e.degree) + e.alter) % 12) + 12) % 12), $"beat {e.beat}");
        }
    }
}
#endif
