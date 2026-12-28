#if UNITY_EDITOR
// V7x (MGP-BASS-ANSWER-1) — the bass answers the voice
// (Documentation~/research/2026-12-01-v7x-pruebas/decisiones.md).
//   1. Pure planner (BassAnswerPlanner, port of answer.js; the full parity is the
//      dotnet harness in …/2026-12-01-v7x-pruebas/paridad/, 8,100 cases).
//   2. The prepass: which melody cards leave turns.
//   3. Orchestrator: no turns = the bass is byte-identical whatever its block says;
//      turns + block Off = byte-identical; turns + block On = the bass answers in
//      bars 3–4 of each phrase and bars 1–2 keep the card's notes. Deterministic.
//   4. V7x on the melody side: the pushed note takes its attack.

using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using MidiGenPlay;
using MidiGenPlay.Composition;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;
using BA = MidiGenPlay.Composition.BassAnswerPlanner;
using L = MidiGenPlay.Composition.MelodyListenPlanner;

namespace MidiGenPlay.Tests.Editor
{
public class BassAnswerTests
{
    // ------------------------------------------------------------------
    // 1. planner
    // ------------------------------------------------------------------

    /// <summary>One whole note per bar on the root (C2 = 36), C major / A minor alternating.</summary>
    private static (List<BA.BNote> notes, BA.Context ctx) WholeNotes(int bars)
    {
        var notes = new List<BA.BNote>();
        var ctx = new BA.Context { bpb = 4, len = bars * 4 };
        for (int b = 0; b < bars; b++)
        {
            bool minor = b % 2 == 1;
            int root = minor ? 45 : 36;
            notes.Add(new BA.BNote { s = b * 4, d = 4, m = root, v = 96, src = b });
            ctx.chords.Add(new BA.Chord { start = b * 4, root = root, third = minor ? 3 : 4, fifth = 7, pc = root % 12 });
        }
        return (notes, ctx);
    }

    [Test]
    public void Arch_AnswersInBarsThreeAndFour_AndLeavesTheRest()
    {
        var (notes, ctx) = WholeNotes(8);
        var r = BA.Answer(notes, ctx, BA.Options.Default);
        var card = r.Where(n => !n.ans).ToList();
        var ans = r.Where(n => n.ans).ToList();
        Assert.That(card.Select(n => n.s), Is.EqualTo(new double[] { 0, 4, 16, 20 }), "bars 1–2 of each phrase keep the card's note");
        Assert.That(card.All(n => n.d == 4 && n.v == 96), Is.True);
        Assert.That(ans.Count, Is.EqualTo(32), "eight eighths in each of the four answer bars");
        Assert.That(ans.All(n => (int)System.Math.Floor(n.s / 4 + 1e-9) % 4 >= 2), Is.True);
        // bar 3 (C major, root 36): root, 3rd, 5th, octave, 5th, 3rd, root, 5th below
        Assert.That(ans.Take(8).Select(n => n.m), Is.EqualTo(new[] { 36, 40, 43, 48, 43, 40, 36, 31 }));
        // bar 4 (A minor, root 45): the minor third
        Assert.That(ans.Skip(8).Take(8).Select(n => n.m), Is.EqualTo(new[] { 45, 48, 52, 57, 52, 48, 45, 40 }));
        Assert.That(ans.Take(2).Select(n => n.v), Is.EqualTo(new[] { 110, 94 }), "on the beat / off the beat");
    }

    [Test]
    public void Walk_ApproachesTheNextRootByAHalfStep()
    {
        var (notes, ctx) = WholeNotes(8);
        var o = BA.Options.Default; o.phrase = BA.Phrase.Walk;
        var ans = BA.Answer(notes, ctx, o).Where(n => n.ans).ToList();
        Assert.That(ans.Count, Is.EqualTo(16), "quarters");
        // bar 3 (C, 36) walks to A (45 folds to 33): root, 3rd, 5th, then a half step below A1
        Assert.That(ans.Take(4).Select(n => n.m), Is.EqualTo(new[] { 36, 40, 43, 32 }));
    }

    [Test]
    public void ACardNoteThatCrossesTheWindowIsCut()
    {
        var ctx = new BA.Context { bpb = 4, len = 16 };
        ctx.chords.Add(new BA.Chord { start = 0, root = 36, third = 4, fifth = 7, pc = 0 });
        var notes = new List<BA.BNote> { new BA.BNote { s = 0, d = 16, m = 36, v = 96, src = 0 } };
        var r = BA.Answer(notes, ctx, BA.Options.Default);
        var card = r.Single(n => !n.ans);
        Assert.That(card.d, Is.EqualTo(8).Within(1e-9));
        Assert.That(card.cut, Is.True);
        Assert.That(r.Count(n => n.ans), Is.EqualTo(16));
    }

    [Test]
    public void FirstBarOnly_YieldToFill_AndOctave()
    {
        var (notes, ctx) = WholeNotes(4);
        var o = BA.Options.Default; o.bars = 1;
        var r = BA.Answer(notes, ctx, o);
        Assert.That(r.Where(n => n.ans).All(n => n.s >= 8 && n.s < 12), Is.True, "only bar 3");
        Assert.That(r.Any(n => !n.ans && n.s == 12), Is.True, "bar 4 is the card's again");

        o = BA.Options.Default; o.fill = BA.FillMode.Rest;
        ctx.fills.Add(new BA.Fill { s = 14, e = 16 });
        Assert.That(BA.Answer(notes, ctx, o).Any(n => n.s >= 14), Is.False, "silent inside the fill");

        o.fill = BA.FillMode.Pedal;
        var pedal = BA.Answer(notes, ctx, o).Where(n => n.s >= 14).ToList();
        Assert.That(pedal.Count, Is.EqualTo(1), "one fixed note under the fill");
        Assert.That((pedal[0].s, pedal[0].d, pedal[0].m, pedal[0].v), Is.EqualTo((14.0, 2.0, 45, 94)), "the root of bar 4 (A), off-beat velocity");

        ctx.fills.Clear();
        o = BA.Options.Default; o.octave = 12;
        Assert.That(BA.Answer(notes, ctx, o).First(n => n.ans).m, Is.EqualTo(48));

        o.octaveFrom = 1;
        var split = BA.Answer(notes, ctx, o).Where(n => n.ans).ToList();
        Assert.That(split.First().m, Is.EqualTo(36), "bar 3 stays low");
        Assert.That(split.First(n => n.s >= 12).m, Is.EqualTo(57), "bar 4 goes an octave up");
    }

    [Test]
    public void Echo_RepeatsTheRhythmOfTheCall_OnChordTones_AndFallsBackToTheArch()
    {
        var (notes, ctx) = WholeNotes(4);
        var o = BA.Options.Default; o.phrase = BA.Phrase.Echo;
        Assert.That(BA.Answer(notes, ctx, o).Count(n => n.ans), Is.EqualTo(16), "no call = the arch");

        // the voice in bars 1–2: up, up, down, and a last note
        ctx.call.Add(new BA.BNote { s = 0, d = 1, m = 60, v = 90 });
        ctx.call.Add(new BA.BNote { s = 1.5, d = 0.5, m = 62, v = 120 });
        ctx.call.Add(new BA.BNote { s = 2, d = 2, m = 64, v = 60 });
        ctx.call.Add(new BA.BNote { s = 5, d = 1, m = 62, v = 90 });
        ctx.call.Add(new BA.BNote { s = 7, d = 3, m = 60, v = 90 });
        ctx.call.Add(new BA.BNote { s = 9, d = 1, m = 60, v = 90 });   // the voice in bar 3: not part of the call
        var ans = BA.Answer(notes, ctx, o).Where(n => n.ans).ToList();
        Assert.That(ans.Select(n => n.s), Is.EqualTo(new[] { 8, 9.5, 10, 13, 15 }), "the call's rhythm, two bars later");
        // bar 3 = C (36): root, 3rd, 5th; bar 4 = Am (45): down a step = the minor 3rd; the last closes on the root
        Assert.That(ans.Select(n => n.m), Is.EqualTo(new[] { 36, 40, 43, 48, 45 }));
        Assert.That(ans.Select(n => n.v), Is.EqualTo(new[] { 100, 120, 80, 100, 100 }), "the call's velocity (70..110) plus the gain");
        Assert.That(ans.Last().d, Is.EqualTo(1).Within(1e-9), "cut at the end of the window");
    }

    [Test]
    public void WithAPush_TheAnswerPushesToo_AndTheCardsPushedNoteRules()
    {
        var (_, ctx) = WholeNotes(8);
        // every change is pushed an eighth, except the first chord (as HarmonicRhythmPlanner)
        for (int b = 1; b < 8; b++) ctx.plan.Add(new BA.Step { nominal = b * 4, at = b * 4 - 0.5, ant = 0.5 });
        var notes = new List<BA.BNote>();
        for (int b = 0; b < 8; b++)
            notes.Add(new BA.BNote { s = b == 0 ? 0 : b * 4 - 0.5, d = 4, m = b % 2 == 1 ? 45 : 36, v = 96, src = b });
        var r = BA.Answer(notes, ctx, BA.Options.Default);
        var ans = r.Where(n => n.ans).ToList();
        Assert.That(ans[0].s, Is.EqualTo(7.5).Within(1e-9), "the answer starts on the pushed change");
        Assert.That(ans[0].push, Is.True);
        Assert.That(ans.Any(n => System.Math.Abs(n.s - 8) < 1e-9), Is.False, "nothing re-strikes the 1");
        Assert.That(ans.Any(n => n.s >= 15.5 - 1e-9 && n.s < 16), Is.False, "the window ends where the next chord sounds");
        Assert.That(r.Any(n => !n.ans && System.Math.Abs(n.s - 15.5) < 1e-9), Is.True, "the card's pushed note into bar 5 stays");
    }

    [Test]
    public void NotFourFour_ReturnsTheSameNotes()
    {
        var (notes, ctx) = WholeNotes(8);
        ctx.bpb = 3;
        var r = BA.Answer(notes, ctx, BA.Options.Default);
        Assert.That(r.Select(n => (n.s, n.d, n.m, n.v)), Is.EqualTo(notes.Select(n => (n.s, n.d, n.m, n.v))));
    }

    // ------------------------------------------------------------------
    // 2. the prepass
    // ------------------------------------------------------------------

    private static MelodyCardConfigSO Melody(bool listen, bool turns)
    {
        var c = ScriptableObject.CreateInstance<MelodyCardConfigSO>();
        c.melodyMode = MelodyCardConfigSO.MelodyMode.Figure;
        c.figureSeed = 7;
        c.listen.mode = listen ? MelodyListenSettings.ListenMode.On : MelodyListenSettings.ListenMode.Off;
        c.listen.turnsWithBass = turns;
        return c;
    }

    private static BasslineCardConfigSO Bass(System.Action<BassAnswerSettings> tweak = null)
    {
        var c = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
        c.answer.fills = BA.FillMode.Play;   // these tests count notes: no dependence on the fixture's fills
        tweak?.Invoke(c.answer);
        return c;
    }

    private static SongConfig.PartConfig PartWith(MelodyCardConfigSO melody, BasslineCardConfigSO bass)
    {
        var inst = Dbg1Fixtures.Instrument();
        var prog = Dbg1Fixtures.Progression("V7xProg",
            (ScaleDegree.Tonic, ChordQuality.Major), (ScaleDegree.Subdominant, ChordQuality.Major));
        var part = Dbg1Fixtures.Part(
            new SongConfig.PartConfig.TrackConfig
            {
                Role = TrackRole.Rhythm, MusicianId = "drummer", PercussionInstrument = Dbg1Fixtures.Kit(),
                Parameters = new TrackParameters { Pattern = Dbg1Fixtures.DrumPattern("V7xDrums") },
            },
            Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog),
            Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, style: bass, musicianId: "bassist"),
            Dbg1Fixtures.Track(TrackRole.Melody, inst, style: melody, musicianId: "singer"));
        part.Measures = 8;
        return part;
    }

    [Test]
    public void MelodyTurnsOf_OnlyAListeningFigureMelodyWithTurns()
    {
        Assert.That(SongOrchestrator.MelodyTurnsOf(PartWith(Melody(false, false), Bass())), Is.Null);
        Assert.That(SongOrchestrator.MelodyTurnsOf(PartWith(Melody(true, false), Bass())), Is.Null);
        Assert.That(SongOrchestrator.MelodyTurnsOf(PartWith(Melody(false, true), Bass())), Is.Null, "turns are inert while the mode is Off");
        var proc = Melody(true, true); proc.melodyMode = MelodyCardConfigSO.MelodyMode.Procedural;
        Assert.That(SongOrchestrator.MelodyTurnsOf(PartWith(proc, Bass())), Is.Null, "figure mode only");
        var t = SongOrchestrator.MelodyTurnsOf(PartWith(Melody(true, true), Bass()));
        Assert.That(t.HasValue, Is.True);
        Assert.That((t.Value.phraseBars, t.Value.from, t.Value.bars), Is.EqualTo((4, 2, 2)));
    }

    // ------------------------------------------------------------------
    // 3. orchestrator
    // ------------------------------------------------------------------

    private static PartRender Render(MelodyCardConfigSO melody, BasslineCardConfigSO bass)
        => Dbg1Fixtures.Render(Dbg1Fixtures.OrchestratorWithRhythm(Dbg1Fixtures.Settings()), PartWith(melody, bass), null, seed: 7);

    private static MidiFile BassStem(PartRender r) => r.stemsByMusician[new MusicianTrackKey("bassist", TrackRole.Bassline)];

    private static List<(double s, double d, int m)> BassNotes(PartRender r)
    {
        var f = BassStem(r);
        double tpq = ((TicksPerQuarterNoteTimeDivision)f.TimeDivision).TicksPerQuarterNote;
        return f.GetNotes().OrderBy(n => n.Time).Select(n => (n.Time / tpq, n.Length / tpq, (int)n.NoteNumber)).ToList();
    }

    private static int BarInPhrase(double beat) => (int)System.Math.Floor(beat / 4 + 1e-9) % 4;

    [Test]
    public void NoTurns_TheBassIsByteIdentical_WhateverItsBlockSays()
    {
        var plain = Dbg1Fixtures.Fnv(BassStem(Render(Melody(false, false), Bass())));
        Assert.That(Dbg1Fixtures.Fnv(BassStem(Render(Melody(false, false), Bass(a => a.mode = BassAnswerSettings.AnswerMode.Off)))), Is.EqualTo(plain));
        Assert.That(Dbg1Fixtures.Fnv(BassStem(Render(Melody(false, false), Bass(a => { a.phrase = BA.Phrase.Walk; a.octave = BassAnswerSettings.AnswerOctave.Up; })))), Is.EqualTo(plain));
        Assert.That(Dbg1Fixtures.Fnv(BassStem(Render(Melody(true, false), Bass()))), Is.EqualTo(plain), "a melody that listens without turns");
        Assert.That(Dbg1Fixtures.Fnv(BassStem(Render(Melody(false, true), Bass()))), Is.EqualTo(plain), "turns while the melody's mode is Off");
    }

    [Test]
    public void Turns_WithTheBlockOff_TheBassIsByteIdentical()
    {
        var plain = Dbg1Fixtures.Fnv(BassStem(Render(Melody(false, false), Bass())));
        var off = Render(Melody(true, true), Bass(a => a.mode = BassAnswerSettings.AnswerMode.Off));
        Assert.That(Dbg1Fixtures.Fnv(BassStem(off)), Is.EqualTo(plain));
    }

    [Test]
    public void Turns_TheBassAnswersInBarsThreeAndFour_Deterministic()
    {
        var card = BassNotes(Render(Melody(false, false), Bass()));
        var r = Render(Melody(true, true), Bass());
        var ans = BassNotes(r);
        Assert.That(ans.Where(n => BarInPhrase(n.s) < 2), Is.EqualTo(card.Where(n => BarInPhrase(n.s) < 2)),
            "bars 1–2 of each phrase keep the card's notes");
        var inWindow = ans.Where(n => BarInPhrase(n.s) >= 2).ToList();
        Assert.That(inWindow.Count, Is.EqualTo(32), "the arch: eight eighths in each of the four answer bars");
        // the stem carries the bank/patch preamble: every note sits one tick late (1/96 of a beat)
        Assert.That(inWindow.Select(n => n.s), Is.EqualTo(Enumerable.Range(0, 32).Select(i => (i < 16 ? 8 : 24) + (i % 16) * 0.5)).Within(0.02));
        Assert.That(Dbg1Fixtures.Fnv(BassStem(Render(Melody(true, true), Bass()))), Is.EqualTo(Dbg1Fixtures.Fnv(BassStem(r))), "determinism");
    }

    [Test]
    public void Echo_TheBassComposesAfterTheVoice_AndEchoesItsRhythm()
    {
        var echo = Bass(a => a.phrase = BA.Phrase.Echo);
        var part = PartWith(Melody(true, true), echo);
        var ctx = new MidiGenerator.GenContext { melodyTurns = SongOrchestrator.MelodyTurnsOf(part) };
        Assert.That(SongOrchestrator.ComposesInPass1d(part.Tracks[2], ctx), Is.True);
        Assert.That(SongOrchestrator.ComposesInPass1d(PartWith(Melody(true, true), Bass()).Tracks[2], ctx), Is.False, "the arch stays in 1b");
        Assert.That(SongOrchestrator.ComposesInPass1d(part.Tracks[2], new MidiGenerator.GenContext()), Is.False, "no turns = 1b");

        var card = BassNotes(Render(Melody(false, false), Bass()));
        var r = Render(Melody(true, true), echo);
        var ans = BassNotes(r);
        Assert.That(ans.Where(n => BarInPhrase(n.s) < 2), Is.EqualTo(card.Where(n => BarInPhrase(n.s) < 2)),
            "bars 1–2 of each phrase keep the card's notes");
        // the voice, as it sounds: its onsets in bars 1–2, two bars later, are the answer's onsets
        var voice = r.stemsByMusician[new MusicianTrackKey("singer", TrackRole.Melody)];
        double tpq = ((TicksPerQuarterNoteTimeDivision)voice.TimeDivision).TicksPerQuarterNote;
        var call = voice.GetNotes().Select(n => n.Time / tpq).Where(s => BarInPhrase(s) < 2).OrderBy(s => s).Select(s => s + 8).ToList();
        Assert.That(call.Count, Is.GreaterThan(0));
        var onsets = ans.Where(n => BarInPhrase(n.s) >= 2).Select(n => n.s).ToList();
        Assert.That(onsets.Count, Is.EqualTo(call.Count));
        for (int i = 0; i < call.Count; i++) Assert.That(onsets[i], Is.EqualTo(call[i]).Within(0.01));
        Assert.That(Dbg1Fixtures.Fnv(BassStem(Render(Melody(true, true), echo))), Is.EqualTo(Dbg1Fixtures.Fnv(BassStem(r))), "determinism");
    }

    [Test]
    public void Turns_WalkAndFirstBarOnly()
    {
        var walk = BassNotes(Render(Melody(true, true), Bass(a => a.phrase = BA.Phrase.Walk)));
        Assert.That(walk.Count(n => BarInPhrase(n.s) >= 2), Is.EqualTo(16), "quarters in bars 3–4");
        var card = BassNotes(Render(Melody(false, false), Bass()));
        var first = BassNotes(Render(Melody(true, true), Bass(a => a.length = BassAnswerSettings.AnswerLength.FirstBar)));
        Assert.That(first.Count(n => BarInPhrase(n.s) == 2), Is.EqualTo(16), "the arch in bar 3 of both phrases");
        Assert.That(first.Where(n => BarInPhrase(n.s) == 3), Is.EqualTo(card.Where(n => BarInPhrase(n.s) == 3)), "bar 4 is the card's");
    }

    // ------------------------------------------------------------------
    // 4. the attack on the pushes (melody side of V7x)
    // ------------------------------------------------------------------

    [Test]
    public void PushAttack_RaisesThePushedNote_AndTheGapCutsThePrevious()
    {
        var notes = new List<L.LNote>();
        for (int i = 0; i < 8; i++) notes.Add(new L.LNote { s = i, d = 1, m = 60 + i % 5, v = 90, bar = i / 4, src = i });
        var band = new L.Band { plan = { new L.Step { nominal = 4, at = 3.5, ant = 0.5 } } };
        var o = L.Options.Default; o.push = true; o.pushAttack = 12;
        var r = L.Listen(notes, band, o);
        var pushed = r.Single(x => System.Math.Abs(x.s - 3.5) < 1e-9);
        Assert.That(pushed.v, Is.EqualTo(102));
        Assert.That(pushed.atk, Is.True);
        Assert.That(r.Where(x => x != pushed).All(x => x.v == 90), Is.True, "only the pushed note");
        Assert.That(r.Single(x => x.s == 3).d, Is.EqualTo(0.5).Within(1e-9));

        o.pushGap = 0.25;
        r = L.Listen(notes, band, o);
        Assert.That(r.Single(x => x.s == 3).d, Is.EqualTo(0.25).Within(1e-9), "a sixteenth of silence before the push");

        o.pushAttack = 60; o.pushGap = 0;
        Assert.That(L.Listen(notes, band, o).Single(x => System.Math.Abs(x.s - 3.5) < 1e-9).v, Is.EqualTo(127), "capped");
    }

    // ---- MGP-BAND-CONNECTION-1: the part's connection level commands the cards ----

    // MGP-BAND-CONNECTION-3: since slice 3 the level also moves the chords, the bass's
    // Accent Follow and the drums. These tests are about the voice and the bass's
    // answer, so they render with a table whose band rows are neutral at every step
    // (nobody follows the drums, the bass follows the push as the card does by default).
    private static readonly BandConnectionTable VoiceOnly = new BandConnectionTable
    {
        steps = Enumerable.Range(0, 4).Select(_ => new BandConnectionTable.Step
        {
            bassFollowsPush = true,
            drums = new HarmonicRhythmMarkSettings
            {
                kick = HarmonicRhythmMarkSettings.Kick.Off, crash = HarmonicRhythmMarkSettings.Crash.Off, leadIn = false,
            },
        }).ToArray(),
    };

    private static string StemsAt(BandConnection level, MelodyCardConfigSO melody, BasslineCardConfigSO bass)
    {
        var part = PartWith(melody, bass);
        part.Connection = level;
        part.ConnectionTable = VoiceOnly;
        var r = Dbg1Fixtures.Render(Dbg1Fixtures.OrchestratorWithRhythm(Dbg1Fixtures.Settings()), part, null, seed: 7);
        return Dbg1Fixtures.Fnv(BassStem(r)) + "|" +
               Dbg1Fixtures.Fnv(r.stemsByMusician[new MusicianTrackKey("singer", TrackRole.Melody)]);
    }

    [Test]
    public void Connection_ResolvesTheBlocksOfBothCards()
    {
        var off = Melody(false, true);
        // SOLO-1: a soloist never listens, whatever the band's level.
        var solo = ScriptableObject.CreateInstance<MelodyCardConfigSO>();
        solo.melodyMode = MelodyCardConfigSO.MelodyMode.Figure;
        solo.soloist = true;
        foreach (BandConnection level in System.Enum.GetValues(typeof(BandConnection)))
            Assert.That(solo.ListenAt(level), Is.Null, level.ToString());
        Object.DestroyImmediate(solo);

        Assert.That(off.ListenAt(BandConnection.ByCards), Is.Null);
        Assert.That(off.ListenAt(BandConnection.Independent), Is.Null);
        Assert.That(off.ListenAt(BandConnection.Listening).IsActive, Is.True);
        Assert.That(off.ListenAt(BandConnection.Listening).turnsWithBass, Is.False);
        Assert.That(off.ListenAt(BandConnection.Conversation).turnsWithBass, Is.True);
        Assert.That(off.listen.IsActive, Is.False, "the card is never written");
        var on = Melody(true, true);
        Assert.That(on.ListenAt(BandConnection.ByCards), Is.SameAs(on.listen));
        Assert.That(on.ListenAt(BandConnection.Independent), Is.Null);
        var proc = Melody(true, true); proc.melodyMode = MelodyCardConfigSO.MelodyMode.Procedural;
        Assert.That(proc.ListenAt(BandConnection.Echo), Is.Null, "figure mode only, at every level");

        var a = new BassAnswerSettings { mode = BassAnswerSettings.AnswerMode.Off, phrase = BA.Phrase.Echo, velocity = 99 };
        Assert.That(a.At(BandConnection.ByCards), Is.SameAs(a));
        Assert.That(a.At(BandConnection.Listening), Is.SameAs(a));
        Assert.That(a.At(BandConnection.Conversation).IsActive, Is.True);
        Assert.That(a.At(BandConnection.Conversation).phrase, Is.EqualTo(BA.Phrase.Arch), "own phrases: Echo becomes Arch");
        Assert.That(a.At(BandConnection.Echo).phrase, Is.EqualTo(BA.Phrase.Echo));
        Assert.That(a.At(BandConnection.Echo).velocity, Is.EqualTo(99), "every other field is the card's");
        var cut = new BassAnswerSettings { fills = BA.FillMode.Rest, length = BassAnswerSettings.AnswerLength.FirstBar };
        Assert.That(cut.At(BandConnection.Echo).fills, Is.EqualTo(BA.FillMode.Play), "the level's echo is whole");
        Assert.That(cut.At(BandConnection.AtLeastEcho).length, Is.EqualTo(BassAnswerSettings.AnswerLength.BothBars));
        Assert.That(cut.At(BandConnection.Echo).echoStyle, Is.EqualTo(BassAnswerSettings.EchoStyle.CardStyle), "and keeps the card's style");
        Assert.That(cut.echoStyle, Is.EqualTo(BassAnswerSettings.EchoStyle.Plain), "the card is never written");
        Assert.That(cut.At(BandConnection.Conversation).fills, Is.EqualTo(BA.FillMode.Rest), "own phrases keep the card's fill");
        Assert.That(a.IsActive, Is.False, "the card is never written");

        var part = PartWith(Melody(false, false), Bass());
        Assert.That(SongOrchestrator.MelodyTurnsOf(part), Is.Null);
        part.Connection = BandConnection.Listening;
        Assert.That(SongOrchestrator.MelodyTurnsOf(part), Is.Null);
        Assert.That(SongOrchestrator.ComposesInPass1c(part.Tracks[3], part.Connection), Is.True);
        part.Connection = BandConnection.Echo;
        Assert.That(SongOrchestrator.MelodyTurnsOf(part), Is.Not.Null);
        var ctx = new MidiGenerator.GenContext { connection = part.Connection, melodyTurns = SongOrchestrator.MelodyTurnsOf(part) };
        Assert.That(SongOrchestrator.ComposesInPass1d(part.Tracks[2], ctx), Is.True, "any bass echoes at the Echo level");
        ctx.connection = BandConnection.Conversation;
        Assert.That(SongOrchestrator.ComposesInPass1d(PartWith(Melody(true, true), Bass(x => x.phrase = BA.Phrase.Echo)).Tracks[2], ctx),
            Is.False, "Conversation = own phrases: the bass stays in 1b");
    }

    [Test]
    public void Connection_EachLevelSoundsLikeTheCardsThatSayTheSame()
    {
        // the level on plain cards (listen Off, answer = arch) == the cards set by hand
        Assert.That(StemsAt(BandConnection.ByCards, Melody(true, true), Bass()),
            Is.EqualTo(StemsAt(BandConnection.Conversation, Melody(true, true), Bass())), "already there: no change");
        Assert.That(StemsAt(BandConnection.Independent, Melody(true, true), Bass(a => a.phrase = BA.Phrase.Echo)),
            Is.EqualTo(StemsAt(BandConnection.ByCards, Melody(false, false), Bass())));
        Assert.That(StemsAt(BandConnection.Listening, Melody(false, false), Bass()),
            Is.EqualTo(StemsAt(BandConnection.ByCards, Melody(true, false), Bass())));
        Assert.That(StemsAt(BandConnection.Conversation, Melody(false, false), Bass()),
            Is.EqualTo(StemsAt(BandConnection.ByCards, Melody(true, true), Bass())));
        Assert.That(StemsAt(BandConnection.Echo, Melody(false, false), Bass()),
            Is.EqualTo(StemsAt(BandConnection.ByCards, Melody(true, true), Bass(a =>
            {   // the level's echo is whole: both bars, over the fill
                a.phrase = BA.Phrase.Echo; a.fills = BA.FillMode.Play; a.length = BassAnswerSettings.AnswerLength.BothBars;
                a.echoStyle = BassAnswerSettings.EchoStyle.CardStyle;   // slice 4: and it keeps the card's style
            }))));
        // and the levels that change the turns are different songs on the same cards
        var three = new[] { BandConnection.Independent, BandConnection.Conversation, BandConnection.Echo }
            .Select(l => StemsAt(l, Melody(false, false), Bass())).Distinct().Count();
        Assert.That(three, Is.EqualTo(3));
    }

    // MGP-BAND-CONNECTION-2 (CONEXION-1, D3 = floor): the AtLeast… levels only add.
    [Test]
    public void Connection_FloorsOnlyAdd()
    {
        var turns = Melody(true, true);
        Assert.That(turns.ListenAt(BandConnection.AtLeastListening), Is.SameAs(turns.listen), "a card with turns keeps them");
        Assert.That(turns.ListenAt(BandConnection.AtLeastConversation), Is.SameAs(turns.listen));
        var listens = Melody(true, false);
        Assert.That(listens.ListenAt(BandConnection.AtLeastListening), Is.SameAs(listens.listen));
        Assert.That(listens.ListenAt(BandConnection.AtLeastConversation).turnsWithBass, Is.True);
        Assert.That(listens.listen.turnsWithBass, Is.False, "the card is never written");
        var off = Melody(false, true);
        Assert.That(off.ListenAt(BandConnection.AtLeastListening).IsActive, Is.True);
        Assert.That(off.ListenAt(BandConnection.AtLeastListening).turnsWithBass, Is.False, "turns of a block that is Off do not count");
        Assert.That(off.ListenAt(BandConnection.AtLeastEcho).turnsWithBass, Is.True);

        var echo = new BassAnswerSettings { phrase = BA.Phrase.Echo };
        Assert.That(echo.At(BandConnection.AtLeastListening), Is.SameAs(echo));
        Assert.That(echo.At(BandConnection.AtLeastConversation), Is.SameAs(echo), "a card that echoes keeps its echo");
        Assert.That(echo.At(BandConnection.Conversation).phrase, Is.EqualTo(BA.Phrase.Arch), "the command still lowers it");
        var mute = new BassAnswerSettings { mode = BassAnswerSettings.AnswerMode.Off, phrase = BA.Phrase.Walk };
        Assert.That(mute.At(BandConnection.AtLeastConversation).IsActive, Is.True);
        Assert.That(mute.At(BandConnection.AtLeastConversation).phrase, Is.EqualTo(BA.Phrase.Walk));
        Assert.That(mute.At(BandConnection.AtLeastEcho).phrase, Is.EqualTo(BA.Phrase.Echo));
        Assert.That(mute.IsActive, Is.False, "the card is never written");

        Assert.That(BandConnection.AtLeastEcho.IsFloor(), Is.True);
        Assert.That(BandConnection.Echo.IsFloor(), Is.False);
        Assert.That(BandConnectionLevels.Floor(0), Is.EqualTo(BandConnection.ByCards));
        Assert.That(BandConnectionLevels.Floor(2), Is.EqualTo(BandConnection.AtLeastConversation));
    }

    [Test]
    public void Connection_AFloorNeverLowersTheCards()
    {
        // cards that already converse with an echo: every floor is the cards
        var byCards = StemsAt(BandConnection.ByCards, Melody(true, true), Bass(a => a.phrase = BA.Phrase.Echo));
        foreach (var f in new[] { BandConnection.AtLeastListening, BandConnection.AtLeastConversation, BandConnection.AtLeastEcho })
            Assert.That(StemsAt(f, Melody(true, true), Bass(a => a.phrase = BA.Phrase.Echo)), Is.EqualTo(byCards), f.ToString());
        // plain cards: each floor is its command
        Assert.That(StemsAt(BandConnection.AtLeastListening, Melody(false, false), Bass()),
            Is.EqualTo(StemsAt(BandConnection.Listening, Melody(false, false), Bass())));
        Assert.That(StemsAt(BandConnection.AtLeastConversation, Melody(false, false), Bass()),
            Is.EqualTo(StemsAt(BandConnection.Conversation, Melody(false, false), Bass())));
        Assert.That(StemsAt(BandConnection.AtLeastEcho, Melody(false, false), Bass()),
            Is.EqualTo(StemsAt(BandConnection.Echo, Melody(false, false), Bass())));
        // where command and floor part: the command takes the turns away, the floor keeps them
        Assert.That(StemsAt(BandConnection.AtLeastListening, Melody(true, true), Bass()),
            Is.Not.EqualTo(StemsAt(BandConnection.Listening, Melody(true, true), Bass())));
    }
}
}
#endif
