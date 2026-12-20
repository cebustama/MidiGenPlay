// MGP-HARM-LEVEL-1 (V3) — the Unity side: ProgressionLevelApply on ChordProgressionData and the part.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using MidiGenPlay.Composition;
using static MidiGenPlay.MusicTheory.MusicTheory;
using A = MidiGenPlay.Composition.ProgressionLevelArranger;

namespace MidiGenPlay.Tests.Editor
{
    public class ProgressionLevelApplyTests
    {
        readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void Cleanup() { foreach (var o in _made) if (o != null) Object.DestroyImmediate(o); _made.Clear(); }

        ChordProgressionData Axis()
        {
            var p = ScriptableObject.CreateInstance<ChordProgressionData>(); _made.Add(p);
            p.name = "Axis"; p.TimeSignature = TimeSignature.FourFour; p.Measures = 8; p.subdivisions = 4;
            (ScaleDegree d, ChordQuality q)[] cs = { (ScaleDegree.Tonic, ChordQuality.Major), (ScaleDegree.Dominant, ChordQuality.Major),
                (ScaleDegree.Submediant, ChordQuality.Minor), (ScaleDegree.Subdominant, ChordQuality.Major) };
            for (int i = 0; i < cs.Length; i++)
                p.events.Add(new ChordProgressionData.ChordEvent { startStep = i * 32, lengthSteps = 32, degree = cs[i].d, quality = cs[i].q, velocity = 80 });
            return p;
        }

        static SongConfig.PartConfig Part(int measures, int intensity) => new SongConfig.PartConfig
        {
            Name = "A", Tonality = Tonality.Ionian, TimeSignature = TimeSignature.FourFour, Measures = measures,
            HarmonicLevel = intensity < 0 ? null : new HarmonicLevelSettings { intensity = intensity },
        };

        ChordProgressionData Track(ChordProgressionData p) { _made.Add(p); return p; }

        [Test]
        public void QualityAndModeEnums_MatchTheEngineOnes()
        {
            Assert.AreEqual(System.Enum.GetNames(typeof(ChordQuality)).Length, System.Enum.GetNames(typeof(A.Q)).Length);
            (A.Q a, ChordQuality b)[] pairs =
            {
                (A.Q.Maj, ChordQuality.Major), (A.Q.Min, ChordQuality.Minor), (A.Q.Dim, ChordQuality.Diminished), (A.Q.Aug, ChordQuality.Augmented),
                (A.Q.Maj7, ChordQuality.Major7), (A.Q.M7, ChordQuality.Minor7), (A.Q.Dom7, ChordQuality.Dominant7), (A.Q.HDim7, ChordQuality.HalfDiminished7),
                (A.Q.Dim7, ChordQuality.Diminished7), (A.Q.Sus2, ChordQuality.Sus2), (A.Q.Sus4, ChordQuality.Sus4), (A.Q.Maj6, ChordQuality.Major6),
                (A.Q.M6, ChordQuality.Minor6), (A.Q.Dom7Sus4, ChordQuality.Dominant7sus4), (A.Q.Dom9, ChordQuality.Dominant9), (A.Q.Maj9, ChordQuality.Major9),
                (A.Q.M9, ChordQuality.Minor9), (A.Q.M11, ChordQuality.Minor11),
            };
            foreach (var (a, b) in pairs) Assert.AreEqual((int)b, (int)a, a + " = " + b);
            foreach (Tonality t in System.Enum.GetValues(typeof(Tonality))) Assert.AreEqual(t.ToString(), ((A.Mode)(int)t).ToString());
        }

        [Test]
        public void Off_ReturnsTheSameReference()
        {
            var p = Axis();
            Assert.AreSame(p, ProgressionLevelApply.Apply(p, Part(8, -1)), "no settings");
            Assert.AreSame(p, ProgressionLevelApply.Apply(p, Part(8, 0)), "intensity 0");
            Assert.AreSame(p, ProgressionLevelApply.Apply(p, null));
            Assert.IsNull(ProgressionLevelApply.Apply(null, Part(8, 2)));
        }

        [Test]
        public void Level2_TwoLaps_WritesBothLaps_AndLeavesTheAssetAlone()
        {
            var p = Axis();
            var got = Track(ProgressionLevelApply.Apply(p, Part(16, 2)));
            Assert.AreNotSame(p, got); Assert.AreEqual("Axis", got.name);
            Assert.AreEqual(16, got.Measures); Assert.IsTrue(got.harmonicLevelApplied);
            Assert.AreEqual(4, p.events.Count); Assert.AreEqual(8, p.Measures); Assert.AreEqual(ChordQuality.Major, p.events[0].quality);
            var exp = new (int, int, ScaleDegree, ChordQuality)[]
            {
                (0, 32, ScaleDegree.Tonic, ChordQuality.Major7), (32, 32, ScaleDegree.Dominant, ChordQuality.Dominant7),
                (64, 32, ScaleDegree.Submediant, ChordQuality.Minor7), (96, 32, ScaleDegree.Subdominant, ChordQuality.Major7),
                (128, 24, ScaleDegree.Tonic, ChordQuality.Major7), (152, 8, ScaleDegree.Supertonic, ChordQuality.Dominant7),
                (160, 32, ScaleDegree.Dominant, ChordQuality.Dominant7), (192, 32, ScaleDegree.Submediant, ChordQuality.Minor7),
                (224, 32, ScaleDegree.Subdominant, ChordQuality.Major7),
            };
            CollectionAssert.AreEqual(exp, got.events.Select(e => (e.startStep, e.lengthSteps, e.degree, e.quality)));
            // BAJO-NIVELES-1: only the ornament carries the mark the bass reads
            CollectionAssert.AreEqual(new[] { 152 }, got.events.Where(e => e.levelAdded).Select(e => e.startStep));
            Assert.IsFalse(p.events.Any(e => e.levelAdded), "the asset stays unmarked");
            Assert.IsTrue(got.events.All(e => e.velocity == 80));
            Assert.IsFalse(got.events[5].isDiatonic);
        }

        [Test]
        public void AlreadyArranged_IsNotArrangedAgain()
        {
            var once = Track(ProgressionLevelApply.Apply(Axis(), Part(16, 3)));
            Assert.AreSame(once, ProgressionLevelApply.Apply(once, Part(16, 3)));
        }

        [Test]
        public void TheArrangedClone_RemembersWhatItWasArrangedFrom()
        {
            // MGP-HARM-LEVEL-2: the readback carries the source; a copy of the arranged clone loses the mark.
            var p = Axis();
            var once = Track(ProgressionLevelApply.Apply(p, Part(16, 3)));
            Assert.AreSame(p, once.harmonicLevelSource);
            Assert.IsNull(p.harmonicLevelSource);
            var carried = Track(Object.Instantiate(once.harmonicLevelSource));
            var again = Track(ProgressionLevelApply.Apply(carried, Part(16, 3)));
            CollectionAssert.AreEqual(once.events.Select(e => (e.startStep, e.lengthSteps, e.degree, e.quality)),
                again.events.Select(e => (e.startStep, e.lengthSteps, e.degree, e.quality)));
        }

        [Test]
        public void CarriedHarmony_IsTheOneBeforeTheLevel_LoopAfterLoop()
        {
            // The host's jam recipe (Orchestration §5.8): impose what the last render carried.
            var prog = Dbg1Fixtures.Progression("Carry", (ScaleDegree.Tonic, ChordQuality.Major), (ScaleDegree.Subdominant, ChordQuality.Major));
            var orch = Dbg1Fixtures.Orchestrator(Dbg1Fixtures.Settings());
            var key = new MusicianTrackKey(Dbg1Fixtures.Musician, TrackRole.Backing);
            PatternDataSO imposed = prog;
            for (int loop = 0; loop < 3; loop++)
            {
                var part = Dbg1Fixtures.Part(Dbg1Fixtures.Track(TrackRole.Backing, Dbg1Fixtures.Instrument()));
                part.HarmonicLevel = new HarmonicLevelSettings { intensity = 6, lapOffset = loop };
                var render = Dbg1Fixtures.Render(orch, part, new Dictionary<MusicianTrackKey, PatternDataSO> { [key] = imposed });
                var carried = Track(render.sharedProgressionData);
                Assert.AreEqual("Carry", carried.name);
                CollectionAssert.AreEqual(prog.events.Select(e => (e.degree, e.quality)), carried.events.Select(e => (e.degree, e.quality)), "loop " + loop);
                imposed = carried;
            }
        }

        [Test]
        public void OneLapPerRender_UsesTheLapOffset()
        {
            // a host that renders an 8-bar loop at a time: loop 1 only colours, loop 2 gets the ornament
            var part = Part(8, 2);
            var lap1 = Track(ProgressionLevelApply.Apply(Axis(), part));
            Assert.AreEqual(8, lap1.Measures); Assert.AreEqual(4, lap1.events.Count);
            part.HarmonicLevel.lapOffset = 1; part.HarmonicLevel.turnaround = false;
            var lap2 = Track(ProgressionLevelApply.Apply(Axis(), part));
            Assert.AreEqual(5, lap2.events.Count);
            Assert.AreEqual((24, 8, ScaleDegree.Supertonic, ChordQuality.Dominant7),
                (lap2.events[1].startStep, lap2.events[1].lengthSteps, lap2.events[1].degree, lap2.events[1].quality));
        }

        [Test]
        public void Profile_ReplacesTheFactoryKnobs()
        {
            var prof = ScriptableObject.CreateInstance<HarmonicLevelProfileSO>(); _made.Add(prof);
            Assert.AreEqual(1, prof.level2.presupuesto); Assert.AreEqual(A.Color.Novenas, prof.level3.color);
            prof.level2.color = A.Color.Triadas; prof.level2.presupuesto = 0;
            var part = Part(8, 2); part.HarmonicLevel.profile = prof;
            var got = ProgressionLevelApply.Apply(Axis(), part); if (!ReferenceEquals(got, null)) _made.Add(got);
            CollectionAssert.AreEqual(new[] { ChordQuality.Major, ChordQuality.Major, ChordQuality.Minor, ChordQuality.Major }, got.events.Select(e => e.quality));
        }
    }
}
