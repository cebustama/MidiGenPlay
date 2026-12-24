#if UNITY_EDITOR
// MGP-MEL-FIGURE-1 — MelodyFigurePlanner (port of the Taller de melodías composer) and
// the figure-mode seams of MelodyTrackComposer. The full JS = C# parity (5.088 cases) lives in
// ALWTTT25/Docs/reference/taller-melodia/paridad/figuras; the goldens below are three of its
// cases, copied from motor-canto.js on 2026-11-14, so a drift shows up in the Unity suite too.
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using MidiGenPlay.Composition;
using static MidiGenPlay.MusicTheory.MusicTheory;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;
using TimeSignature = MidiGenPlay.MusicTheory.MusicTheory.TimeSignature;

namespace MidiGenPlay.Tests.Editor
{
    public class MelodyFigurePlannerTests
    {
        static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
        static readonly int[] Dorian = { 0, 2, 3, 5, 7, 9, 10 };
        static readonly int[] PentaMinor = { 0, 3, 5, 7, 10 };

        static List<P.Note> Plan(P.Settings s, int seed, int bars, int[] scale, int[] prog) =>
            P.Plan(s, seed, bars, scale, (bar, beat) => prog[bar % prog.Length]);

        static void AssertGolden(List<P.Note> got, double[][] exp)
        {
            Assert.AreEqual(exp.Length, got.Count, "note count");
            for (int i = 0; i < exp.Length; i++)
            {
                Assert.AreEqual(exp[i][0], got[i].beat, 0, $"beat #{i}");
                Assert.AreEqual(exp[i][1], got[i].dur, 0, $"dur #{i}");
                Assert.AreEqual((int)exp[i][2], got[i].degree, $"degree #{i}");
                Assert.AreEqual((int)exp[i][3], got[i].velocity, $"velocity #{i}");
            }
        }

        // ---- goldens from motor-canto.js ----

        [Test]
        public void Golden_Defaults_ZigZag_Seed7_Major()
        {
            var got = Plan(new P.Settings(), 7, 8, Major, new[] { 0, 4, 5, 3 });
            AssertGolden(got, new[]
            {
                new double[] {0,2,0,100}, new double[] {2,2,2,89}, new double[] {4,1,1,102}, new double[] {6,2,4,96},
                new double[] {8,1,2,109}, new double[] {9,1,4,94}, new double[] {10,1,2,98}, new double[] {11,1,5,88},
                new double[] {12,1.75,3,106}, new double[] {13.75,0.25,9,112}, new double[] {14,2,8,106}, new double[] {16,1,7,102},
                new double[] {17,1,9,87}, new double[] {18,1,7,93}, new double[] {19,1,9,84}, new double[] {20,0.5,8,106},
                new double[] {20.5,1,10,85}, new double[] {22,2,8,95}, new double[] {24,1,9,108}, new double[] {25,0.5,8,94},
                new double[] {25.5,0.5,10,91}, new double[] {26,1,9,95}, new double[] {27,1,10,89}, new double[] {28,1.75,10,109}, // D-MELFIG-12: trimmed to the signature
                new double[] {29.75,0.25,8,113}, new double[] {30,2,7,107},
            });
        }

        [Test]
        public void Golden_Wave_Swing_Dorian_Seed1234()
        {
            var s = new P.Settings { figure = P.Figure.Wave, swing = 0.4, density = 0.7 };
            var got = Plan(s, 1234, 4, Dorian, new[] { 0, 5, 2, 6 });
            AssertGolden(got, new[]
            {
                new double[] {0,0.75,0,102}, new double[] {0.75,0.75,0,84}, new double[] {1.5666666666666667,0.43333333333333335,0,87},
                new double[] {2.75,0.75,4,85}, new double[] {3.566666666666667,0.43333333333333335,3,81},
                new double[] {4,0.43333333333333335,0,101}, new double[] {4.566666666666666,0.43333333333333335,1,89},
                new double[] {5.566666666666666,0.43333333333333335,-1,84}, new double[] {6,1,0,98}, new double[] {7,1,0,84},
                new double[] {8,1,4,105}, new double[] {9,0.43333333333333335,3,87}, new double[] {9.566666666666666,0.43333333333333335,5,92},
                new double[] {11,1,3,87}, new double[] {12,1,1,107}, new double[] {13,0.75,1,92}, new double[] {13.75,0.25,1,114},
                new double[] {14,2,0,108},
            });
        }

        [Test]
        public void Golden_Walk_Arch_PentatonicMinor_NoSignature_NegativeSeed()
        {
            var s = new P.Settings { figure = P.Figure.Walk, direction = P.Direction.Arch, signature = false };
            var got = Plan(s, -5, 8, PentaMinor, new[] { 0, 4, 5, 3 });
            AssertGolden(got, new[]
            {
                new double[] {0,2,0,101}, new double[] {2,1,-2,88}, new double[] {3,1,0,84}, new double[] {4,0.5,2,106},
                new double[] {4.5,1,3,84}, new double[] {5.5,0.5,3,90}, new double[] {8,2,3,103}, new double[] {10,1,3,99},
                new double[] {11,1,4,92}, new double[] {12,2,6,105}, new double[] {14,2,9,104}, new double[] {16,0.5,8,103},
                new double[] {18,2,8,93}, new double[] {20,1,7,105}, new double[] {21,0.5,5,86}, new double[] {21.5,0.5,3,84},
                new double[] {22,1,2,91}, new double[] {23,1,3,88}, new double[] {24,1,3,107}, new double[] {25,1,4,94},
                new double[] {26,2,3,94}, new double[] {28,2,3,107}, new double[] {30,2,0,107},
            });
        }

        // ---- properties ----

        [Test]
        public void SameInputs_SameNotes_AndSeedChangesThem()
        {
            var a = Plan(new P.Settings(), 99, 8, Major, new[] { 0, 4, 5, 3 });
            var b = Plan(new P.Settings(), 99, 8, Major, new[] { 0, 4, 5, 3 });
            var c = Plan(new P.Settings(), 100, 8, Major, new[] { 0, 4, 5, 3 });
            CollectionAssert.AreEqual(a.Select(n => (n.beat, n.dur, n.degree, n.velocity)).ToList(),
                                      b.Select(n => (n.beat, n.dur, n.degree, n.velocity)).ToList());
            CollectionAssert.AreNotEqual(a.Select(n => (n.beat, n.degree)).ToList(), c.Select(n => (n.beat, n.degree)).ToList());
        }

        // ---- MGP-MEL-FORM-1 (MUSICA-1c: «repetir la melodía cambiando las 2 notas finales») ----
        static List<P.Note> Block(List<P.Note> n, int blk, int mb = 2) =>
            n.Where(x => x.beat >= blk * mb * 4 && x.beat < (blk + 1) * mb * 4).ToList();

        static int Pc7(int degree) => ((degree % 7) + 7) % 7;

        // the singing figures: the form, climax, chord-fit and rise rules are theirs; the Riff
        // (MGP-MEL-RIFF-1) follows the chord root and keeps its colour notes by design.
        static IEnumerable<P.Figure> Melodic =>
            System.Enum.GetValues(typeof(P.Figure)).Cast<P.Figure>().Where(f => f != P.Figure.Riff && f != P.Figure.Rule);

        [Test]
        public void Form_DefaultsToFree()
        {
            Assert.AreEqual(P.Form.Free, new P.Settings().form, "Free keeps the workshop parity");
        }

        [Test]
        public void QuestionAnswer_SameRhythmAndNotes_OnlyTheLastTwoChange()
        {
            foreach (P.Figure f in Melodic)
                for (int seed = 1; seed <= 12; seed++)
                {
                    var s = new P.Settings { figure = f, form = P.Form.QuestionAnswer, signature = false, chordOnStrong = false };
                    var n = Plan(s, seed, 8, Major, new[] { 0, 3, 0, 4 });
                    var q = Block(n, 0); var a = Block(n, 1);
                    Assert.AreEqual(q.Count, a.Count, $"{f}/{seed}: same rhythm");
                    for (int i = 0; i < q.Count; i++)
                    {
                        Assert.AreEqual(q[i].beat + 8, a[i].beat, 1e-9, $"{f}/{seed}: beat #{i}");
                        if (i < q.Count - 2) Assert.AreEqual(q[i].degree, a[i].degree, $"{f}/{seed}: the motif repeats, #{i}");
                    }
                    Assert.AreEqual(4, Pc7(q.Last().degree), $"{f}/{seed}: the question opens on the 5th");
                    Assert.AreEqual(0, Pc7(a.Last().degree), $"{f}/{seed}: the answer closes on the tonic");
                    Assert.AreEqual(a.Last().degree + 1, a[a.Count - 2].degree, $"{f}/{seed}: the answer steps down into it");
                    Assert.IsTrue(q.Last().phraseEnd && a.Last().phraseEnd);
                    Assert.AreEqual(16.0, a.Last().beat + a.Last().dur, 1e-9, $"{f}/{seed}: held to the block end");
                    Assert.AreEqual(0, Pc7(n.Last().degree), $"{f}/{seed}: the part ends on the tonic");
                }
        }

        [Test]
        public void Climax_TheLastPhraseRunsUpToThePeak()
        {
            foreach (P.Figure f in Melodic)
                for (int seed = 1; seed <= 12; seed++)
                {
                    var s = new P.Settings { figure = f, form = P.Form.QuestionAnswer, signature = false };
                    var n = Plan(s, seed, 8, Major, new[] { 0, 3, 0, 4 });
                    var last = n[n.Count - 1];
                    Assert.AreEqual(0, Pc7(last.degree), $"{f}/{seed}: on the tonic");
                    Assert.That(n.All(x => x.degree <= last.degree), $"{f}/{seed}: the highest note of the melody");
                    Assert.That(n[n.Count - 3].degree < n[n.Count - 2].degree && n[n.Count - 2].degree < last.degree,
                        $"{f}/{seed}: a run up into it");
                    s.climax = false;
                    var plain = Plan(s, seed, 8, Major, new[] { 0, 3, 0, 4 });
                    Assert.AreEqual(plain[plain.Count - 1].degree + 1, plain[plain.Count - 2].degree, "without climax: the answer falls");
                }
        }

        [Test]
        public void RandomFigure_SameSeedSameMelody_SeedsChangeTheShape()
        {
            var s = new P.Settings { randomFigure = true, form = P.Form.QuestionAnswer };
            var a = Plan(s, 21, 8, Major, new[] { 0, 3, 0, 4 });
            var b = Plan(s, 21, 8, Major, new[] { 0, 3, 0, 4 });
            CollectionAssert.AreEqual(a.Select(x => (x.beat, x.degree)).ToList(), b.Select(x => (x.beat, x.degree)).ToList());
            var shapes = new HashSet<string>();
            for (int seed = 1; seed <= 30; seed++)
                shapes.Add(string.Join(",", Plan(s, seed, 8, Major, new[] { 0, 3, 0, 4 }).Take(6).Select(x => x.degree)));
            Assert.Greater(shapes.Count, 10, "the motif shape varies per seed");
            var off = new P.Settings { form = P.Form.QuestionAnswer };
            Assert.IsFalse(off.randomFigure, "off by default: the card's figure");
        }

        // ---- MGP-MEL-CHORDFIT-1 / HOLD-1 / BLUES-1 (MUSICA-1c D13–D15) ----
        static int Semi(int[] scale, P.Note n) => P.DegreeToMidi(scale, 0, n.degree) + n.alter;
        static int PcOf(int s) => ((s % 12) + 12) % 12;

        [Test]
        public void ChordFit_BorrowedChord_NoSemitoneClash_DownbeatsShowItsColour()
        {
            // C major, I bIII IV I (bIII = Eb G Bb: Eb and Bb are outside the scale)
            int[][] chords = { new[] { 0, 4, 7 }, new[] { 3, 7, 10 }, new[] { 5, 9, 0 }, new[] { 0, 4, 7 } };
            int[] roots = { 0, 2, 3, 0 };
            foreach (P.Figure f in Melodic)
                for (int seed = 1; seed <= 10; seed++)
                {
                    var s = new P.Settings { figure = f, form = P.Form.QuestionAnswer };
                    var n = P.Plan(s, seed, 8, Major, (bar, beat) => roots[bar % 4], (bar, beat) => chords[bar % 4]);
                    foreach (var x in n.Where(x => x.bar % 4 == 1))
                    {
                        int pc = PcOf(Semi(Major, x));
                        Assert.IsFalse(chords[1].Any(c => Math.Min(PcOf(c - pc), PcOf(pc - c)) == 1),
                            $"{f}/{seed}: beat {x.beat} pc {pc} clashes with bIII");
                        if (Math.Abs(x.beat % 4) < 1e-6 && !x.signature && !x.slur && !x.phraseEnd)
                            Assert.That(chords[1], Does.Contain(pc), $"{f}/{seed}: downbeat on a chord tone of bIII");
                    }
                    // diatonic bars: only phrase ends may move (they resolve onto the chord)
                    var plain = P.Plan(s, seed, 8, Major, (bar, beat) => roots[bar % 4]);
                    bool Keep(P.Note x) => x.bar % 4 != 1 && !x.phraseEnd;
                    CollectionAssert.AreEqual(plain.Where(Keep).Select(x => (x.beat, x.degree, x.alter)),
                        n.Where(Keep).Select(x => (x.beat, x.degree, x.alter)), $"{f}/{seed}: diatonic chords are left alone");
                }
        }

        [Test]
        public void Ends_ResolveOnTheChord_TheLastOnTheTonicWhenTheChordHasIt()
        {
            int[][] chords = { new[] { 0, 4, 7 }, new[] { 5, 9, 0 }, new[] { 7, 11, 2 }, new[] { 0, 4, 7 } };
            int[][] endsOnV = { new[] { 0, 4, 7 }, new[] { 5, 9, 0 }, new[] { 0, 4, 7 }, new[] { 7, 11, 2 } };
            int[] roots = { 0, 3, 4, 0 }, rootsV = { 0, 3, 0, 4 };
            foreach (P.Figure f in System.Enum.GetValues(typeof(P.Figure)))
                for (int seed = 1; seed <= 10; seed++)
                {
                    var s = new P.Settings { figure = f, randomFigure = seed % 2 == 0, form = seed % 3 == 0 ? P.Form.Free : P.Form.QuestionAnswer };
                    var n = P.Plan(s, seed, 8, Major, (bar, beat) => roots[bar % 4], (bar, beat) => chords[bar % 4]);
                    foreach (var x in n.Where(x => x.phraseEnd && !x.signature))
                        Assert.That(chords[x.bar % 4], Does.Contain(PcOf(Semi(Major, x))), $"{f}/{seed}: phrase end at {x.beat} on the chord");
                    Assert.AreEqual(0, PcOf(Semi(Major, n.Last(x => !x.signature))), $"{f}/{seed}: home");
                    var v = P.Plan(s, seed, 8, Major, (bar, beat) => rootsV[bar % 4], (bar, beat) => endsOnV[bar % 4]);
                    int last = PcOf(Semi(Major, v.Last(x => !x.signature)));
                    Assert.That(endsOnV[3], Does.Contain(last), $"{f}/{seed}: over V the last note is a tone of V");
                }
        }

        // ---- MGP-MEL-OPEN-1 («conservar el no llegar», Ōdō shinkō IV–V–iii–vi) ----
        [Test]
        public void Ending_Home_IsTheDefault_AndOthersOnlyMoveTheLastNote()
        {
            Assert.AreEqual(P.Ending.Home, new P.Settings().ending, "Home by default: the tonic as before");
            // IV–V–iii–vi in C: the last bar is vi (A C E), which holds the tonic
            int[][] chords = { new[] { 5, 9, 0 }, new[] { 7, 11, 2 }, new[] { 4, 7, 11 }, new[] { 9, 0, 4 } };
            int[] roots = { 3, 4, 2, 5 };
            foreach (P.Figure f in System.Enum.GetValues(typeof(P.Figure)))
                for (int seed = 1; seed <= 10; seed++)
                {
                    var s = new P.Settings { figure = f, form = seed % 3 == 0 ? P.Form.Free : P.Form.QuestionAnswer };
                    var home = P.Plan(s.Clone(), seed, 8, Major, (bar, beat) => roots[bar % 4], (bar, beat) => chords[bar % 4]);
                    Assert.AreEqual(0, PcOf(Semi(Major, home.Last(x => !x.signature))), $"{f}/{seed}: Home lands on the tonic over vi");
                    foreach (P.Ending e in new[] { P.Ending.Open, P.Ending.ChordRoot, P.Ending.Hanging })
                    {
                        var t = s.Clone(); t.ending = e;
                        var n = P.Plan(t, seed, 8, Major, (bar, beat) => roots[bar % 4], (bar, beat) => chords[bar % 4]);
                        int last = PcOf(Semi(Major, n.Last(x => !x.signature)));
                        Assert.AreNotEqual(0, last, $"{f}/{seed}/{e}: does not land home");
                        if (e == P.Ending.Open) Assert.AreEqual(4, last, $"{f}/{seed}: Open over vi = the key's 3rd (E), a tone of vi and of the home triad");
                        if (e == P.Ending.ChordRoot) Assert.AreEqual(9, last, $"{f}/{seed}: ChordRoot over vi = A");
                        if (e == P.Ending.Hanging) Assert.AreEqual(2, last, $"{f}/{seed}: Hanging = the 2nd (D)");
                        // the other phrase ends still sit on their chord
                        foreach (var x in n.Where(x => x.phraseEnd && !x.signature && x.bar < 7))
                            Assert.That(chords[x.bar % 4], Does.Contain(PcOf(Semi(Major, x))), $"{f}/{seed}/{e}: phrase end at {x.beat} on the chord");
                    }
                }
        }

        // ---- MGP-MEL-OPEN-2 (ronda 2: «Más de esto», with a chance of arriving) ----
        [Test]
        public void Levers_DoWhatTheySay_AndChanceZeroIsHome()
        {
            int[][] chords = { new[] { 5, 9, 0 }, new[] { 7, 11, 2 }, new[] { 4, 7, 11 }, new[] { 9, 0, 4 } };
            int[] roots = { 3, 4, 2, 5 };
            List<P.Note> Run(P.Settings s, int seed) => P.Plan(s, seed, 8, Major, (bar, beat) => roots[bar % 4], (bar, beat) => chords[bar % 4]);
            foreach (P.Figure f in Melodic)
                for (int seed = 1; seed <= 10; seed++)
                {
                    var b = new P.Settings { figure = f, form = seed % 3 == 0 ? P.Form.Free : P.Form.QuestionAnswer };
                    var home = Run(b.Clone(), seed);

                    var s = b.Clone(); s.ending = P.Ending.Hanging; s.restless = true;
                    var n = Run(s, seed); var last = n.Last(x => !x.signature);
                    foreach (var x in n.Where(x => x.phraseEnd && !x.signature && !x.Equals(last)))
                        Assert.IsFalse(chords[x.bar % 4].Contains(PcOf(Semi(Major, x))), $"{f}/{seed}: restless end at {x.beat} off the chord");

                    s = b.Clone(); s.avoidTonic = true;
                    Assert.IsFalse(Run(s, seed).Any(x => !x.signature && PcOf(Semi(Major, x)) == 0), $"{f}/{seed}: no tonic at all");

                    s = b.Clone(); s.ending = P.Ending.Open; s.questionRise = true;
                    var q = Run(s, seed).Where(x => !x.signature).ToList();
                    int a3 = Semi(Major, q[q.Count - 3]), a2 = Semi(Major, q[q.Count - 2]), a1 = Semi(Major, q[q.Count - 1]);
                    Assert.That(a3 < a2 && a2 < a1, $"{f}/{seed}: the question climbs");
                    Assert.AreEqual(4, PcOf(a1), $"{f}/{seed}: into the open ending (E)");

                    s = b.Clone(); s.anticipate = true;
                    var an = Run(s, seed); var al = an.Last(x => !x.signature);
                    Assert.AreEqual(31.5, al.beat, 1e-9, $"{f}/{seed}: on the «and» of 4");
                    Assert.AreEqual(5, PcOf(Semi(Major, al)), $"{f}/{seed}: sings the next loop's IV (F)");

                    s = b.Clone(); s.cutEnd = true;
                    Assert.IsFalse(Run(s, seed).Any(x => x.beat >= 30 - 1e-9), $"{f}/{seed}: silent from beat 3 of the last bar");

                    s = b.Clone(); s.ending = P.Ending.Door;
                    Assert.AreEqual(11, PcOf(Semi(Major, Run(s, seed).Last(x => !x.signature))), $"{f}/{seed}: at the door (B)");

                    s = b.Clone(); s.ending = P.Ending.Hanging; s.restless = s.questionRise = s.anticipate = true; s.endingChance = 0;
                    CollectionAssert.AreEqual(home.Select(x => (x.beat, x.degree, x.alter)), Run(s, seed).Select(x => (x.beat, x.degree, x.alter)),
                        $"{f}/{seed}: chance 0 = the Home melody");
                }
            // the roll is per seed and deterministic, and at 0.5 both outcomes happen
            var c = new P.Settings { ending = P.Ending.Hanging, restless = true, questionRise = true, anticipate = true, endingChance = 0.5 };
            int open = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var x1 = Run(c.Clone(), seed); var x2 = Run(c.Clone(), seed);
                CollectionAssert.AreEqual(x1.Select(x => (x.beat, x.degree)), x2.Select(x => (x.beat, x.degree)));
                if (x1.Last(x => !x.signature).beat == 31.5) open++;
            }
            Assert.That(open > 10 && open < 50, $"about half the seeds do not arrive ({open} of 60)");
        }

        [Test]
        public void Rise_ClimbsPhraseByPhrase_AndEndsOnThePeak()
        {
            foreach (P.Figure f in Melodic)
                for (int seed = 1; seed <= 10; seed++)
                {
                    var s = new P.Settings { figure = f, rise = 7, signature = false };
                    var n = Plan(s, seed, 8, Major, new[] { 0, 3, 4, 0 });
                    double first = n.Where(x => x.bar < 4).Average(x => x.degree);
                    double second = n.Where(x => x.bar >= 4).Average(x => x.degree);
                    Assert.Greater(second, first + 3, $"{f}/{seed}: the second phrase sits higher");
                    Assert.That(n.Take(n.Count - 1).All(x => x.degree < n.Last().degree), $"{f}/{seed}: the last note is the peak");
                    Assert.AreEqual(0, Pc7(n.Last().degree));
                }
        }

        [Test]
        public void Holds_LongerNotes_NoOverlaps()
        {
            var s = new P.Settings { figure = P.Figure.ZigZag, density = 0.7, holds = 1, signature = false };
            var a = Plan(s, 3, 8, Major, new[] { 0, 3, 4, 0 });
            s.holds = 0;
            var b = Plan(s, 3, 8, Major, new[] { 0, 3, 4, 0 });
            Assert.Less(a.Count, b.Count, "held notes swallow the ones after them");
            Assert.Greater(a.Max(x => x.dur), 1.0 - 1e-9);
            for (int i = 1; i < a.Count; i++) Assert.LessOrEqual(a[i - 1].beat + a[i - 1].dur, a[i].beat + 1e-9);
        }

        [Test]
        public void Slides_ASustainThenTwoSlurredStepsUp()
        {
            var s = new P.Settings { figure = P.Figure.Wave, density = 0.2, holds = 1, slides = 1, signature = false };
            var n = Plan(s, 5, 8, Major, new[] { 0, 3, 4, 0 });
            var slurs = n.Select((x, i) => (x, i)).Where(t => t.x.slur).ToList();
            Assert.IsNotEmpty(slurs, "some held note slides");
            foreach (var (x, i) in slurs)
            {
                var prev = n[i - 1];
                Assert.AreEqual(prev.beat + prev.dur, x.beat, 1e-9, "no gap: the voice does not cut");
                Assert.Greater(Semi(Major, x), Semi(Major, prev), "it climbs");
            }
        }

        [Test]
        public void Blues_BlueThirdBendsIntoTheThird_B7_NotOverV()
        {
            var s = new P.Settings { figure = P.Figure.ZigZag, blueNotes = 1, signature = false };
            int[] prog = { 0, 3, 4, 0 };
            int blue3 = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var n = Plan(s, seed, 8, Major, prog);
                for (int i = 0; i + 1 < n.Count; i++)
                    if (n[i].blue && PcOf(Semi(Major, n[i])) == 3)
                    {
                        blue3++;
                        Assert.IsTrue(n[i + 1].slur, "the b3 slides on");
                        Assert.AreEqual(4, PcOf(Semi(Major, n[i + 1])), "into the major 3rd");
                    }
                foreach (var x in n.Where(x => x.blue && PcOf(Semi(Major, x)) == 10))
                    Assert.AreNotEqual(4, prog[x.bar % 4], "no b7 over V");
            }
            Assert.Greater(blue3, 0);
            var minor = Plan(s, 1, 8, Dorian, prog);
            Assert.IsTrue(minor.All(x => !x.blue), "minor scales already have their blue third");
        }

        [Test]
        public void NewOptions_Off_ByDefault()
        {
            var d = new P.Settings();
            Assert.AreEqual(0, d.holds); Assert.AreEqual(0, d.slides); Assert.AreEqual(0, d.blueNotes);
        }

        [Test]
        public void AAB_TwoEqualQuestions_ThenAnAnswerOnTheTonic()
        {
            var s = new P.Settings { figure = P.Figure.ZigZag, form = P.Form.AAB, signature = false, chordOnStrong = false };
            var n = Plan(s, 5, 12, Major, new[] { 0, 3, 0, 4 });
            var a1 = Block(n, 0); var a2 = Block(n, 1); var b = Block(n, 2);
            CollectionAssert.AreEqual(a1.Select(x => (x.beat + 8, x.dur, x.degree)).ToList(),
                                      a2.Select(x => (x.beat, x.dur, x.degree)).ToList(), "A twice, identical");
            Assert.AreEqual(0, Pc7(b.Last().degree), "B closes on the tonic");
            Assert.AreEqual(0, Pc7(n.Last().degree), "the part ends on the tonic");
        }

        // ---- MGP-MEL-RIFF-1 (D16, Grito: «más como el chug de la guitarra») ----
        static P.Settings Riff(P.Form form = P.Form.QuestionAnswer) =>
            new P.Settings { figure = P.Figure.Riff, form = form };

        [Test]
        public void Riff_MostlyThePedal_RepeatedAndShort()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var n = Plan(Riff(), seed, 8, Major, new[] { 0 });
                int pedal = n.Count(x => Pc7(x.degree) == 0 && x.alter == 0);
                Assert.GreaterOrEqual(pedal, 0.6 * n.Count, $"seed {seed}: the pedal dominates ({pedal}/{n.Count})");
                Assert.GreaterOrEqual(n.Count, 8 * 5, $"seed {seed}: many notes, a chug");
                foreach (var x in n.Take(n.Count - 1))
                    Assert.LessOrEqual(x.dur, 0.45, $"seed {seed}: short notes at {x.beat}");
                Assert.That(n.All(x => !x.slur && !x.signature), "no slides, no signature");
                Assert.That(n.All(x => Math.Abs(x.beat * 2 - Math.Round(x.beat * 2)) < 1e-9), $"seed {seed}: every hit on the 8th grid (a sung 16th falls behind)");
                Assert.That(n.All(x => x.degree >= -4 && x.degree <= 5), "a narrow, low range");
            }
        }

        [Test]
        public void Riff_ColourNotes_OnlyOnWeakBeats_AndTheyAreTheDarkOnes()
        {
            int colours = 0;
            for (int seed = 1; seed <= 30; seed++)
                foreach (var x in Plan(Riff(), seed, 8, Major, new[] { 0, 3, 0, 4 }).Where(x => x.blue))
                {
                    colours++;
                    Assert.AreNotEqual(0.0, x.beat % 2, $"seed {seed}: colour at {x.beat} is on a weak beat");
                }
            Assert.Greater(colours, 30, "the riff has colour notes");
            var tonic = Enumerable.Range(1, 30).SelectMany(sd => Plan(Riff(), sd, 4, Major, new[] { 0 })).Where(x => x.blue);
            Assert.That(tonic.All(x => new[] { 1, 3, 5, 6, 7 }.Contains(PcOf(Semi(Major, x)))), "b2, b3, 4, b5 or 5 above the pedal");
        }

        [Test]
        public void Riff_SameSeedSameRiff_TheCellRepeatsEveryBlock_SeedsChangeIt()
        {
            var a = Plan(Riff(), 41, 8, Major, new[] { 0 });
            var b = Plan(Riff(), 41, 8, Major, new[] { 0 });
            CollectionAssert.AreEqual(a.Select(x => (x.beat, x.dur, x.degree, x.alter)), b.Select(x => (x.beat, x.dur, x.degree, x.alter)));
            // block 0 and block 2 (both questions, same chord) are the same riff
            CollectionAssert.AreEqual(Block(a, 0).Select(x => (x.beat + 16, x.degree, x.alter)), Block(a, 2).Select(x => (x.beat, x.degree, x.alter)));
            var shapes = new HashSet<string>();
            for (int seed = 1; seed <= 20; seed++)
                shapes.Add(string.Join(",", Plan(Riff(), seed, 2, Major, new[] { 0 }).Select(x => $"{x.beat}:{x.alter}")));
            Assert.Greater(shapes.Count, 6, "the riff varies per seed");
        }

        [Test]
        public void Riff_FollowsTheChordRoot_EndsResolveOnTheChord()
        {
            int[][] chords = { new[] { 0, 4, 7 }, new[] { 5, 9, 0 }, new[] { 7, 11, 2 }, new[] { 0, 4, 7 } };
            int[] roots = { 0, 3, 4, 0 };
            for (int seed = 1; seed <= 20; seed++)
                foreach (var form in new[] { P.Form.Free, P.Form.QuestionAnswer, P.Form.AAB })
                {
                    var n = P.Plan(Riff(form), seed, 8, Major, (bar, beat) => roots[bar % 4], (bar, beat) => chords[bar % 4]);
                    foreach (var x in n.Where(x => Math.Abs(x.beat % 4) < 1e-9))
                        Assert.AreEqual(PcOf(chords[x.bar % 4][0]), PcOf(Semi(Major, x)), $"{form}/{seed}: bar {x.bar} starts on the chord root");
                    foreach (var x in n.Where(x => x.phraseEnd))
                        Assert.That(chords[x.bar % 4], Does.Contain(PcOf(Semi(Major, x))), $"{form}/{seed}: phrase end at {x.beat}");
                    Assert.AreEqual(0, PcOf(Semi(Major, n.Last())), $"{form}/{seed}: home");
                    Assert.AreEqual(32.0, n.Last().beat + n.Last().dur, 1e-9, "the last shout is held");
                }
        }

        [Test]
        public void Riff_LeavesTheOtherFiguresAlone()
        {
            // the Riff never comes out of randomFigure, and the singing figures do not change
            var s = new P.Settings { randomFigure = true, form = P.Form.QuestionAnswer };
            for (int seed = 1; seed <= 60; seed++)
                Assert.That(Plan(s, seed, 8, Major, new[] { 0, 3, 0, 4 }).Count(x => x.blue) == 0, $"seed {seed}: no riff colours");
            Assert.AreEqual(7, (int)P.Figure.Riff, "appended: the serialized figures keep their numbers");
        }

        [Test]
        public void LastPhrase_EndsOnTheTonic_WithCadence()
        {
            foreach (P.Figure f in System.Enum.GetValues(typeof(P.Figure)))
            {
                var notes = Plan(new P.Settings { figure = f, signature = false }, 3, 8, Major, new[] { 0, 4, 5, 3 });
                var last = notes.Last();
                Assert.IsTrue(last.phraseEnd, $"{f}: the last note closes the phrase");
                Assert.AreEqual(0, ((last.degree % 7) + 7) % 7, $"{f}: last note on the tonic");
            }
        }

        /// <summary>
        /// Claudio's question (2026-11-14): are the notes really in the scale and on the chords?
        /// With a 7-note scale and chordOnStrong, every planned note on beats 1 and 3 that is not
        /// a phrase end (the cadence aims at the key, not the chord) is a tone of the chord that
        /// sounds there; any degree is within one step of a triad tone, so the snap always fires.
        /// Swept over every figure × direction × 6 seeds × 2 modes × 2 progressions.
        /// </summary>
        [Test]
        public void SevenNoteScales_StrongBeats_AreChordTones()
        {
            int checkedNotes = 0;
            foreach (var scale in new[] { Major, Dorian })
            foreach (var prog in new[] { new[] { 0, 4, 5, 3 }, new[] { 3, 0, 4, 5 } })
            foreach (P.Figure f in Enum.GetValues(typeof(P.Figure)).Cast<P.Figure>().Where(f => f != P.Figure.Rule))   // the rule walks the scale, not the chord
            foreach (P.Direction d in Enum.GetValues(typeof(P.Direction)))
            foreach (int seed in new[] { 1, 7, 42, 1234, -5, 99999 })
            {
                var s = new P.Settings { figure = f, direction = d, chordOnStrong = true };
                foreach (var n in Plan(s, seed, 8, scale, prog))
                {
                    if (n.signature || n.phraseEnd) continue;
                    double inBar = n.beat - n.bar * P.BeatsPerBar;
                    if (Math.Abs(inBar) > 1e-6 && Math.Abs(inBar - 2) > 1e-6) continue;
                    int root = prog[n.bar % prog.Length];
                    int rel = ((n.degree - root) % 7 + 7) % 7;
                    Assert.IsTrue(rel == 0 || rel == 2 || rel == 4,
                        $"{f}/{d} seed {seed} bar {n.bar} beat {n.beat}: degree {n.degree} is not in the chord on degree {root}");
                    checkedNotes++;
                }
            }
            Assert.Greater(checkedNotes, 1000, "the sweep must actually check strong beats");
        }

        /// <summary>D-MELFIG-12: no note keeps sounding over a signature note (before the fix,
        /// the note before the second and later signatures was never trimmed).</summary>
        [Test]
        public void Signature_IsNeverOverlappedByThePreviousNote()
        {
            int sigs = 0;
            foreach (P.Figure f in Enum.GetValues(typeof(P.Figure)))
            foreach (int seed in new[] { 1, 7, 42, 1234, -5, 99999 })
            foreach (double swing in new[] { 0.0, 0.4 })
            {
                var notes = Plan(new P.Settings { figure = f, swing = swing, phraseBars = 2 }, seed, 8, Major, new[] { 0, 4, 5, 3 });
                foreach (var e in notes.Where(n => n.signature))
                {
                    sigs++;
                    foreach (var n in notes.Where(n => !n.signature && n.beat < e.beat))
                        Assert.LessOrEqual(n.beat + n.dur, e.beat + 1e-9, $"{f} seed {seed}: note at {n.beat} overlaps the signature at {e.beat}");
                }
            }
            Assert.Greater(sigs, 100, "the sweep must actually meet signatures");
        }

        [Test]
        public void Staircase_WithoutRules_ClimbsByUp()
        {
            var s = new P.Settings
            {
                figure = P.Figure.Staircase, up = 1, range = 2, variation = 0, repeat = 0,
                postLeap = false, chordOnStrong = false, cadence = false, signature = false, rests = 0,
            };
            var notes = Plan(s, 1, 2, Major, new[] { 0 });
            for (int i = 1; i < notes.Count; i++) Assert.AreEqual(notes[i - 1].degree + 1, notes[i].degree);
        }

        [Test]
        public void Rng_IsTheJsMulberry32()
        {
            // Values printed by motor-canto.js / motor-voz.js on 2026-11-14.
            Assert.AreEqual(-877830767, P.Fnv1a("mel"));
            Assert.AreEqual(823295168, P.Fnv1a("rit"));
            var r = P.RngOf(7, "mel");
            Assert.AreEqual(0.46151250624097884, r.Next(), 0);
            Assert.AreEqual(0.9861849495209754, r.Next(), 0);
            Assert.AreEqual(0.6855147823225707, r.Next(), 0);
        }

        // ---- composer seams ----

        [Test]
        public void FigureSeed_FixedByDefault_MixedWhenVaryPerSong()
        {
            Assert.AreEqual(7, MelodyTrackComposer.FigureSeed(7, false, 123456));
            Assert.AreNotEqual(7, MelodyTrackComposer.FigureSeed(7, true, 123456));
            Assert.AreEqual(MelodyTrackComposer.FigureSeed(7, true, 123456), MelodyTrackComposer.FigureSeed(7, true, 123456));
            Assert.AreNotEqual(MelodyTrackComposer.FigureSeed(7, true, 1), MelodyTrackComposer.FigureSeed(7, true, 2));
        }

        [Test]
        public void ChooseRootOctave_FitsTheWholeMelody_AndCentres()
        {
            // Degrees 0..11 in major = 0..19 semitones above the root. Band octaves 2..5 (instrument 3..6) = MIDI 36..83.
            var notes = Enumerable.Range(0, 12).Select(g => new P.Note { degree = g }).ToList();
            int oct = MelodyTrackComposer.ChooseFigureRootOctave(notes, Major, 0, 3, 6, out bool fits);
            Assert.IsTrue(fits);
            int root = (oct + 1) * 12;
            Assert.GreaterOrEqual(root, 36); Assert.LessOrEqual(root + 19, 83);
            Assert.AreEqual(3, oct, "centre of 36..83 is ~59.5; C3 (48) + 0..19 centres at 57.5, the closest");
        }

        [Test]
        public void ChooseRootOctave_TooWide_ReportsNoFit()
        {
            var notes = new List<P.Note> { new P.Note { degree = -7 }, new P.Note { degree = 21 } }; // 4 octaves
            MelodyTrackComposer.ChooseFigureRootOctave(notes, Major, 0, 4, 5, out bool fits); // band 2 octaves
            Assert.IsFalse(fits);
        }

        [Test]
        public void ChordRootLookup_TilesTheProgression()
        {
            var prog = Dbg1Fixtures.Progression("P", (ScaleDegreeOf(0), ChordQuality.Major), (ScaleDegreeOf(4), ChordQuality.Major));
            var at = MelodyTrackComposer.ChordRootLookup(prog, 4);
            Assert.AreEqual(0, at(0)); Assert.AreEqual(4, at(2.5)); Assert.AreEqual(0, at(4.0)); Assert.AreEqual(4, at(6.0));
            Assert.AreEqual(0, MelodyTrackComposer.ChordRootLookup(null, 4)(3.0));
        }

        static MidiGenPlay.MusicTheory.MusicTheory.ScaleDegree ScaleDegreeOf(int i) =>
            (MidiGenPlay.MusicTheory.MusicTheory.ScaleDegree)i;

        // ---- whole renders: off = inert, on = melody only ----

        static MelodyCardConfigSO Card(MelodyCardConfigSO.MelodyMode mode, int seed = 7)
        {
            var c = ScriptableObject.CreateInstance<MelodyCardConfigSO>();
            c.name = "FigureCard";
            c.melodyMode = mode;
            c.figureSeed = seed;
            return c;
        }

        static PartRender RenderWith(MelodyCardConfigSO card, TimeSignature ts = TimeSignature.FourFour)
        {
            var inst = Dbg1Fixtures.Instrument();
            var part = Dbg1Fixtures.Part(
                Dbg1Fixtures.Track(TrackRole.Backing, inst),
                Dbg1Fixtures.Track(TrackRole.Bassline, inst),
                Dbg1Fixtures.Track(TrackRole.Melody, inst, style: card));
            part.Measures = 4;
            part.TimeSignature = ts;
            return Dbg1Fixtures.Render(Dbg1Fixtures.Orchestrator(Dbg1Fixtures.Settings()), part);
        }

        static ulong Stem(PartRender r, TrackRole role) =>
            Dbg1Fixtures.Fnv(r.stemsByMusician[new MusicianTrackKey(Dbg1Fixtures.Musician, role)]);

        [Test]
        public void ProceduralMode_FigureFieldsAreInert()
        {
            LogAssert.ignoreFailingMessages = true; // the fixture's default leading has no palette (MEL-NULL-1 error)
            var plain = RenderWith(Card(MelodyCardConfigSO.MelodyMode.Procedural));
            var odd = Card(MelodyCardConfigSO.MelodyMode.Procedural, seed: 4242);
            odd.figureSettings = new P.Settings { figure = P.Figure.Leaps, density = 0.9, swing = 0.7, signature = false };
            odd.figureVaryPerSong = true;
            var withFields = RenderWith(odd);
            Assert.AreEqual(Dbg1Fixtures.Fnv(plain.merged), Dbg1Fixtures.Fnv(withFields.merged));
        }

        [Test]
        public void FigureMode_RendersMelody_LeavesOtherStemsAlone_AndIsDeterministic()
        {
            LogAssert.ignoreFailingMessages = true;
            var proc = RenderWith(Card(MelodyCardConfigSO.MelodyMode.Procedural));
            var fig1 = RenderWith(Card(MelodyCardConfigSO.MelodyMode.Figure));
            var fig2 = RenderWith(Card(MelodyCardConfigSO.MelodyMode.Figure));
            Assert.AreEqual(Stem(proc, TrackRole.Backing), Stem(fig1, TrackRole.Backing), "backing untouched");
            Assert.AreEqual(Stem(proc, TrackRole.Bassline), Stem(fig1, TrackRole.Bassline), "bass untouched");
            Assert.AreEqual(Stem(fig1, TrackRole.Melody), Stem(fig2, TrackRole.Melody), "deterministic");
            // The fixture's leading has no phrase palette, so the procedural path emits an EMPTY
            // melody and leaves no stem (MEL-NULL-1). Figure mode needs no palette: it must sound.
            var key = new MusicianTrackKey(Dbg1Fixtures.Musician, TrackRole.Melody);
            if (proc.stemsByMusician.TryGetValue(key, out var procMel))
                Assert.AreNotEqual(Dbg1Fixtures.Fnv(procMel), Stem(fig1, TrackRole.Melody), "figure mode is audible");
            Assert.AreNotEqual(Dbg1Fixtures.Fnv(proc.merged), Dbg1Fixtures.Fnv(fig1.merged), "figure mode is audible");
        }

        [Test]
        public void FigureMode_OtherMeters_FallBackToProcedural()
        {
            LogAssert.ignoreFailingMessages = true;
            var proc = RenderWith(Card(MelodyCardConfigSO.MelodyMode.Procedural), TimeSignature.ThreeFour);
            var fig = RenderWith(Card(MelodyCardConfigSO.MelodyMode.Figure), TimeSignature.ThreeFour);
            Assert.AreEqual(Dbg1Fixtures.Fnv(proc.merged), Dbg1Fixtures.Fnv(fig.merged));
        }
    }
}
#endif
