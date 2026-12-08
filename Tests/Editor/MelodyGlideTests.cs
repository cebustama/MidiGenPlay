#if UNITY_EDITOR
// MGP-MEL-GLIDE-1 — pins for the ramp gesture of PitchBendWriter and for
// MelodyGlidePlanner. Pure MIDI / pure data: hand-built chunks, no
// orchestrator. Same checks as the dotnet harness of 2026-12-08.
//
// Laws pinned:
// - NO-OP: no gestures = the file is untouched; steps-only through
//   ApplyGestures = ApplyStepGestures, event for event.
// - RAMP: starts on the onset tick BEFORE the note-on, at most
//   MaxRampSegments + 1 points, strictly increasing ticks, ends on center.
// - CLOSE: a ramp that ends off center gets the defensive reset.
// - PLANNER: Off = nothing; Connected / Slurred / All pick what they say;
//   same pitch, wide leaps and overlapping notes never glide; leaps wider
//   than the range start from the edge of the range.

using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using MidiGenPlay.Composition;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;

namespace MidiGenPlay.Tests.Editor
{
    public class MelodyGlideTests
    {
        private static MidiFile TwoNotesFile()
        {
            var chunk = new TrackChunk(
                new NoteOnEvent((SevenBitNumber)60, (SevenBitNumber)100) { DeltaTime = 0 },
                new NoteOffEvent((SevenBitNumber)60, (SevenBitNumber)0) { DeltaTime = 480 },
                new NoteOnEvent((SevenBitNumber)62, (SevenBitNumber)100) { DeltaTime = 0 },
                new NoteOffEvent((SevenBitNumber)62, (SevenBitNumber)0) { DeltaTime = 480 });
            return new MidiFile(chunk);
        }

        private static List<(long tick, MidiEvent ev)> Flatten(MidiFile file)
        {
            var list = new List<(long, MidiEvent)>();
            long acc = 0;
            foreach (var ev in file.GetTrackChunks().First().Events)
            {
                acc += ev.DeltaTime;
                list.Add((acc, ev));
            }
            return list;
        }

        private static string Signature(MidiFile file)
            => string.Join("|", Flatten(file).Select(x => x.tick + ":" + x.ev));

        private static List<(long tick, int value)> Bends(MidiFile file)
            => Flatten(file).Where(x => x.ev is PitchBendEvent)
                .Select(x => (x.tick, (int)((PitchBendEvent)x.ev).PitchValue)).ToList();

        [Test]
        public void NoGestures_FileUntouched()
        {
            var file = TwoNotesFile();
            string before = Signature(file);
            PitchBendWriter.ApplyGestures(file, null, null);
            PitchBendWriter.ApplyGestures(file,
                new List<PitchBendWriter.StepGesture>(),
                new List<PitchBendWriter.RampGesture>());
            Assert.AreEqual(before, Signature(file));
        }

        [Test]
        public void StepsOnly_SameAsApplyStepGestures()
        {
            var a = TwoNotesFile();
            var b = TwoNotesFile();
            var steps = new List<PitchBendWriter.StepGesture>
                { new PitchBendWriter.StepGesture(240, 2, 480) };
            PitchBendWriter.ApplyStepGestures(a, steps);
            PitchBendWriter.ApplyGestures(b, steps, null);
            Assert.AreEqual(Signature(a), Signature(b));
        }

        [Test]
        public void Ramp_StartsBeforeNoteOn_EndsOnCenter()
        {
            var file = TwoNotesFile();
            PitchBendWriter.ApplyGestures(file, null,
                new List<PitchBendWriter.RampGesture>
                    { new PitchBendWriter.RampGesture(480, 576, -2, 0) });

            var bends = Bends(file);
            Assert.AreEqual(PitchBendWriter.MaxRampSegments + 1, bends.Count);
            Assert.AreEqual((480L, 0), bends[0]);
            Assert.AreEqual((576L, (int)PitchBendWriter.Center), bends[bends.Count - 1]);
            for (int i = 1; i < bends.Count; i++)
            {
                Assert.Greater(bends[i].tick, bends[i - 1].tick);
                Assert.Greater(bends[i].value, bends[i - 1].value);
            }

            var flat = Flatten(file);
            int off = flat.FindIndex(x => x.ev is NoteOffEvent n && n.NoteNumber == 60);
            int bend = flat.FindIndex(x => x.ev is PitchBendEvent);
            int on = flat.FindIndex(x => x.ev is NoteOnEvent n && n.NoteNumber == 62);
            Assert.Less(off, bend);
            Assert.Less(bend, on);

            CollectionAssert.AreEqual(new long[] { 0, 480, 480, 960 },
                flat.Where(x => !(x.ev is PitchBendEvent)).Select(x => x.tick).ToArray());
        }

        [Test]
        public void ShortRamp_OnePointPerTick()
        {
            var file = TwoNotesFile();
            PitchBendWriter.ApplyGestures(file, null,
                new List<PitchBendWriter.RampGesture>
                    { new PitchBendWriter.RampGesture(480, 483, 1, 0) });
            var bends = Bends(file);
            Assert.AreEqual(4, bends.Count);
            Assert.AreEqual(12288, bends[0].value);
            Assert.AreEqual((int)PitchBendWriter.Center, bends[3].value);
        }

        [Test]
        public void RampEndingOffCenter_GetsClosingReset()
        {
            var file = TwoNotesFile();
            PitchBendWriter.ApplyGestures(file, null,
                new List<PitchBendWriter.RampGesture>
                    { new PitchBendWriter.RampGesture(100, 100, 0, 1) });
            var bends = Bends(file);
            Assert.AreEqual(2, bends.Count);
            Assert.AreEqual((960L, (int)PitchBendWriter.Center), bends[1]);
        }

        private static List<(double beat, double dur, int midi)> Line() =>
            new List<(double, double, int)>
            {
                (0, 1, 60), (1, 1, 62), (2, 0.5, 62), (3, 1, 69), (4, 1, 48), (4.5, 1, 50),
            };

        [Test]
        public void Planner_Off_NoGlides()
        {
            Assert.AreEqual(0, MelodyGlidePlanner.Plan(Line(), null, new MelodyGlideSettings()).Count);
        }

        [Test]
        public void Planner_Connected_OnlyAdjacentStep()
        {
            var s = new MelodyGlideSettings { mode = MelodyGlideSettings.GlideMode.Connected };
            var g = MelodyGlidePlanner.Plan(Line(), null, s);
            Assert.AreEqual(1, g.Count);
            Assert.AreEqual(1, g[0].note);
            Assert.AreEqual(-2.0, g[0].fromSemitones);
            Assert.AreEqual(1.0, g[0].startBeat, 1e-9);
            Assert.AreEqual(1.15, g[0].endBeat, 1e-6);
        }

        [Test]
        public void Planner_All_LeapIsClampedToRange_WideLeapAndOverlapSkipped()
        {
            var s = new MelodyGlideSettings { mode = MelodyGlideSettings.GlideMode.All };
            var g = MelodyGlidePlanner.Plan(Line(), null, s);
            Assert.AreEqual(2, g.Count);
            Assert.AreEqual(3, g[1].note);
            Assert.AreEqual(-2.0, g[1].fromSemitones);
        }

        [Test]
        public void Planner_Slurred_OnlyFlaggedNotes()
        {
            var s = new MelodyGlideSettings { mode = MelodyGlideSettings.GlideMode.Slurred };
            var g = MelodyGlidePlanner.Plan(Line(),
                new[] { false, false, false, true, false, false }, s);
            Assert.AreEqual(1, g.Count);
            Assert.AreEqual(3, g[0].note);
        }

        [Test]
        public void Planner_LengthCappedToNoteFraction()
        {
            var s = new MelodyGlideSettings
            {
                mode = MelodyGlideSettings.GlideMode.All,
                timeBeats = 1f, maxNoteFraction = 0.5f,
            };
            var g = MelodyGlidePlanner.Plan(
                new List<(double, double, int)> { (0, 1, 60), (1, 0.2, 61), (1.2, 1, 60) }, null, s);
            Assert.AreEqual(2, g.Count);
            Assert.AreEqual(1.1, g[0].endBeat, 1e-6);
            Assert.AreEqual(1.0, g[1].fromSemitones);
        }

        // ---- MGP-MEL-GLIDE-1b: glide read from the file's own notes (procedural path) ----

        [Test]
        public void FromFile_NullOrOff_FileUntouched()
        {
            var file = TwoNotesFile();
            string before = Signature(file);
            Assert.AreEqual(0, MelodyTrackComposer.ApplyGlideFromFile(file, null, 3));
            Assert.AreEqual(0, MelodyTrackComposer.ApplyGlideFromFile(file, new MelodyGlideSettings(), 3));
            Assert.AreEqual(before, Signature(file));
        }

        [Test]
        public void FromFile_Connected_BendsOnTheTrackChannel_NotesKept()
        {
            var file = TwoNotesFile();   // 96 ticks per quarter (DryWetMidi default)
            var s = new MelodyGlideSettings { mode = MelodyGlideSettings.GlideMode.Connected };
            Assert.AreEqual(1, MelodyTrackComposer.ApplyGlideFromFile(file, s, 3));

            var all = Flatten(file);
            var bends = all.Where(x => x.ev is PitchBendEvent).ToList();
            Assert.Greater(bends.Count, 1);
            Assert.AreEqual(480, bends[0].tick);                                   // at the second note's onset
            Assert.Less((int)((PitchBendEvent)bends[0].ev).PitchValue, 8192);      // starts below (60 -> 62)
            Assert.AreEqual(8192, (int)((PitchBendEvent)bends[bends.Count - 1].ev).PitchValue);
            Assert.AreEqual(480 + 14, bends[bends.Count - 1].tick);                // 0.15 beats = 14 ticks
            Assert.IsTrue(bends.All(b => (int)((PitchBendEvent)b.ev).Channel == 3));
            Assert.AreEqual(2, all.Count(x => x.ev is NoteOnEvent));
            Assert.AreEqual(2, all.Count(x => x.ev is NoteOffEvent));
        }
    }
}
#endif
