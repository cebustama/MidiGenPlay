#if UNITY_EDITOR
// MGP-BASS-RULE-1 (CANON-1) — the bass follows the mathematical singing: canon, answer, and the chords' floor.
using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using MidiGenPlay;
using MidiGenPlay.Composition;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;
using TimeSignature = MidiGenPlay.MusicTheory.MusicTheory.TimeSignature;
using BNote = MidiGenPlay.Composition.BassAnswerPlanner.BNote;
using B = MidiGenPlay.Composition.BassRulePlanner;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;

namespace MidiGenPlay.Tests.Editor
{
    public class BassRulePlannerTests
    {
        private static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };

        private static readonly System.Func<double, B.Harmony> InC = _ => new B.Harmony(0, new[] { 0, 4, 7 });

        private static List<BNote> Voice(int root = 60, int burst = 0) =>
            P.Plan(new P.Settings { figure = P.Figure.Rule, ruleStep = 2, ruleBurst = burst }, 7, 8, Major, (bar, beat) => 0)
             .Select(n => new BNote { s = n.beat, d = n.dur, m = P.DegreeToMidi(Major, root, n.degree), v = n.velocity }).ToList();

        [Test]
        public void TheCanon_IsTheVoiceOneBarLater_ByWholeOctaves()
        {
            foreach (int burst in new[] { 0, 3 })
                foreach (int root in Enumerable.Range(55, 12))
                {
                    var voice = Voice(root, burst);
                    var canon = B.Canon(voice, 32, 4, _ => new B.Harmony(root % 12, new[] { root % 12 }), 28, 59, false);
                    var expected = voice.Where(n => n.s + 4 < 32).ToList();
                    Assert.That(canon.Skip(1).Select(n => n.s), Is.EqualTo(expected.Select(n => n.s + 4)));
                    var shifts = canon.Skip(1).Zip(expected, (c, v) => v.m - c.m).Distinct().ToList();
                    Assert.That(shifts.Count, Is.EqualTo(1), "one shift: the contour never folds");
                    Assert.That(shifts[0] % 12, Is.EqualTo(0));
                    Assert.That(canon.Min(n => n.m), Is.InRange(28, 39));
                    Assert.That(canon.All(n => n.d > 0 && n.s + n.d <= 32), Is.True);
                    Assert.That(canon[0].s, Is.EqualTo(0));
                    Assert.That(canon[0].d, Is.EqualTo(3.8).Within(1e-9), "bar 1 is held: nobody has sung yet");
                }
        }

        [Test]
        public void TheCanon_GoesUp_OnlyIfItFits()
        {
            var voice = Voice();
            var low = B.Canon(voice, 32, 4, InC, 28, 59, false);
            Assert.That(B.Canon(voice, 32, 4, InC, 28, 72, true).Select(n => n.m), Is.EqualTo(low.Select(n => n.m + 12)));
            Assert.That(B.Canon(voice, 32, 4, InC, 28, 50, true).Select(n => n.m), Is.EqualTo(low.Select(n => n.m)));
        }

        // ---- MGP-BASS-RULE-2 (ear page research/2026-12-26-banda-regla-3-pruebas) ----

        /// <summary>The page's ground: four bars of C and four of A minor.</summary>
        private static B.Harmony Page(double beat) => beat < 16 ? new B.Harmony(0, new[] { 0, 4, 7 }) : new B.Harmony(9, new[] { 9, 0, 4 });

        [Test]
        public void AvoidingClashes_LeavesNone_AndKeepsTheRhythm()
        {
            foreach (double delay in new[] { 2d, 4, 8 })
                foreach (int burst in new[] { 0, 3 })
                {
                    var literal = B.Canon(Voice(60, burst), 32, delay, Page, 28, 59, true);
                    var clean = B.Canon(Voice(60, burst), 32, delay, Page, 28, 59, true, true, new[] { 0d, 16 });
                    Assert.That(clean.Select(n => n.s), Is.EqualTo(literal.Select(n => n.s)));
                    Assert.That(literal.Any(n => Page(n.s).Clashes(n.m)), Is.True, "there was something to fix");
                    foreach (var n in clean)
                    {
                        Assert.That(n.m, Is.InRange(28, 59));
                        Assert.That(n.d, Is.GreaterThan(0));
                        for (double t = n.s; t < n.s + n.d; t += 0.05) Assert.That(Page(t).Clashes(n.m), Is.False, $"{delay} {burst} {n.s}");
                    }
                    Assert.That(clean.Zip(literal, (c, l) => c.m == l.m || Page(l.s).Clashes(l.m)).All(x => x), Is.True, "only the clashes move");
                }
        }

        [Test]
        public void AChordsOwnSeventh_IsNoClash()
        {
            Assert.That(new B.Harmony(0, new[] { 0, 4, 7 }).Clashes(47), Is.True);
            Assert.That(new B.Harmony(0, new[] { 0, 4, 7, 11 }).Clashes(47), Is.False);
        }

        [Test]
        public void TheSecondVoice_IsTheSameLineLater()
        {
            var voice = Voice();
            foreach (double delay in new[] { 2d, 4 })
            {
                var second = B.SecondVoice(voice, 32, delay, 0, 127);
                var expected = voice.Where(n => n.s + delay < 32 - 0.125).ToList();
                Assert.That(second.Select(n => (n.s, n.m)), Is.EqualTo(expected.Select(n => (n.s + delay, n.m))));
                Assert.That(second.All(n => n.d > 0 && n.s + n.d <= 32), Is.True);
            }
            Assert.That(B.SecondVoice(voice, 32, 4, 0, 65).Zip(B.SecondVoice(voice, 32, 4, 0, 127), (a, b) => b.m - a.m), Is.All.EqualTo(12));
        }

        [Test]
        public void TheMirror_IsThePagesOne_AndWaits()
        {
            // the page: degree g becomes 11 - g, so C E G B D is answered by G' E' C' A F'
            var m = B.Mirror(Voice(), 0, 0, Major, 0, 127);
            Assert.That(m.Take(5).Select(n => n.m), Is.EqualTo(new[] { 79, 76, 72, 69, 77 }));
            Assert.That(m.Select(n => (n.s, n.d)), Is.EqualTo(Voice().Select(n => (n.s, n.d))));
            Assert.That(B.MirrorFrom(RuleMirror.Off, 8), Is.LessThan(0));
            Assert.That(new[] { RuleMirror.WholePart, RuleMirror.SecondBar, RuleMirror.SecondHalf }.Select(x => B.MirrorFrom(x, 8)), Is.EqualTo(new[] { 0d, 4, 16 }));
            Assert.That(B.Mirror(Voice(), 16, 0, Major, 0, 127).Min(n => n.s), Is.EqualTo(16));
            Assert.That(B.Mirror(Voice(), -1, 0, Major, 0, 127), Is.Empty);
        }

        [Test]
        public void TheAnswer_RunsInTheBreath_AndLandsOnTheChord()
        {
            var card = Enumerable.Range(0, 8).Select(b => new BNote { s = b * 4, d = 4, m = 36, v = 96, src = b }).ToList();
            var r = B.Answer(card, new[] { 3, 7 }, 32, 0, Major, 2, beat => beat < 16 ? 0 : 9, 28, 59);
            foreach (int bar in new[] { 3, 7 })
            {
                var a = r.Where(n => n.ans && (int)(n.s / 4) == bar).ToList();
                Assert.That(a.Select(n => n.s - bar * 4), Is.EqualTo(new[] { 2.5, 2.75, 3, 3.25, 3.5, 3.75 }).Within(1e-9));
                // the page: 5th, 7th, 2nd, 4th, 6th and home (the root of the chord: C, then A)
                Assert.That(a.Select(n => n.m - 36), Is.EqualTo(new[] { 7, 11, 2, 5, 9, bar == 3 ? 0 : 9 }));
                Assert.That(r.Single(n => n.src == bar).d, Is.EqualTo(2.45).Within(1e-9), "the long note makes room");
            }
            Assert.That(r.Where(n => n.src >= 0 && n.src % 4 != 3).All(n => n.d == 4), Is.True);
            Assert.That(card.All(n => n.d == 4), Is.True, "the input is not mutated");
        }

        [Test]
        public void APushedNote_WaitsForItsBar()
        {
            var card = new List<BNote>
            {
                new BNote { s = 12, d = 3.5, m = 36, src = 0 }, new BNote { s = 15.5, d = 4.5, m = 41, src = 1 },
            };
            var r = B.Answer(card, new[] { 3 }, 32, 0, Major, 2, beat => 0, 28, 59);
            var pushed = r.Single(n => n.src == 1);
            Assert.That((pushed.s, pushed.d), Is.EqualTo((16d, 4d)));
            card.Add(new BNote { s = 16, d = 1, m = 41, src = 2 });
            Assert.That(B.Answer(card, new[] { 3 }, 32, 0, Major, 2, beat => 0, 28, 59).Any(n => n.src == 1), Is.False, "that bar already has its note");
        }

        [Test]
        public void WhenItAnswers_TheCardOrTheLevel()
        {
            var stops = new[] { 3, 7 };
            Assert.That(B.AnswerBars(BassRuleFollow.Off, stops, BandConnection.ByCards), Is.Empty);
            Assert.That(B.AnswerBars(BassRuleFollow.Answer, stops, BandConnection.ByCards), Is.EqualTo(stops));
            Assert.That(B.AnswerBars(BassRuleFollow.Off, stops, BandConnection.AtLeastListening), Is.Empty);
            Assert.That(B.AnswerBars(BassRuleFollow.Off, stops, BandConnection.AtLeastConversation), Is.EqualTo(stops));
            Assert.That(B.AnswerBars(BassRuleFollow.Off, stops, BandConnection.AtLeastEcho), Is.EqualTo(stops));
            Assert.That(B.AnswerBars(BassRuleFollow.Answer, stops, BandConnection.AtLeastConversation), Is.EqualTo(stops), "a level only adds");
            Assert.That(B.AnswerBars(BassRuleFollow.Canon, stops, BandConnection.AtLeastEcho), Is.Empty, "a canon already fills the breath");
            Assert.That(B.AnswerBars(BassRuleFollow.Answer, null, BandConnection.Echo), Is.Empty);
        }

        [Test]
        public void TheFloor_IsEachRoot_StruckEveryBar()
        {
            var f = B.Floor(new[] { (0d, 8d, 0), (8d, 10d, 7), (10d, 12d, 6) }, 0);
            Assert.That(f.Select(n => n.s), Is.EqualTo(new[] { 0d, 4, 8, 10 }));
            Assert.That(f.Select(n => n.m), Is.EqualTo(new[] { 36, 36, 31, 42 }));
            Assert.That(f.Zip(f.Skip(1), (a, b) => a.s + a.d < b.s).All(x => x), Is.True, "no overlaps");
            Assert.That(B.Floor(new[] { (0d, 4d, 0) }, 40)[0].m, Is.EqualTo(48), "the instrument's lowest note rules");
        }

        // ---- through the orchestrator ----

        private readonly List<Object> _made = new List<Object>();
        private T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); _made.Add(o); return o; }
        [TearDown] public void Clean() { foreach (var o in _made) if (o != null) Object.DestroyImmediate(o); _made.Clear(); }

        private SongConfig.PartConfig Part(BassRuleFollow follow, P.Figure figure = P.Figure.Rule, bool floor = true,
            BandConnection level = BandConnection.ByCards, TimeSignature ts = TimeSignature.FourFour)
        {
            var melody = Make<MelodyCardConfigSO>();
            melody.melodyMode = MelodyCardConfigSO.MelodyMode.Figure;
            melody.figureSettings = new P.Settings { figure = figure, ruleStep = 2 };
            var bass = Make<BasslineCardConfigSO>();
            bass.followRule = follow;
            bass.canonChordsTakeFloor = floor;
            bass.canonAvoidClashes = false;   // the line as sung: its own test covers the rest
            var inst = Dbg1Fixtures.Instrument();
            var part = Dbg1Fixtures.Part(
                Dbg1Fixtures.Track(TrackRole.Bassline, inst, style: bass, musicianId: "con"),   // before the voice in the list
                Dbg1Fixtures.Track(TrackRole.Melody, inst, style: melody, musicianId: "zig"),
                Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: Dbg1Fixtures.Progression("P",
                    (ScaleDegree.Tonic, ChordQuality.Major)), musicianId: "sib"));
            part.Measures = 8;
            part.TimeSignature = ts;
            part.Connection = level;
            return part;
        }

        private static Dictionary<TrackRole, MidiFile> Stems(SongConfig.PartConfig part) =>
            Dbg1Fixtures.Render(Dbg1Fixtures.Orchestrator(Dbg1Fixtures.Settings()), part)
                .stemsByMusician.ToDictionary(k => k.Key.Role, k => k.Value);

        private static List<(double s, int m)> Notes(MidiFile f)
        {
            double ppq = ((TicksPerQuarterNoteTimeDivision)f.TimeDivision).TicksPerQuarterNote;
            return f.GetNotes().OrderBy(n => n.Time).Select(n => (System.Math.Round(n.Time / ppq, 1), (int)n.NoteNumber)).ToList();
        }

        [Test]
        public void InASong_TheBassSingsTheVoiceOneBarLater_WhateverTheListOrder()
        {
            var s = Stems(Part(BassRuleFollow.Canon));
            var voice = Notes(s[TrackRole.Melody]).Where(n => n.s < 27.9).ToList();
            var bass = Notes(s[TrackRole.Bassline]).Where(n => n.s > 3.9).ToList();
            Assert.That(bass.Count, Is.EqualTo(voice.Count));
            Assert.That(bass.Zip(voice, (b, v) => System.Math.Abs(b.s - 4 - v.s) < 0.11 && (v.m - b.m) % 12 == 0).All(x => x), Is.True);
        }

        [Test]
        public void InASong_TheThreeEntries_AndTheMirror()
        {
            foreach (var entry in new[] { RuleEntry.OneBar, RuleEntry.HalfBar })
            {
                var part = Part(BassRuleFollow.Canon);
                var second = Make<HarmonyCardConfigSO>();
                second.ruleCanon = true; second.ruleEntry = entry;
                part.Tracks.Add(Dbg1Fixtures.Track(TrackRole.Harmony, Dbg1Fixtures.Instrument(), style: second, musicianId: "zig"));
                var sibi = Make<BackingCardConfigSO>();
                sibi.ruleMirror = RuleMirror.SecondHalf;
                part.Tracks[2].Parameters.Style = sibi;
                double step = B.BeatsOf(entry);
                Assert.That(B.BassDelay(part, (BasslineCardConfigSO)part.Tracks[0].Parameters.Style), Is.EqualTo(2 * step));

                var s = Stems(part);
                var voice = Notes(s[TrackRole.Melody]);
                var late = Notes(s[TrackRole.Harmony]);
                Assert.That(late.Zip(voice, (l, v) => System.Math.Abs(l.s - step - v.s) < 0.11 && l.m == v.m).All(x => x), Is.True);
                Assert.That(late.Count, Is.EqualTo(voice.Count(n => n.s + step < 31.8)));

                var with = Notes(s[TrackRole.Backing]);
                sibi.ruleMirror = RuleMirror.Off;
                var without = Notes(Stems(part)[TrackRole.Backing]);
                var added = with.Except(without).ToList();
                Assert.That(added, Is.Not.Empty);
                Assert.That(added.Min(n => n.s), Is.GreaterThanOrEqualTo(16));
            }
        }

        [Test]
        public void ANewVoiceOption_WithoutTheRule_ChangesNothing()
        {
            var part = Part(BassRuleFollow.Off, P.Figure.Wave);
            var sibi = Make<BackingCardConfigSO>();
            part.Tracks[2].Parameters.Style = sibi;
            Assert.That(sibi.ruleMirror, Is.EqualTo(RuleMirror.Off), "off by default");
            var before = Dbg1Fixtures.Fnv(Stems(part)[TrackRole.Backing]);
            sibi.ruleMirror = RuleMirror.WholePart;
            Assert.That(Dbg1Fixtures.Fnv(Stems(part)[TrackRole.Backing]), Is.EqualTo(before));
            Assert.That(Make<HarmonyCardConfigSO>().ruleCanon, Is.False, "off by default");
        }

        [Test]
        public void InASong_TheChordsCoverTheFloor_OnlyUnderACanon()
        {
            var with = Notes(Stems(Part(BassRuleFollow.Canon))[TrackRole.Backing]);
            var without = Stems(Part(BassRuleFollow.Canon, floor: false))[TrackRole.Backing];
            Assert.That(with.Count(n => n.m == 36), Is.EqualTo(8), "the root of each bar, down low");
            Assert.That(Dbg1Fixtures.Fnv(without), Is.EqualTo(Dbg1Fixtures.Fnv(Stems(Part(BassRuleFollow.Off))[TrackRole.Backing])));
            Assert.That(Dbg1Fixtures.Fnv(Stems(Part(BassRuleFollow.Answer))[TrackRole.Backing]), Is.EqualTo(Dbg1Fixtures.Fnv(without)));
        }

        [Test]
        public void WithoutAVoiceThatSingsByTheRule_NothingChanges()
        {
            ulong Bass(SongConfig.PartConfig p) => Dbg1Fixtures.Fnv(Stems(p)[TrackRole.Bassline]);
            foreach (var follow in new[] { BassRuleFollow.Answer, BassRuleFollow.Canon })
            {
                Assert.That(Bass(Part(follow, P.Figure.Wave)), Is.EqualTo(Bass(Part(BassRuleFollow.Off, P.Figure.Wave))), $"{follow}");
                Assert.That(Bass(Part(follow)), Is.Not.EqualTo(Bass(Part(BassRuleFollow.Off))), $"{follow}");
                Assert.That(B.Follows(Part(follow, ts: TimeSignature.FiveFour), Part(follow).Tracks[0]), Is.False, "4/4 only");
            }
            Assert.That(Make<BasslineCardConfigSO>().followRule, Is.EqualTo(BassRuleFollow.Off), "off by default");
        }

        [Test]
        public void ALevel_MakesAnyBassAnswer()
        {
            int Runs(BandConnection level, int bar) => Notes(Stems(Part(BassRuleFollow.Off, level: level))[TrackRole.Bassline])
                .Count(n => n.s > bar * 4 + 2.4 && n.s < bar * 4 + 3.95);
            Assert.That((Runs(BandConnection.Conversation, 3), Runs(BandConnection.Conversation, 7)), Is.EqualTo((6, 6)));
            Assert.That((Runs(BandConnection.Echo, 3), Runs(BandConnection.Echo, 7)), Is.EqualTo((6, 6)));
        }
    }
}
#endif
