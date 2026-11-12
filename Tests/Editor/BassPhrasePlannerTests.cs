using System.Collections.Generic;
using System.Linq;
using MidiGenPlay.Composition;
using MidiGenPlay;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;
using static MidiGenPlay.Composition.BasslineCardConfigSO;

namespace MidiGenPlay.Tests.Editor
{
// MGP-BASS-PHRASE-1 (queue 2a bis) — bass phrases anchored on the kick and the
// crash. The full JS = C# parity lives in ALWTTT25/Docs/reference/taller-bajo/
// paridad (1,824 PHR cases); these pins are a handful of those outputs, taken
// from the page's PHR engine, plus the orchestrator gates.
public class BassPhrasePlannerTests
{
    private static readonly int[] Ionian = { 0, 2, 4, 5, 7, 9, 11 };

    private static BassPhrasePlanner.ChordEv Ev(double start, int root, int vel = 100) =>
        new BassPhrasePlanner.ChordEv { start = start, velocity = vel, rootMidi = root, quality = 0, scale = Ionian };

    private static BassPhrasePlanner.DrumOnset D(double beat, int gm, int vel) =>
        new BassPhrasePlanner.DrumOnset { beat = beat, gm = gm, velocity = vel };

    private static BassPhrasePlanner.Settings S(PhraseStyle style, uint seed, bool dead = false) =>
        new BassPhrasePlanner.Settings
        {
            style = style, seed = seed, threshold = 0.6, fillMode = AccentFillMode.Gap,
            followSnare = false, deadNotes = dead, anticipation = true,
            floorMidi = BassPhrasePlanner.DefaultFloorMidi,
        };

    private static void AssertNotes(List<BassPhrasePlanner.Note> got, double[,] exp)
    {
        Assert.That(got.Count, Is.EqualTo(exp.GetLength(0)), "note count");
        for (int i = 0; i < got.Count; i++)
        {
            Assert.That(got[i].start, Is.EqualTo(exp[i, 0]).Within(1e-9), $"start {i}");
            Assert.That(got[i].dur, Is.EqualTo(exp[i, 1]).Within(1e-9), $"dur {i}");
            Assert.That(got[i].velocity, Is.EqualTo((int)exp[i, 2]), $"vel {i}");
            Assert.That(got[i].midi, Is.EqualTo((int)exp[i, 3]), $"midi {i}");
        }
    }

    [Test]
    public void Hash_MatchesTheTallerEngine()
    {
        Assert.That(BassPhrasePlanner.H3(0, 0, 0), Is.EqualTo(914939282u));
        Assert.That(BassPhrasePlanner.H3(12345, 7, 1), Is.EqualTo(2963834610u));
        Assert.That(BassPhrasePlanner.H3(4000000000u, 1234, 3), Is.EqualTo(4071305877u));
    }

    [Test]
    public void Rock_KicksOn1And3_PlayTwoTwoBeatPhrases()
    {
        var notes = BassPhrasePlanner.Render(
            new[] { D(0, 36, 127), D(2, 36, 127) }, null, new[] { Ev(0, 36) },
            S(PhraseStyle.Rock, 0), 4, 4, out var anchors);
        Assert.That(anchors.Count, Is.EqualTo(2));
        AssertNotes(notes, new double[,]
        {
            { 0, .5, 120, 36 }, { .5, .5, 91, 36 }, { 1, .5, 92, 36 }, { 1.5, .35, 91, 35 }, // F5
            { 2, 1.5, 120, 36 }, { 3.5, .35, 91, 43 },                                          // F6
        });
    }

    [Test]
    public void SyncopatedKick_AnticipatesTheNextChord()
    {
        var notes = BassPhrasePlanner.Render(
            new[] { D(0, 36, 127), D(3.5, 36, 127) }, null, new[] { Ev(0, 36), Ev(4, 31) },
            S(PhraseStyle.Rock, 0), 4, 8, out var anchors);
        Assert.That(anchors.Select(a => a.b).ToArray(), Is.EqualTo(new[] { 0.0, 3.5 }),
            "the chord change on beat 5 is replaced by the anticipation");
        Assert.That(anchors[1].ev, Is.EqualTo(1), "the anticipation plays the next chord");
        AssertNotes(notes, new double[,]
        {
            { 0, .5, 120, 36 }, { .5, .5, 91, 36 }, { 1, .5, 92, 36 }, { 1.5, .35, 91, 30 },
            { 3.5, 1, 107, 31 }, { 4.5, 1, 96, 38 }, { 5.5, 1, 90, 43 }, { 6.5, .5, 96, 38 }, { 7, .35, 90, 29 },
        });
    }

    [Test]
    public void NoDrums_AnchorsOnChordStartsOnly()
    {
        var notes = BassPhrasePlanner.Render(
            new BassPhrasePlanner.DrumOnset[0], null, new[] { Ev(0, 36), Ev(4, 31) },
            S(PhraseStyle.Funk, 1), 4, 8, out var anchors);
        Assert.That(anchors.All(a => a.cls == "chord"), Is.True);
        Assert.That(anchors.Count, Is.EqualTo(2));
        Assert.That(notes.Count, Is.EqualTo(12));
        Assert.That(notes.Select(n => n.template).Distinct().ToArray(), Is.EqualTo(new[] { "F11" }));
    }

    [Test]
    public void DeadNote_OnSnareInTheBassSilence()
    {
        var notes = BassPhrasePlanner.Render(
            new[] { D(0, 36, 127), D(1.25, 38, 110), D(3.25, 38, 110) }, null, new[] { Ev(0, 36) },
            S(PhraseStyle.Funk, 0, dead: true), 4, 4, out _);
        AssertNotes(notes, new double[,]
        {
            { 0, .3, 120, 36 }, { .75, .15, 91, 36 }, { 1.25, .0625, 36, 36 }, { 1.5, .3, 92, 43 },
            { 2.5, .15, 97, 45 }, { 3, .3, 95, 48 }, { 3.5, .24, 88, 35 },
        });
        Assert.That(notes.Count(n => n.dead), Is.EqualTo(1));
        Assert.That(notes[2].dead, Is.True);
    }

    // ------------------------------------------------------------------
    // orchestrator gates (Dbg1Fixtures + FNV idiom)
    // ------------------------------------------------------------------

    private static BasslineCardConfigSO Card(AccentFollowMode mode, int phraseSeed = 0)
    {
        var c = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
        c.accentFollow = mode;
        c.phraseSeed = phraseSeed;
        return c;
    }

    private static SongConfig.PartConfig.TrackConfig RhythmTrack(
        MIDIPercussionInstrumentSO kit, DrumPatternData pattern)
        => new SongConfig.PartConfig.TrackConfig
        {
            Role = TrackRole.Rhythm,
            MusicianId = Dbg1Fixtures.Musician,
            PercussionInstrument = kit,
            Parameters = new TrackParameters { Pattern = pattern },
        };

    [Test]
    public void Phrases_WithDrums_ChangesTheRender_AndIsDeterministic()
    {
        var settings = Dbg1Fixtures.Settings();
        var orch = Dbg1Fixtures.OrchestratorWithRhythm(settings);
        var inst = Dbg1Fixtures.Instrument();
        var kit = Dbg1Fixtures.Kit();
        var prog = Dbg1Fixtures.Progression("PhrProg", (ScaleDegree.Tonic, ChordQuality.Major));
        var drums = Dbg1Fixtures.DrumPattern("PhrDrums"); // kick on 1 and 3

        ulong Render(BasslineCardConfigSO card) => Dbg1Fixtures.Fnv(
            Dbg1Fixtures.Render(orch, Dbg1Fixtures.Part(
                Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, style: card),
                RhythmTrack(kit, drums)),
                null, seed: 7).merged);

        var off = Render(Card(AccentFollowMode.Off));
        var p1 = Render(Card(AccentFollowMode.Phrases));
        var p2 = Render(Card(AccentFollowMode.Phrases));
        Assert.That(p1, Is.Not.EqualTo(off), "Phrases must change the render");
        Assert.That(p1, Is.EqualTo(p2), "determinism");
    }

    [Test]
    public void Phrases_WithoutRhythm_StillPlays()
    {
        var settings = Dbg1Fixtures.Settings();
        var orch = Dbg1Fixtures.Orchestrator(settings);
        var inst = Dbg1Fixtures.Instrument();
        var prog = Dbg1Fixtures.Progression("PhrProg2", (ScaleDegree.Tonic, ChordQuality.Major));

        var render = Dbg1Fixtures.Render(orch, Dbg1Fixtures.Part(
            Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, style: Card(AccentFollowMode.Phrases))),
            null, seed: 7);
        var stem = render.stemsByMusician[new MusicianTrackKey(Dbg1Fixtures.Musician, TrackRole.Bassline)];
        Assert.That(Melanchall.DryWetMidi.Interaction.NotesManagingUtilities.GetNotes(stem).Count,
            Is.GreaterThan(1), "chord-start anchors alone still give a phrase");
    }
}
}
