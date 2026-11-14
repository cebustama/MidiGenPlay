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
            foreach (P.Figure f in Enum.GetValues(typeof(P.Figure)))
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
