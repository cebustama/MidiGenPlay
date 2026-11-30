#if UNITY_EDITOR
// V7 (MGP-MEL-LISTEN-1) — the melody listens to the band
// (Documentation~/research/2026-11-30-v7-pruebas/decisiones.md, resultados-2026-11-30.md).
//   1. Pure planner (MelodyListenPlanner, port of listen.js; the full parity is the
//      dotnet harness in …/v7-pruebas/paridad/, 690 cases).
//   2. D0: the sounding-beat lookup follows the plan's pushes only.
//   3. Orchestrator: Off is byte-identical; On with nothing to hear is byte-identical;
//      pass 1c; turns (X, minimal) silence bars 3–4 of each phrase.

using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using MidiGenPlay;
using MidiGenPlay.Composition;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;
using L = MidiGenPlay.Composition.MelodyListenPlanner;

namespace MidiGenPlay.Tests.Editor
{
public class MelodyListenTests
{
    // ------------------------------------------------------------------
    // 1. planner
    // ------------------------------------------------------------------

    /// <summary>Quarter notes on every beat of <paramref name="bars"/> bars, C4 up the scale.</summary>
    private static List<L.LNote> Quarters(int bars)
    {
        var notes = new List<L.LNote>();
        for (int i = 0; i < bars * 4; i++)
            notes.Add(new L.LNote { s = i, d = 1, m = 60 + (i % 5), v = 90, bar = i / 4, src = i });
        return notes;
    }

    [Test]
    public void Off_ReturnsTheSameNotes()
    {
        var n = Quarters(4);
        var band = new L.Band { fills = { new L.Fill { s = 14, e = 16 } }, claims = { 1.5, 5.5 } };
        var r = L.Listen(n, band, L.Options.Default);
        Assert.That(r.Select(x => (x.s, x.d, x.m, x.v)), Is.EqualTo(n.Select(x => (x.s, x.d, x.m, x.v))));
    }

    [Test]
    public void BreatheInFill_NoNoteStartsInsideTheFill()
    {
        var band = new L.Band { fills = { new L.Fill { s = 14, e = 16 } } };
        var o = L.Options.Default; o.breatheFill = true;
        var r = L.Listen(Quarters(4), band, o);
        Assert.That(r.Any(x => x.s >= 14 && x.s < 16), Is.False);
        Assert.That(r.Count, Is.EqualTo(14));
    }

    [Test]
    public void BreatheChance_IsSeeded_AndZeroNeverBreathes()
    {
        var band = new L.Band();
        for (int b = 0; b < 16; b++) band.fills.Add(new L.Fill { s = b * 4 + 2, e = b * 4 + 4 });
        var o = L.Options.Default; o.breatheFill = true; o.breatheChance = 0.5; o.seed = 7;
        var a = L.Listen(Quarters(16), band, o);
        var b2 = L.Listen(Quarters(16), band, o);
        Assert.That(a.Select(x => x.s), Is.EqualTo(b2.Select(x => x.s)), "determinism");
        Assert.That(a.Count, Is.GreaterThan(32).And.LessThan(64), "some fills breathe, not all");
        o.breatheChance = 0;
        Assert.That(L.Listen(Quarters(16), band, o).Count, Is.EqualTo(64));
    }

    [Test]
    public void Push_MovesTheNoteOnTheOneToWhereTheChordSounds()
    {
        var band = new L.Band { plan = { new L.Step { nominal = 4, at = 3.5, ant = 0.5 } } };
        var o = L.Options.Default; o.push = true;
        var r = L.Listen(Quarters(2), band, o);
        Assert.That(r.Any(x => x.s == 4), Is.False);
        var pushed = r.Single(x => System.Math.Abs(x.s - 3.5) < 1e-9);
        Assert.That(pushed.d, Is.EqualTo(1.5).Within(1e-9), "keeps its end");
        Assert.That(r.Single(x => x.s == 3).d, Is.EqualTo(0.5).Within(1e-9), "the previous is cut");
    }

    [Test]
    public void BandAvoid_LeavesAHoleOnTheClaim()
    {
        var band = new L.Band { claims = { 1, 4 } };   // 4 = on the 1: everybody plays there
        var o = L.Options.Default; o.band = L.BandHits.Avoid;
        var r = L.Listen(Quarters(2), band, o);
        Assert.That(r.Any(x => x.s == 1), Is.False);
        Assert.That(r.Any(x => System.Math.Abs(x.s - 1.5) < 1e-9), Is.True, "moved an eighth later");
        Assert.That(r.Any(x => x.s == 4), Is.True);
    }

    [Test]
    public void Turns_TheVoiceSingsBarsOneAndTwoOfEachPhrase()
    {
        var o = L.Options.Default; o.turns = true;
        var r = L.Listen(Quarters(8), new L.Band(), o);
        Assert.That(r.Select(x => x.bar).Distinct(), Is.EquivalentTo(new[] { 0, 1, 4, 5 }));
    }

    // ------------------------------------------------------------------
    // 2. D0
    // ------------------------------------------------------------------

    [Test]
    public void SoundingBeat_FollowsOnlyPushedChanges()
    {
        Assert.That(MelodyTrackComposer.SoundingBeatLookup(null), Is.Null);
        var flat = new List<HarmonicRhythmPlanner.Entry> { new HarmonicRhythmPlanner.Entry { nominal = 4, at = 4, ant = 0 } };
        Assert.That(MelodyTrackComposer.SoundingBeatLookup(flat), Is.Null, "no push = the lookups as before");
        var plan = new List<HarmonicRhythmPlanner.Entry>
        {
            new HarmonicRhythmPlanner.Entry { nominal = 0, at = 0, ant = 0 },
            new HarmonicRhythmPlanner.Entry { nominal = 4, at = 3.5, ant = 0.5 },
        };
        var f = MelodyTrackComposer.SoundingBeatLookup(plan);
        Assert.That(f(3.4), Is.EqualTo(3.4));
        Assert.That(f(3.5), Is.EqualTo(4), "the 'and' of 4 reads the new chord");
        Assert.That(f(3.75), Is.EqualTo(4));
        Assert.That(f(4.0), Is.EqualTo(4.0));
    }

    // ------------------------------------------------------------------
    // 3. orchestrator
    // ------------------------------------------------------------------

    private static MelodyCardConfigSO Card(System.Action<MelodyListenSettings> tweak = null)
    {
        var c = ScriptableObject.CreateInstance<MelodyCardConfigSO>();
        c.melodyMode = MelodyCardConfigSO.MelodyMode.Figure;
        c.figureSeed = 7;
        tweak?.Invoke(c.listen);
        return c;
    }

    private static SongConfig.PartConfig.TrackConfig RhythmTrack(DrumPatternData pattern)
        => new SongConfig.PartConfig.TrackConfig
        {
            Role = TrackRole.Rhythm,
            MusicianId = "drummer",
            PercussionInstrument = Dbg1Fixtures.Kit(),
            Parameters = new TrackParameters { Pattern = pattern },
        };

    private static PartRender Render(MelodyCardConfigSO card, bool drums, bool melodyFirst = false)
    {
        var orch = Dbg1Fixtures.OrchestratorWithRhythm(Dbg1Fixtures.Settings());
        var inst = Dbg1Fixtures.Instrument();
        var prog = Dbg1Fixtures.Progression("V7Prog",
            (ScaleDegree.Tonic, ChordQuality.Major), (ScaleDegree.Subdominant, ChordQuality.Major));
        var tracks = new List<SongConfig.PartConfig.TrackConfig>();
        var mel = Dbg1Fixtures.Track(TrackRole.Melody, inst, style: card, musicianId: "singer");
        if (melodyFirst) tracks.Add(mel);
        if (drums) tracks.Add(RhythmTrack(Dbg1Fixtures.DrumPattern("V7Drums")));
        tracks.Add(Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog));
        tracks.Add(Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, musicianId: "bassist"));
        if (!melodyFirst) tracks.Add(mel);
        var part = Dbg1Fixtures.Part(tracks.ToArray());
        part.Measures = 8;
        return Dbg1Fixtures.Render(orch, part, null, seed: 7);
    }

    private static ulong H(PartRender r) => Dbg1Fixtures.Fnv(r.merged);

    private static double[] MelodyOnsets(PartRender r)
    {
        var f = r.stemsByMusician[new MusicianTrackKey("singer", TrackRole.Melody)];
        var tpq = ((TicksPerQuarterNoteTimeDivision)f.TimeDivision).TicksPerQuarterNote;
        return f.GetNotes().Select(n => n.Time / (double)tpq).OrderBy(x => x).ToArray();
    }

    [Test]
    public void ListenOff_IsByteIdentical()
    {
        var plain = H(Render(Card(), drums: true));
        var nullBlock = Card(); nullBlock.listen = null;
        Assert.That(H(Render(nullBlock, drums: true)), Is.EqualTo(plain), "no block = Off");
        Assert.That(H(Render(Card(l => { l.turnsWithBass = true; l.magnet = true; }), drums: true)), Is.EqualTo(plain),
            "knobs are inert while the mode is Off");
    }

    [Test]
    public void ListenOn_WithNothingToHear_IsByteIdentical()
    {
        // No drums, no plan, no claims: the defaults (breathe, push, avoid) have nothing to
        // act on, and composing in pass 1c moves no byte (ORDER-1).
        var off = H(Render(Card(), drums: false));
        Assert.That(H(Render(Card(l => l.mode = MelodyListenSettings.ListenMode.On), drums: false)), Is.EqualTo(off));
    }

    [Test]
    public void Pass1c_OnlyForAListeningFigureMelody()
    {
        var t = Dbg1Fixtures.Track(TrackRole.Melody, Dbg1Fixtures.Instrument(), style: Card());
        Assert.That(SongOrchestrator.ComposesInPass1c(t), Is.False);
        t.Parameters.Style = Card(l => l.mode = MelodyListenSettings.ListenMode.On);
        Assert.That(SongOrchestrator.ComposesInPass1c(t), Is.True);
        var proc = Card(l => l.mode = MelodyListenSettings.ListenMode.On);
        proc.melodyMode = MelodyCardConfigSO.MelodyMode.Procedural;
        t.Parameters.Style = proc;
        Assert.That(SongOrchestrator.ComposesInPass1c(t), Is.False, "D1 = C: figure only");
    }

    [Test]
    public void Turns_SilenceBarsThreeAndFour_Deterministic()
    {
        var card = Card(l => { l.mode = MelodyListenSettings.ListenMode.On; l.turnsWithBass = true; });
        var r = Render(card, drums: true, melodyFirst: true);
        var on = MelodyOnsets(r);
        Assert.That(on.Length, Is.GreaterThan(0));
        Assert.That(on.All(b => ((int)System.Math.Floor(b / 4 + 1e-9) % 4) < 2), Is.True,
            "no note starts in bars 3–4 of a phrase");
        Assert.That(H(Render(card, drums: true, melodyFirst: true)), Is.EqualTo(H(r)), "determinism");
    }
}
}
#endif
