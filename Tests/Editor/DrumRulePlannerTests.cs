#if UNITY_EDITOR
// MGP-DRUM-RULE-1 (CUENTA-1) — the drums copy the count of the mathematical singing and answer in its breaths.
using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.Standards;
using MidiGenPlay;
using MidiGenPlay.Composition;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;
using TimeSignature = MidiGenPlay.MusicTheory.MusicTheory.TimeSignature;
using DHit = MidiGenPlay.Composition.DrumFillPlanner.Hit;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;

namespace MidiGenPlay.Tests.Editor
{
    public class DrumRulePlannerTests
    {
        private const GeneralMidiPercussion K = GeneralMidiPercussion.BassDrum1, S = GeneralMidiPercussion.ElectricSnare,
            Hat = GeneralMidiPercussion.ClosedHiHat;
        private static readonly double[] Count = { 0, 0.75, 1.5, 2.5, 3.25 };

        private static List<DHit> Groove(int bars)
        {
            var l = new List<DHit>();
            for (int b = 0; b < bars; b++)
            {
                l.Add(DrumPushPlanner.MakeHit(K, b * 4, 100, 4)); l.Add(DrumPushPlanner.MakeHit(K, b * 4 + 2, 100, 4));
                l.Add(DrumPushPlanner.MakeHit(S, b * 4 + 1, 100, 4)); l.Add(DrumPushPlanner.MakeHit(S, b * 4 + 3, 100, 4));
                for (int e = 0; e < 8; e++) l.Add(DrumPushPlanner.MakeHit(Hat, b * 4 + e * 0.5, 80, 4));
            }
            return l;
        }

        private static double[] At(IEnumerable<DHit> h, GeneralMidiPercussion i, int bar) =>
            h.Where(x => x.instrument == i && x.Beat >= bar * 4 && x.Beat < bar * 4 + 4).Select(x => x.Beat - bar * 4).ToArray();

        [Test]
        public void TheKick_IsTheCountOfTheVoice_AndNothingElseMoves()
        {
            var g = Groove(8);
            var h = DrumRulePlanner.Apply(g, new[] { 3, 7 }, 8, false, null);
            for (int b = 0; b < 8; b++) Assert.That(At(h, K, b), Is.EqualTo(Count), $"bar {b}");
            Assert.That(h.Where(x => x.instrument != K).Select(x => (x.instrument, x.Beat, x.velocity)),
                Is.EquivalentTo(g.Where(x => x.instrument != K).Select(x => (x.instrument, x.Beat, x.velocity))));
            Assert.That(g, Is.EqualTo(Groove(8)), "the input is not mutated");

            int[] major = { 0, 2, 4, 5, 7, 9, 11 };
            var voice = P.Plan(new P.Settings { figure = P.Figure.Rule }, 7, 8, major, (bar, beat) => 0);
            foreach (var n in voice) Assert.That(h.Any(x => x.instrument == K && System.Math.Abs(x.Beat - n.beat) < 1e-6), $"a kick under the note at {n.beat}");
        }

        [Test]
        public void TheAnswer_FillsOnlyTheBreath()
        {
            var h = DrumRulePlanner.Apply(Groove(8), new[] { 3, 7 }, 8, true, null);
            foreach (int b in new[] { 3, 7 })
            {
                Assert.That(At(h, K, b), Is.EqualTo(new[] { 0, 0.75, 1.5, 3.75 }), $"bar {b}");
                Assert.That(At(h, S, b), Is.EqualTo(new[] { 1, 2.5, 2.75, 3, 3.25, 3.5 }));
                Assert.That(At(h, Hat, b).Max(), Is.EqualTo(2), "the groove leaves");
            }
            foreach (int b in new[] { 0, 1, 2, 4, 5, 6 }) Assert.That(At(h, K, b), Is.EqualTo(Count), $"bar {b}");
        }

        [Test]
        public void AFill_KeepsItsOwnKicks()
        {
            var fills = new List<DrumFillPlanner.FillChoice> { new DrumFillPlanner.FillChoice { measure = 1, startBeat = 2 } };
            var h = DrumRulePlanner.Apply(Groove(2), new[] { 1 }, 2, false, fills);
            Assert.That(At(h, K, 1), Is.EqualTo(new[] { 0, 0.75, 1.5, 2 }));
        }

        [Test]
        public void TheStops_AreTheOnesTheVoiceSings()
        {
            int[] major = { 0, 2, 4, 5, 7, 9, 11 };
            foreach (bool fit in new[] { false, true })
                foreach (int phrase in new[] { 1, 2, 3, 4, 8 })
                    foreach (int bars in new[] { 1, 2, 3, 4, 5, 6, 8, 9, 10, 12, 16 })
                    {
                        var s = new P.Settings { figure = P.Figure.Rule, phraseBars = phrase, fitLength = fit };
                        var ends = P.Plan(s, 7, bars, major, (bar, beat) => 0).Where(n => n.phraseEnd).Select(n => n.bar);
                        Assert.That(P.RuleStopBars(s, bars), Is.EqualTo(ends), $"phrase {phrase} bars {bars} fit {fit}");
                    }
        }

        // ---- through the composer ----

        private readonly List<Object> _made = new List<Object>();
        private T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); _made.Add(o); return o; }
        [TearDown] public void Clean() { foreach (var o in _made) if (o != null) Object.DestroyImmediate(o); _made.Clear(); }

        private SongConfig.PartConfig Part(P.Figure figure, TimeSignature ts = TimeSignature.FourFour)
        {
            var melody = Make<MelodyCardConfigSO>();
            melody.melodyMode = MelodyCardConfigSO.MelodyMode.Figure;
            melody.figureSettings = new P.Settings { figure = figure };
            return new SongConfig.PartConfig
            {
                Name = "A", Measures = 8, TimeSignature = ts,
                Tracks = new List<SongConfig.PartConfig.TrackConfig>
                {
                    new SongConfig.PartConfig.TrackConfig { Role = TrackRole.Melody, MusicianId = "zig",
                        Parameters = new TrackParameters { Style = melody } },
                },
            };
        }

        [Test]
        public void OnlyAVoiceThatSingsByTheRule_InFourFour_IsFollowed()
        {
            Assert.That(DrumRulePlanner.StopBarsOf(Part(P.Figure.Rule)), Is.EqualTo(new[] { 3, 7 }));
            Assert.That(DrumRulePlanner.StopBarsOf(Part(P.Figure.Wave)), Is.Null);
            Assert.That(DrumRulePlanner.StopBarsOf(Part(P.Figure.Rule, TimeSignature.FiveFour)), Is.Null);
            Assert.That(Make<RhythmCardConfigSO>().followRule, Is.EqualTo(DrumRuleFollow.Off), "off by default");
        }

        private MidiFile Drums(DrumRuleFollow follow, P.Figure figure)
        {
            var card = Make<RhythmCardConfigSO>();
            card.followRule = follow;
            card.fillEveryNMeasures = 4;
            var part = Part(figure);
            part.Tracks[0].Instrument = Dbg1Fixtures.Instrument();
            part.Tracks.Add(new SongConfig.PartConfig.TrackConfig
            {
                Role = TrackRole.Rhythm, MusicianId = Dbg1Fixtures.Musician, PercussionInstrument = Dbg1Fixtures.Kit(),
                Parameters = new TrackParameters { Pattern = Dbg1Fixtures.DrumPattern("Cuenta"), Style = card },
            });
            var dbgPart = Dbg1Fixtures.Part(part.Tracks.ToArray());
            dbgPart.Measures = 8;
            var r = Dbg1Fixtures.Render(Dbg1Fixtures.OrchestratorWithRhythm(Dbg1Fixtures.Settings()), dbgPart, null, seed: 7);
            return r.stemsByMusician[new MusicianTrackKey(Dbg1Fixtures.Musician, TrackRole.Rhythm)];
        }

        [Test]
        public void InASong_TheCountSounds_AndWithoutTheRuleNothingChanges()
        {
            var off = Dbg1Fixtures.Fnv(Drums(DrumRuleFollow.Off, P.Figure.Rule));
            Assert.That(Dbg1Fixtures.Fnv(Drums(DrumRuleFollow.CountAndAnswer, P.Figure.Wave)),
                Is.EqualTo(Dbg1Fixtures.Fnv(Drums(DrumRuleFollow.Off, P.Figure.Wave))), "no rule: the card's own drums, byte for byte");
            var on = Drums(DrumRuleFollow.CountAndAnswer, P.Figure.Rule);
            Assert.That(Dbg1Fixtures.Fnv(on), Is.Not.EqualTo(off));

            Assert.That(Dbg1Fixtures.Kit().TryGetMappedNote(GeneralMidiPercussion.AcousticBassDrum, out var kick), Is.True);
            double ppq = ((Melanchall.DryWetMidi.Core.TicksPerQuarterNoteTimeDivision)on.TimeDivision).TicksPerQuarterNote;
            var kicks = on.GetNotes().Where(n => n.NoteNumber == kick.NoteNumber).Select(n => n.Time / ppq).OrderBy(x => x).ToList();
            var expected = Enumerable.Range(0, 8).SelectMany(b =>
                (b % 4 == 3 ? new[] { 0, 0.75, 1.5, 3.75 } : Count).Select(c => b * 4 + c)).ToList();
            Assert.That(kicks.Count, Is.EqualTo(expected.Count));
            for (int i = 0; i < kicks.Count; i++) Assert.That(kicks[i], Is.EqualTo(expected[i]).Within(0.02), $"kick {i}");
        }
    }
}
#endif
