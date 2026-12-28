using System;
using System.Collections.Generic;
using System.Linq;
using MidiGenPlay.Composition;
using NUnit.Framework;
using C = MidiGenPlay.Composition.SoloCharacterPlanner.Character;

/// <summary>SOLO-3: what every soloist keeps, whatever the seed.</summary>
public class SoloCharacterPlannerTests
{
    private static readonly int[] Aeolian = { 0, 2, 3, 5, 7, 8, 10 };
    private static readonly int[] Roots = { 0, 5, 2, 6 };

    private static List<MelodyFigurePlanner.Note> Plan(C who, int seed, int bars) =>
        SoloCharacterPlanner.Plan(who, seed, bars, Aeolian, (b, t) => Roots[b % 4]);

    [Test]
    public void EverySoloist_IsDeterministic_InOrder_AndInsideTheSong([Values] C who, [Values(1, 2, 4, 8, 12)] int bars)
    {
        for (int seed = 1; seed <= 200; seed++)
        {
            var n = Plan(who, seed, bars);
            CollectionAssert.AreEqual(n, Plan(who, seed, bars));
            Assert.That(n, Is.Not.Empty);
            for (int i = 1; i < n.Count; i++) Assert.That(n[i - 1].beat + n[i - 1].dur, Is.LessThanOrEqualTo(n[i].beat + 1e-9), $"{who} {seed}");
            Assert.That(n.Last().beat + n.Last().dur, Is.LessThanOrEqualTo(bars * 4 + 1e-9));
        }
    }

    [Test]
    public void EverySoloist_GoesHigherInTheSecondHalf([Values] C who)
    {
        for (int seed = 1; seed <= 200; seed++)
        {
            var n = Plan(who, seed, 8);
            Assert.That(n.Where(x => x.bar >= 4).Max(x => x.degree), Is.GreaterThanOrEqualTo(n.Where(x => x.bar < 4).Max(x => x.degree)), $"{who} {seed}");
        }
    }

    [Test]
    public void EverySoloist_ChangesWithTheSeed([Values] C who) =>
        Assert.That(Enumerable.Range(1, 40).Select(s => string.Join(",", Plan(who, s, 8).Select(x => x.beat + ":" + x.degree))).Distinct().Count(), Is.GreaterThan(25));
}
