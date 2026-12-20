#if UNITY_EDITOR || MGP_PURE_TESTS
// MGP-HARM-LEVEL-1 (V3) — the harmonic levels of a progression. Pure (no Unity API): the same file also runs
// outside Unity from Documentation~/research/2026-12-20-niveles-armonicos/paridad, next to the full parity
// with the workshop's golden files (oro-v4.json, oro-v5.json). The lines pinned here are copied from them.
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using A = MidiGenPlay.Composition.ProgressionLevelArranger;

namespace MidiGenPlay.Tests.Editor
{
    public class ProgressionLevelArrangerTests
    {
        static List<A.Chord> Prog(params (int pc, A.Q q, double dur)[] cs) => cs.Select(c => A.Chord.Of(c.pc, c.q, c.dur)).ToList();
        static readonly List<A.Chord> Axis = Prog((0, A.Q.Maj, 2), (7, A.Q.Maj, 2), (9, A.Q.Min, 2), (5, A.Q.Maj, 2));
        static readonly List<A.Chord> Fifties = Prog((0, A.Q.Maj, 2), (9, A.Q.Min, 2), (5, A.Q.Maj, 2), (7, A.Q.Maj, 2));

        static string Line(List<A.Chord> p, int level, int laps, int? seed = null, A.Mode mode = A.Mode.Ionian) =>
            A.Show(A.Arrange(p, mode, level, laps, 4, null, seed), mode);

        [Test]
        public void Level1_IsTheProgressionAsWritten() =>
            Assert.AreEqual("Imaj(2) Vmaj(2) vim(2) IVmaj(2) || Imaj(2) Vmaj(2) vim(2) IVmaj(2)", Line(Axis, 1, 2));

        [Test]
        public void Golden_Axis_Level2_SecondaryDominantOnLap2() =>
            Assert.AreEqual("Imaj7(2)* V7(2)* vim7(2)* IVmaj7(2)* || Imaj7(1.5)* II7(0.5)+[dominante secundaria: V7 de V7] V7(2)* vim7(2)* IVmaj7(2)*",
                Line(Axis, 2, 2));

        [Test]
        public void Golden_Fifties_Level2_Sus4OnTheDominant() =>
            Assert.AreEqual("Imaj7(2)* vim7(2)* IVmaj7(2)* V7(2)* || Imaj7(2)* vim7(2)* IVmaj7(2)* V7sus4(0.5)+*[sus4 que se resuelve en V7] V7(1.5)*",
                Line(Fifties, 2, 2));

        [Test]
        public void Golden_Fifties_Level3_IiVAndBorrowedIv() =>
            Assert.AreEqual("Imaj9(2)* vim9(2)* IVmaj9(2)* V9(2)* || Imaj9(1)* viiø7(0.5)+[ii–V hacia vim9] III7(0.5)+[dominante secundaria: V7 de vim9] vim9(2)* " +
                            "IVmaj9(1.5)* ivm6(0.5)+[iv menor prestado (iv6) después del IV] V9(2)*", Line(Fifties, 3, 2));

        [Test]
        public void Golden_Axis_Level3_Seed42() =>
            Assert.AreEqual("Imaj9(2)* V9(2)* vim9(2)* IVmaj9(2)* || Imaj9(1)* vim7(0.5)+[ii–V hacia V9] II7(0.5)+[dominante secundaria: V7 de V9] V9(2)* vim9(2)* " +
                            "IVmaj9(1.5)* bvdim7(0.5)+[disminuido de vecino entre el IV y el I]", Line(Axis, 3, 2, 42));

        // v6 (heard in the game, 2026-12-20): nothing new inside the Andalusian descent; the sus4 on its V7 stays
        static readonly List<A.Chord> Andalusian = Prog((0, A.Q.Min, 2), (10, A.Q.Maj, 2), (8, A.Q.Maj, 2), (7, A.Q.Dom7, 2));

        [Test]
        public void Golden_Andalusian_Level3_KeepsTheDescent() =>
            Assert.AreEqual("im9(2)* VII9(2)* VI9(2)* V7(2) || im9(2)* VII9(2)* VI9(2)* V7sus4(0.5)+[sus4 que se resuelve en V7] V7(1.5)",
                Line(Andalusian, 3, 2, null, A.Mode.Aeolian));

        [Test]
        public void Andalusian_NoSeedPutsAChordInsideTheDescent()
        {
            for (int it = 1; it <= A.MaxIntensity; it++) for (int seed = 0; seed < 200; seed++)
            {
                var k = A.KnobsForIntensity(it, null, null, out int level);
                foreach (var lap in A.Arrange(Andalusian, A.Mode.Aeolian, level, 3, 4, k, seed))
                    CollectionAssert.AreEqual(new[] { 0, 10, 8, 7 }, lap.Select(c => c.pc).Distinct().ToArray(), "intensity " + it + " seed " + seed);
            }
        }

        [Test]
        public void Legacy_Level3_StillOrnamentsTheDescent() =>
            StringAssert.Contains("III7(0.5)+", A.Show(A.Arrange(Andalusian, A.Mode.Aeolian, 3, 2, 4, A.Legacy(3)), A.Mode.Aeolian));

        // random progressions on a half-bar grid, in every mode
        static IEnumerable<(List<A.Chord> p, A.Mode mode)> Random(int count)
        {
            var rnd = new Random(20261220);
            A.Q[] qs = { A.Q.Maj, A.Q.Min, A.Q.Maj, A.Q.Min, A.Q.Dom7, A.Q.Dim, A.Q.Maj7, A.Q.M7, A.Q.Sus4, A.Q.M11 };
            double[] durs = { 0.5, 1, 1, 2, 2, 1.5 };
            for (int t = 0; t < count; t++)
            {
                var mode = (A.Mode)(t % 7); var st = A.StepsOf(mode); var p = new List<A.Chord>();
                int n = 1 + rnd.Next(6);
                for (int i = 0; i < n; i++)
                {
                    if (rnd.Next(12) == 0) { p.Add(A.Chord.Rest(durs[rnd.Next(durs.Length)])); continue; }
                    int pc = st[rnd.Next(7)] + (rnd.Next(8) == 0 ? (rnd.Next(2) == 0 ? 1 : -1) : 0);
                    p.Add(A.Chord.Of(pc, qs[rnd.Next(qs.Length)], durs[rnd.Next(durs.Length)]));
                }
                yield return (p, mode);
            }
        }

        [Test]
        public void EveryLevel_KeepsTheWrittenChords_TheirOrder_AndTheLength()
        {
            foreach (var (p, mode) in Random(1500))
                for (int it = 0; it <= A.MaxIntensity; it++) foreach (int? seed in new int?[] { null, 3, 99 })
                {
                    var k = A.KnobsForIntensity(it, null, null, out int level);
                    var laps = A.Arrange(p, mode, level, 3, 4, k, seed);
                    Assert.AreEqual(3, laps.Count);
                    double len = p.Sum(c => c.dur);
                    foreach (var lap in laps)
                    {
                        Assert.AreEqual(len, lap.Sum(c => c.dur), 1e-9, "lap length");
                        Assert.IsTrue(lap.All(c => c.dur > 1e-9), "no empty chords");
                        // the written chords, in order, with their root (an ornament never replaces one)
                        var kept = lap.Where(c => c.rest || c.orig).GroupBy(c => c.src).Select(g => g.First()).ToList();
                        Assert.AreEqual(p.Count, kept.Count, "written chords kept");
                        for (int i = 0; i < p.Count; i++)
                        {
                            Assert.AreEqual(p[i].rest, kept[i].rest);
                            if (!p[i].rest) Assert.AreEqual(A.Mod12(p[i].pc), kept[i].pc, "root");
                        }
                        // every written chord still starts where it did (ornaments take the second part)…
                        double t = 0, t0 = 0; int next = 0;
                        foreach (var c in lap)
                        {
                            bool sus = c.add && c.q == A.Q.Dom7Sus4 && c.orig;   // …except the sus4, which takes the first part of its own chord
                            if ((c.rest || c.orig) && c.src == next && !(c.add && !sus)) { Assert.AreEqual(t0, t, 1e-9, "start of chord " + next); t0 += p[next].dur; next++; }
                            t += c.dur;
                        }
                    }
                    if (it <= 3) CollectionAssert.AreEqual(p.Select(c => c.dur), laps[0].Select(c => c.dur), "lap 1 as written up to intensity 3");
                }
        }

        [Test]
        public void SameSeed_SameArrangement_AndSeedsDiffer()
        {
            int differ = 0, total = 0;
            foreach (var (p, mode) in Random(300))
            {
                string a = A.Show(A.Arrange(p, mode, 3, 4, 4, null, 7), mode);
                Assert.AreEqual(a, A.Show(A.Arrange(p, mode, 3, 4, 4, null, 7), mode));
                total++; if (a != A.Show(A.Arrange(p, mode, 3, 4, 4, null, 8), mode)) differ++;
            }
            Assert.Greater(differ, total / 10, "a different seed changes a fair share of the progressions");
        }

        [Test]
        public void LapOffset_OneLapAtATime_EqualsTheLapsWrittenTogether()
        {
            foreach (var (p, mode) in Random(400))
                foreach (int level in new[] { 2, 3 }) foreach (int? seed in new int?[] { null, 11 })
                {
                    var all = A.Arrange(p, mode, level, 4, 4, null, seed);
                    for (int v = 0; v < 4; v++)
                    {
                        var one = A.Arrange(p, mode, level, 1, 4, null, seed, lapOffset: v, turnaround: v == 3);
                        Assert.AreEqual(A.Show(new List<List<A.Chord>> { all[v] }, mode), A.Show(one, mode), "lap " + v);
                    }
                }
        }

        [Test]
        public void IntensityLadder_PicksLevelAndKnobs()
        {
            Assert.IsNull(A.KnobsForIntensity(0, null, null, out int l0)); Assert.AreEqual(1, l0);
            var k1 = A.KnobsForIntensity(1, null, null, out int l1); Assert.AreEqual(2, l1); Assert.AreEqual(0, k1.presupuesto);
            var k4 = A.KnobsForIntensity(4, null, null, out int l4); Assert.AreEqual(3, l4); Assert.AreEqual(1, k4.desdeVuelta);
            var k6 = A.KnobsForIntensity(6, null, null, out _); Assert.AreEqual(8, k6.presupuesto); Assert.IsTrue(k6.preferirAcordeNuevo);
            var mine = A.Level2(); mine.presupuesto = 5;
            Assert.AreEqual(5, A.KnobsForIntensity(2, mine, null, out _).presupuesto, "the profile's knobs are used");
            Assert.AreEqual(5, mine.presupuesto); A.KnobsForIntensity(1, mine, null, out _); Assert.AreEqual(5, mine.presupuesto, "and never mutated");
        }

        // ---- the engine's grid

        static A.Ev E(int start, int len, int degree, A.Q q, int acc = 0) =>
            new A.Ev { startStep = start, lengthSteps = len, degree = degree, accidental = acc, quality = q, velocity = 90, isDiatonic = true };

        // I–V–vi–IV, two bars each, 4/4 at 4 steps per beat
        static readonly A.Ev[] AxisEv = { E(0, 32, 0, A.Q.Maj), E(32, 32, 4, A.Q.Maj), E(64, 32, 5, A.Q.Min), E(96, 32, 3, A.Q.Maj) };

        [Test]
        public void Events_Level2_TwoLaps_MatchTheGoldenLine()
        {
            var got = A.ArrangeEvents(AxisEv, 8, 16, 4, A.Mode.Ionian, 2, 2, null, null, out int measures);
            Assert.AreEqual(16, measures);
            var exp = new (int start, int len, int deg, int acc, A.Q q)[]
            {
                (0, 32, 0, 0, A.Q.Maj7), (32, 32, 4, 0, A.Q.Dom7), (64, 32, 5, 0, A.Q.M7), (96, 32, 3, 0, A.Q.Maj7),
                (128, 24, 0, 0, A.Q.Maj7), (152, 8, 1, 0, A.Q.Dom7), (160, 32, 4, 0, A.Q.Dom7), (192, 32, 5, 0, A.Q.M7), (224, 32, 3, 0, A.Q.Maj7),
            };
            CollectionAssert.AreEqual(exp, got.Select(e => (e.startStep, e.lengthSteps, e.degree, e.accidental, e.quality)));
            Assert.IsTrue(got.All(e => e.velocity == 90));
            Assert.IsFalse(got[5].isDiatonic, "II7 (D7 in C) is borrowed"); Assert.IsTrue(got[5].added);
            Assert.IsTrue(got[1].isDiatonic, "V7 is in the scale");
        }

        [Test]
        public void Events_NothingToDo_ReturnsNull()
        {
            Assert.IsNull(A.ArrangeEvents(AxisEv, 8, 16, 4, A.Mode.Ionian, 1, 2, null, null, out _), "level 1");
            Assert.IsNull(A.ArrangeEvents(new A.Ev[0], 8, 16, 4, A.Mode.Ionian, 2, 2, null, null, out _), "no events");
            Assert.IsNull(A.ArrangeEvents(AxisEv, 8, 20, 5, A.Mode.Ionian, 2, 2, null, null, out _), "5/4");
            Assert.IsNull(A.ArrangeEvents(AxisEv, 8, 28, 7, A.Mode.Ionian, 2, 2, null, null, out _), "7/8");
        }

        [Test]
        public void Events_FillThePart_WithoutGapsOrOverlaps_InEveryMode()
        {
            var rnd = new Random(5);
            for (int t = 0; t < 600; t++)
            {
                var mode = (A.Mode)(t % 7); bool three = t % 5 == 0; int beats = three ? 3 : 4, spm = beats * 4, measures = 4;
                var evs = new List<A.Ev>(); int at = 0, total = measures * spm, unit = three ? spm : spm / 2;
                while (at < total)
                {
                    int len = Math.Min(total - at, unit * (1 + rnd.Next(3)));
                    evs.Add(E(at, len, rnd.Next(7), rnd.Next(2) == 0 ? A.Q.Maj : A.Q.Min, rnd.Next(9) == 0 ? -1 : 0)); at += len;
                }
                for (int it = 1; it <= A.MaxIntensity; it++)
                {
                    var k = A.KnobsForIntensity(it, null, null, out int level);
                    var got = A.ArrangeEvents(evs, measures, spm, beats, mode, level, 3, k, t, out int outMeasures);
                    Assert.AreEqual(measures * 3, outMeasures);
                    int cursor = 0;
                    foreach (var e in got)
                    {
                        Assert.AreEqual(cursor, e.startStep, "contiguous"); Assert.Greater(e.lengthSteps, 0); cursor += e.lengthSteps;
                        Assert.That(e.degree, Is.InRange(0, 6)); Assert.That(e.accidental, Is.InRange(-1, 1));
                    }
                    Assert.AreEqual(total * 3, cursor);
                }
            }
        }

        [Test]
        public void Events_KeepTheAuthoredSpellingOfUntouchedRoots()
        {
            // ♯IV written as a sharp fourth stays a sharp fourth (the workshop alone would respell it ♭V)
            var evs = new[] { E(0, 16, 0, A.Q.Maj), E(16, 16, 3, A.Q.Dim, 1), E(32, 16, 4, A.Q.Maj), E(48, 16, 0, A.Q.Maj) };
            var got = A.ArrangeEvents(evs, 4, 16, 4, A.Mode.Ionian, 2, 1, null, null, out _);
            Assert.AreEqual((3, 1), (got[1].degree, got[1].accidental));
        }
    }
}
#endif
