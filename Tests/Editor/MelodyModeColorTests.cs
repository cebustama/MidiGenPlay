#if UNITY_EDITOR || MGP_PURE_TESTS
// MGP-MEL-MODO-1 — the melody shows the interval that tells the mode. Pure (no Unity API): the same
// file also runs outside Unity from Documentation~/research/2026-12-18-mel-modo-pruebas/paridad.
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;

namespace MidiGenPlay.Tests.Editor
{
    public class MelodyModeColorTests
    {
        // scale, the mode's note, its neighbour (pitch classes from the tonic), a modal progression
        static readonly (string name, int[] scale, int note, int side, int[] prog)[] Modes =
        {
            ("dorian", new[] { 0, 2, 3, 5, 7, 9, 10 }, 9, 7, new[] { 0, 0, 3, 3, 0, 0, 1, 3 }),
            ("phrygian", new[] { 0, 1, 3, 5, 7, 8, 10 }, 1, 0, new[] { 0, 0, 1, 1, 3, 2, 1, 1 }),
            ("lydian", new[] { 0, 2, 4, 6, 7, 9, 11 }, 6, 7, new[] { 0, 0, 1, 1, 6, 6, 1, 1 }),
            ("mixolydian", new[] { 0, 2, 4, 5, 7, 9, 10 }, 10, 0, new[] { 0, 0, 6, 3, 4, 3, 6, 6 }),
        };
        static readonly int[] Vamp = { 0 };
        static readonly P.Figure[] Melodic = Enum.GetValues(typeof(P.Figure)).Cast<P.Figure>().Where(f => f != P.Figure.Riff && f != P.Figure.Rule).ToArray();

        static int Semi(int[] scale, P.Note n) => P.DegreeToMidi(scale, 0, n.degree) + n.alter;
        static int Pc(int x) => ((x % 12) + 12) % 12;

        static int[] Triad(int[] scale, int root) => new[] { 0, 2, 4 }.Select(k => Pc(P.DegreeToMidi(scale, 0, root + k))).ToArray();

        static List<P.Note> Run(P.Settings s, int seed, int[] scale, int[] prog, bool pcs = true) =>
            P.Plan(s.Clone(), seed, 8, scale, (bar, beat) => prog[bar % prog.Length],
                   pcs ? (bar, beat) => Triad(scale, prog[bar % prog.Length]) : (Func<int, double, int[]>)null);

        static IEnumerable<(string id, P.Settings s, int seed, (string name, int[] scale, int note, int side, int[] prog) m)> Sweep()
        {
            foreach (var m in Modes)
                foreach (P.Figure f in Melodic)
                    foreach (P.Form form in Enum.GetValues(typeof(P.Form)))
                        for (int seed = 1; seed <= 12; seed++)
                        {
                            var s = new P.Settings { figure = f, form = form, modeColor = true, modeChance = 1, density = 0.3 + 0.05 * seed };
                            if (seed % 4 == 0) { s.holds = 0.5; s.slides = 0.5; }
                            if (seed % 5 == 0) s.blueNotes = 0.5;
                            yield return ($"{m.name}/{f}/{form}/{seed}", s, seed, m);
                        }
        }

        static void AssertSame(List<P.Note> a, List<P.Note> b, string id) =>
            CollectionAssert.AreEqual(a.Select(x => (x.beat, x.dur, x.degree, x.alter, x.velocity)).ToList(),
                                      b.Select(x => (x.beat, x.dur, x.degree, x.alter, x.velocity)).ToList(), id);

        [Test]
        public void Off_ByDefault_AndOtherScales_AreUntouched()
        {
            Assert.IsFalse(new P.Settings().modeColor);
            int[][] others = { new[] { 0, 2, 4, 5, 7, 9, 11 }, new[] { 0, 2, 3, 5, 7, 8, 10 }, new[] { 0, 1, 3, 5, 6, 8, 10 }, new[] { 0, 3, 5, 7, 10 } };
            foreach (var scale in others)
                for (int seed = 1; seed <= 20; seed++)
                    AssertSame(Run(new P.Settings(), seed, scale, Vamp, false),
                               Run(new P.Settings { modeColor = true, modeChance = 1 }, seed, scale, Vamp, false), $"seed {seed}");
        }

        [Test]
        public void EveryModeNote_HasItsNeighbourBesideIt()
        {
            int seen = 0;
            foreach (var (id, s, seed, m) in Sweep())
                foreach (var prog in new[] { Vamp, m.prog })
                {
                    var n = Run(s, seed, m.scale, prog).Where(x => !x.signature).ToList();
                    for (int i = 0; i < n.Count; i++)
                    {
                        if (!n[i].mode) continue;
                        seen++;
                        Assert.AreEqual(m.note, Pc(Semi(m.scale, n[i])), $"{id}: the mode's note at {n[i].beat}");
                        bool Beside(int j) => j >= 0 && j < n.Count && Pc(Semi(m.scale, n[j])) == m.side
                            && Math.Abs(Semi(m.scale, n[j]) - Semi(m.scale, n[i])) <= 2;
                        Assert.IsTrue(Beside(i - 1) || Beside(i + 1), $"{id}: no neighbour beside {n[i].beat}");
                    }
                }
            Assert.Greater(seen, 3000);
        }

        [Test]
        public void OverChromaticChords_TheModeNoteStaysAway()
        {
            foreach (var (id, s, seed, m) in Sweep())
            {
                // bars 3 and 7: a chord with a tone outside the scale (a major triad a tritone above the tonic, or a 4th up)
                var odd = new[] { 6, 5, 8, 1 }.Select(r => new[] { r, (r + 4) % 12, (r + 7) % 12 }).First(c => c.Any(x => !m.scale.Contains(x)));
                var n = P.Plan(s.Clone(), seed, 8, m.scale, (bar, beat) => bar % 4 == 2 ? 3 : 0,
                               (bar, beat) => bar % 4 == 2 ? odd : Triad(m.scale, 0));
                foreach (var x in n.Where(x => x.mode))
                {
                    Assert.AreNotEqual(2, x.bar % 4, $"{id} at {x.beat}");
                    Assert.AreEqual(m.note, Pc(Semi(m.scale, x)), $"{id}: untouched by the chord passes at {x.beat}");
                }
            }
        }

        [Test]
        public void OverTheTonicAlone_AlmostEveryMelodyTellsTheMode()
        {
            int all = 0, told = 0;
            foreach (var (_, s, seed, m) in Sweep())
            {
                all++;
                if (Run(s, seed, m.scale, Vamp).Any(x => x.mode)) told++;
            }
            Assert.Greater(told, all * 0.95, $"{told} of {all}");
        }

        [Test]
        public void NoOverlaps_SameLength_AndItStillEndsHome()
        {
            foreach (var (id, s, seed, m) in Sweep())
            {
                var off = s.Clone(); off.modeColor = false;
                var a = Run(off, seed, m.scale, Vamp); var b = Run(s, seed, m.scale, Vamp);
                for (int i = 1; i < b.Count; i++)
                    Assert.LessOrEqual(b[i - 1].beat + b[i - 1].dur, b[i].beat + 1e-9, $"{id}: overlap at {b[i].beat}");
                Assert.AreEqual(a.Last().beat + a.Last().dur, b.Last().beat + b.Last().dur, 1e-9, $"{id}: same end");
                Assert.AreEqual(0, Pc(Semi(m.scale, b.Last(x => !x.signature))), $"{id}: home");
                Assert.AreEqual(a[0].degree, b[0].degree, $"{id}: the first note sets home");
            }
        }

        [Test]
        public void PairOrder_IsRespected()
        {
            foreach (var (id, s, seed, m) in Sweep())
            {
                s.form = P.Form.Free; s.modeClose = false; s.modeHold = false; s.holds = s.slides = s.blueNotes = 0;
                foreach (var order in new[] { P.ModePair.Resolve, P.ModePair.Approach })
                {
                    s.modePair = order;
                    var n = Run(s, seed, m.scale, Vamp).Where(x => !x.signature).ToList();
                    for (int i = 0; i < n.Count; i++)
                        if (n[i].mode)
                            Assert.AreEqual(m.side, Pc(Semi(m.scale, n[order == P.ModePair.Resolve ? i + 1 : i - 1])), $"{id}/{order} at {n[i].beat}");
                }
            }
        }

        [Test]
        public void Hold_SustainsTheModeNote()
        {
            double Mean(bool hold) => Sweep().SelectMany(t => { t.s.modeHold = hold; t.s.modeClose = false; return Run(t.s, t.seed, t.m.scale, Vamp).Where(x => x.mode).Select(x => x.dur); }).Average();
            Assert.Greater(Mean(true), Mean(false) + 0.1);
        }

        [Test]
        public void Form_TheMotifRepeatsWithItsModeNote()
        {
            int both = 0, one = 0;
            foreach (var (_, s, seed, m) in Sweep().Where(t => t.s.form == P.Form.QuestionAnswer))
            {
                s.modeClose = false; s.climax = false;
                var at = Run(s, seed, m.scale, Vamp).Where(x => x.mode).Select(x => x.beat).ToList();
                var first = at.Where(b => b < 8).ToList();
                if (first.Count == 0) continue;
                if (first.All(b => at.Any(x => Math.Abs(x - b - 8) < 1e-9))) both++; else one++;
            }
            Assert.Greater(both, 9 * one, $"{both} repeat, {one} do not");
        }

        [Test]
        public void ChordsThatAlreadyTellIt_ByChance_PhrygianAlways()
        {
            foreach (var m in Modes)
            {
                int on = 0;
                for (int seed = 1; seed <= 200; seed++)
                {
                    var s = new P.Settings { modeColor = true };
                    var a = Run(s, seed, m.scale, m.prog);
                    AssertSame(a, Run(s, seed, m.scale, m.prog), $"{m.name}/{seed}: deterministic");
                    if (a.Any(x => x.mode)) on++;
                    s.modeChance = 0;
                    if (m.name != "phrygian") Assert.IsFalse(Run(s, seed, m.scale, m.prog).Any(x => x.mode), $"{m.name}/{seed}: chance 0");
                }
                if (m.name == "phrygian") Assert.Greater(on, 180, "phrygian always leans on it");
                else Assert.That(on, Is.InRange(60, 140), $"{m.name}: about half ({on} of 200)");
            }
        }
    }
}
#endif
