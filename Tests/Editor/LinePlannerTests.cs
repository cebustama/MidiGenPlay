#if UNITY_EDITOR
// WH-1a — line planner ("chords as voices").
//
// Pins the approved ear test (Documentation~/research/2026-11-26-wh1a-pruebas,
// 20/20 ✓): the pure planner reproduces the prototype's voicings for the three
// Jaron Lopez examples, the anchor is the expected common tone, the top voice
// moves against the roots on the semitone leap, the planned lines never move
// more than a whole step there, and a tritone (no common tone) cuts the anchor.
// Also pins the composer seam (D1=C): off is inert, on emits the plan.
// And the new Minor11 quality (D5=B).

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using MidiGenPlay;
using MidiGenPlay.Composition;
using static MidiGenPlay.MusicTheory.MusicTheory;
using DwmNoteName = Melanchall.DryWetMidi.MusicTheory.NoteName;

namespace MidiGenPlay.Tests.Editor
{
    public class LinePlannerTests
    {
        // Piano 1 range (octaves 3..7) → band bottom B♭4 = 70.
        private const int PianoBand = 70;
        private const int Seed = 12345;

        private static readonly int[] M9 = { 0, 3, 7, 10, 14 };
        private static readonly int[] M11 = { 0, 3, 7, 10, 14, 17 };

        private static List<LinePlanner.Chord> Alt(int rootA, int rootB, int[] ivs)
            => new List<LinePlanner.Chord>
            {
                new LinePlanner.Chord(rootA, ivs), new LinePlanner.Chord(rootB, ivs),
                new LinePlanner.Chord(rootA, ivs), new LinePlanner.Chord(rootB, ivs),
            };

        private static LinePlanner.Result Plan(List<LinePlanner.Chord> chords)
            => LinePlanner.Plan(chords, PianoBand, Seed, LinePlanner.Options.Default);

        private static int MaxStep(int[] line)
        {
            int n = line.Length, max = 0;
            for (int i = 0; i < n; i++) max = Mathf.Max(max, Mathf.Abs(line[(i + 1) % n] - line[i]));
            return max;
        }

        // ------------------------------------------------------------------
        // Band
        // ------------------------------------------------------------------

        [Test]
        public void BandFor_Piano1_IsBflat4()
        {
            Assert.AreEqual(70, LinePlanner.BandFor(3, 7));
        }

        // ------------------------------------------------------------------
        // The three video examples (m11, as in the videos)
        // ------------------------------------------------------------------

        [Test]
        public void Ep3_Cm11_Dbm11_ReproducesTheVideoVoicing()
        {
            var r = Plan(Alt(0, 1, M11));

            // Cm11 = F4 B♭4 D5 [E♭5] G5 ; D♭m11 = A♭4 B4 [E♭5] E5 F♯5
            CollectionAssert.AreEqual(new[] { 65, 70, 74, 75, 79 }, r.voicings[0]);
            CollectionAssert.AreEqual(new[] { 68, 71, 75, 76, 78 }, r.voicings[1]);
            CollectionAssert.AreEqual(r.voicings[0], r.voicings[2], "Same chord, same voicing on the loop.");
        }

        [Test]
        public void VideoExamples_AnchorIsTheExpectedCommonTone()
        {
            // ep. 2 (a minor third): B♭ — the home chord's 7th wins the tie
            //   (the video anchors B♭; see resultados-2026-11-26.md).
            // ep. 1 (a major third): B♭.  ep. 3 (a semitone): E♭, the only common tone.
            Assert.That(Plan(Alt(0, 3, M11)).anchor, Is.All.EqualTo(82)); // B♭5
            Assert.That(Plan(Alt(0, 8, M11)).anchor, Is.All.EqualTo(82)); // B♭5
            Assert.That(Plan(Alt(0, 1, M11)).anchor, Is.All.EqualTo(75)); // E♭5
        }

        [Test]
        public void SemitoneLeap_TopVoiceMovesAgainstTheRoots()
        {
            foreach (var ivs in new[] { M9, M11 })
            {
                var r = Plan(Alt(0, 1, ivs));
                for (int i = 0; i < 4; i++)
                {
                    int d = r.top[(i + 1) % 4] - r.top[i];
                    Assert.AreNotEqual(0, d, $"transition {i}: top must move");
                    Assert.AreEqual(-r.direction[i], System.Math.Sign(d),
                        $"transition {i}: top must move against the roots");
                }
            }
        }

        [Test]
        public void VideoExamples_PlannedLinesMoveAtMostAWholeStep()
        {
            foreach (var root in new[] { 3, 8, 1 })
            {
                var r = Plan(Alt(0, root, M11));
                Assert.LessOrEqual(MaxStep(r.top), 2, $"top line, 0↔{root}");
                Assert.LessOrEqual(MaxStep(r.anchor.Select(a => a.Value).ToArray()), 2, $"anchor, 0↔{root}");
                if (r.counter.All(c => c.HasValue))
                    Assert.LessOrEqual(MaxStep(r.counter.Select(c => c.Value).ToArray()), 2, $"counter, 0↔{root}");
            }
        }

        // ------------------------------------------------------------------
        // Tritone cuts the anchor
        // ------------------------------------------------------------------

        [Test]
        public void Tritone_NoCommonTone_CutsTheAnchor()
        {
            var triads = Alt(0, 6, new[] { 0, 4, 7 });     // C ↔ F♯
            var ninths = Alt(0, 6, M9);                    // Cm9 ↔ F♯m9
            Assert.That(Plan(triads).anchor, Is.All.Null);
            Assert.That(Plan(ninths).anchor, Is.All.Null);
            Assert.That(Plan(triads).intensity, Is.All.EqualTo(1.0));
        }

        [Test]
        public void Anchor_ReturnsWhenACommonToneReappears()
        {
            // C – F♯ – C – G: the C/F♯ pair shares nothing, then C–G share G.
            var chords = new List<LinePlanner.Chord>
            {
                new LinePlanner.Chord(0, new[] { 0, 4, 7 }),
                new LinePlanner.Chord(6, new[] { 0, 4, 7 }),
                new LinePlanner.Chord(0, new[] { 0, 4, 7 }),
                new LinePlanner.Chord(7, new[] { 0, 4, 7 }),
            };
            var r = Plan(chords);
            Assert.IsNull(r.anchor[0]);
            Assert.IsNull(r.anchor[1]);
            Assert.IsNotNull(r.anchor[2]);
            Assert.AreEqual(r.anchor[2], r.anchor[3]);
            Assert.AreEqual(7, r.anchor[2].Value % 12, "G is the tone C and G share.");
        }

        // ------------------------------------------------------------------
        // Determinism and root handling (D3=A)
        // ------------------------------------------------------------------

        [Test]
        public void Plan_IsDeterministic()
        {
            var a = Plan(Alt(0, 1, M11));
            var b = Plan(Alt(0, 1, M11));
            for (int i = 0; i < 4; i++) CollectionAssert.AreEqual(a.voicings[i], b.voicings[i]);
        }

        [Test]
        public void DropRoot_OnlyOnFourNoteChords_TriadsKeepIt()
        {
            var ninths = Plan(Alt(0, 1, M9));
            // The top voice may land on the root's pitch class (a melody note);
            // what D3 drops is the root as a chord tone below it.
            Assert.That(ninths.voicings[0].Where(m => m != ninths.top[0]).Count(m => m % 12 == 0),
                Is.EqualTo(0), "Cm9: root left to the bass.");

            var triads = Plan(Alt(0, 6, new[] { 0, 4, 7 }));
            Assert.That(triads.voicings[0].Count(m => m % 12 == 0), Is.GreaterThan(0), "C triad keeps its root.");

            var o = LinePlanner.Options.Default; o.dropRoot = false;
            var kept = LinePlanner.Plan(Alt(0, 1, M9), PianoBand, Seed, o);
            Assert.AreEqual(0, kept.voicings[0].Min() % 12, "lineKeepRoot: the root is the lowest note.");
        }

        // ------------------------------------------------------------------
        // Composer seam (D1=C, D4=A)
        // ------------------------------------------------------------------

        private static MidiGenerator.GenContext Ctx(MidiGenPlayConfig settings, int seed)
            => new MidiGenerator.GenContext { Settings = settings, rng = new System.Random(seed), trackSeed = seed };

        private static MidiFile Render(VoiceLeadingConfig vl, ChordProgressionData prog, int seed = 7)
        {
            var settings = Dbg1Fixtures.Settings();
            var inst = Dbg1Fixtures.Instrument();
            var composer = new ChordTrackComposer(settings, voicer: null);
            var part = Dbg1Fixtures.Part(Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog));
            return composer.RenderFromProgression(
                inst, 120, part, prog, 0, Ctx(settings, seed),
                vlOverride: vl,
                modulationHint: ModulationOctaveHint.Auto,
                previousRoot: null,
                inversionHints: null,
                chordExpression: ChordExpressionType.Block,
                arpeggioRate: ArpeggioRate.Eighth,
                articRoller: null,
                velocityJitter: default);
        }

        private static ChordProgressionData Prog() => Dbg1Fixtures.Progression("WH1aProg",
            (ScaleDegree.Tonic, ChordQuality.Major7),
            (ScaleDegree.Submediant, ChordQuality.Minor7),
            (ScaleDegree.Subdominant, ChordQuality.Major7),
            (ScaleDegree.Dominant, ChordQuality.Dominant7));

        private static List<(long t, int n)> Notes(MidiFile f)
            => f.GetNotes().Select(n => (n.Time, (int)n.NoteNumber)).OrderBy(x => x.Time).ThenBy(x => x.Item2).ToList();

        [Test]
        public void LineMode_DefaultsOff()
        {
            var vl = ScriptableObject.CreateInstance<VoiceLeadingConfig>();
            Assert.IsFalse(vl.lineMode);
            Assert.IsNull(ChordTrackComposer.PlanLinesIfEnabled(
                Prog(), new DwmNoteName[7], Dbg1Fixtures.Instrument(), vl, null));
        }

        [Test]
        public void LineMode_Off_LineOptionsAreInert()
        {
            var plain = ScriptableObject.CreateInstance<VoiceLeadingConfig>();
            var tweaked = ScriptableObject.CreateInstance<VoiceLeadingConfig>();
            tweaked.lineKeepRoot = true;
            tweaked.lineAnchorOnTop = true;
            tweaked.lineDoubleAnchor = true;
            tweaked.lineAllowSeconds = !tweaked.lineAllowSeconds;
            tweaked.lineLowRegister = true;

            Assert.That(Notes(Render(tweaked, Prog())), Is.EqualTo(Notes(Render(plain, Prog()))),
                "With lineMode off, the line options must not change a single note.");
        }

        [Test]
        public void LineMode_On_EmitsThePlannedVoicings() => AssertPlanned(lowRegister: false);

        [Test]
        public void LineMode_LowRegister_PlansOneOctaveLower() => AssertPlanned(lowRegister: true);

        [Test]
        public void LineMode_SecondsDefaultOff()
        {
            // In-game tests (2026-11-27, prueba 11): «sin segundas» sounded better.
            Assert.IsFalse(ScriptableObject.CreateInstance<VoiceLeadingConfig>().lineAllowSeconds);
            Assert.IsFalse(ScriptableObject.CreateInstance<VoiceLeadingConfig>().lineLowRegister);
        }

        private static void AssertPlanned(bool lowRegister)
        {
            var vl = ScriptableObject.CreateInstance<VoiceLeadingConfig>();
            vl.lineMode = true;
            vl.lineLowRegister = lowRegister;
            var notes = Notes(Render(vl, Prog()));

            var inst = Dbg1Fixtures.Instrument();
            var opts = LinePlanner.Options.Default;
            opts.cluster = vl.lineAllowSeconds;
            var expected = LinePlanner.Plan(new List<LinePlanner.Chord>
                {
                    new LinePlanner.Chord(0, GetIntervalsForQuality(ChordQuality.Major7)),   // C
                    new LinePlanner.Chord(9, GetIntervalsForQuality(ChordQuality.Minor7)),   // A
                    new LinePlanner.Chord(5, GetIntervalsForQuality(ChordQuality.Major7)),   // F
                    new LinePlanner.Chord(7, GetIntervalsForQuality(ChordQuality.Dominant7)),// G
                },
                LinePlanner.BandFor(inst.octaveMin, inst.octaveMax) - (lowRegister ? 12 : 0), 7, opts);

            var starts = notes.Select(x => x.t).Distinct().OrderBy(t => t).ToList();
            Assert.AreEqual(4, starts.Count, "Block: one onset per chord event.");
            for (int i = 0; i < 4; i++)
                CollectionAssert.AreEqual(expected.voicings[i],
                    notes.Where(x => x.t == starts[i]).Select(x => x.n).ToArray(), $"chord {i}");
        }

        // ------------------------------------------------------------------
        // Minor11 (D5=B)
        // ------------------------------------------------------------------

        [Test]
        public void Minor11_IsAppendedWithItsIntervals()
        {
            Assert.AreEqual(17, (int)ChordQuality.Minor11);
            CollectionAssert.AreEqual(M11, GetIntervalsForQuality(ChordQuality.Minor11));
            Assert.AreEqual("Cm11", GetChordSymbol(DwmNoteName.C, ChordQuality.Minor11));
        }

        [Test]
        public void Minor11_ParsesFromRoman()
        {
            var parser = new RomanProgressionParser();
            Assert.IsTrue(parser.TryParse("im11 – ivmin11", 1f, false, out var chords, out _));
            Assert.AreEqual(ChordQuality.Minor11, chords[0].explicitQuality);
            Assert.AreEqual(ChordQuality.Minor11, chords[1].explicitQuality);
        }

        [Test]
        public void Minor11_IsInTheRuntimeImporterAlphabet()
        {
            Assert.IsFalse(ChordProgressionRuntimeImporter.TryFindForbiddenToken("im11 – ivm11", out var bad),
                $"m11 must be allowed (offending: {bad}).");
        }
    }
}
#endif
