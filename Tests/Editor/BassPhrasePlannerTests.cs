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
    // ---------- MGP-BASS-PHRASE-SLAP-1 (D-SLAP-VAR=C) ----------

    // Four-on-the-floor: a kick on every beat = one-beat phrases (F1 / F3),
    // the case that sounded "slap after slap" with the fingered technique.
    private static List<BassPhrasePlanner.Note> FourOnTheFloor(uint seed)
    {
        var kicks = Enumerable.Range(0, 16).Select(b => D(b, 36, 110)).ToList();
        var evs = new List<BassPhrasePlanner.ChordEv> { Ev(0, 40), Ev(8, 45) };
        return BassPhrasePlanner.Render(kicks, null, evs, S(PhraseStyle.Funk, seed), 4, 16, out _);
    }

    [Test]
    public void SlapTechnique_ClassifiesDegrees_AndCapsTheGate()
    {
        var planned = new List<BassPhrasePlanner.Note>
        {
            new BassPhrasePlanner.Note { start = 0, dur = 0.9, velocity = 90, midi = 40, degree = BassPhrasePlanner.Degree.Root },
            new BassPhrasePlanner.Note { start = 1, dur = 0.9, velocity = 90, midi = 52, degree = BassPhrasePlanner.Degree.Octave },
            new BassPhrasePlanner.Note { start = 2, dur = 0.0625, velocity = 32, midi = 40, degree = BassPhrasePlanner.Degree.Root, dead = true, template = "x" },
        };
        var got = BassTrackComposer.RealizeSlapPhrase(planned, 1u,
            BassTrackComposer.SelfPocketTuning.Default, 5, 10, out int pops, out int ghosts);

        Assert.That(got, Has.Count.EqualTo(3), "no first notes: nothing inserted");
        Assert.That(got[0].velocity, Is.EqualTo(95), "root = slap: + slapBoost");
        Assert.That(got[1].velocity, Is.EqualTo(100), "octave = pop: + popBoost");
        Assert.That(got[0].dur, Is.LessThanOrEqualTo(BassTrackComposer.PocketMaxGateBeats));
        Assert.That(got[1].dur, Is.LessThanOrEqualTo(BassTrackComposer.PocketMaxGateBeats));
        Assert.That(got[2].velocity, Is.EqualTo(32), "dead note passes through");
        Assert.That(pops, Is.EqualTo(1));
        Assert.That(ghosts, Is.EqualTo(0));
    }

    [Test]
    public void SlapTechnique_FourOnTheFloor_AddsOffBeatOctavePops_Deterministically()
    {
        var planned = FourOnTheFloor(7u);
        var a = BassTrackComposer.RealizeSlapPhrase(planned, 7u,
            BassTrackComposer.SelfPocketTuning.Default, 0, 0, out int pops, out int ghosts);
        var b = BassTrackComposer.RealizeSlapPhrase(planned, 7u,
            BassTrackComposer.SelfPocketTuning.Default, 0, 0, out _, out _);

        Assert.That(a.Select(n => (n.start, n.midi, n.velocity, n.dur)),
            Is.EqualTo(b.Select(n => (n.start, n.midi, n.velocity, n.dur))), "same seed, same take");
        Assert.That(pops, Is.GreaterThan(0), "one-beat phrases now carry octave pops");
        foreach (var p in a.Where(n => n.template != null && n.template.EndsWith("+p")))
        {
            double off = p.start - System.Math.Floor(p.start);
            Assert.That(off, Is.EqualTo(0.5).Within(1e-9).Or.EqualTo(0.75).Within(1e-9), "pop on an off-beat");
            var slap = a.Last(n => n.start < p.start - 1e-9 && n.first);
            Assert.That(p.midi, Is.EqualTo(slap.midi + 12), "the octave of its slap");
            Assert.That(slap.start + slap.dur, Is.LessThanOrEqualTo(p.start), "the slap stops before the pop");
        }
        Assert.That(a.Count, Is.GreaterThanOrEqualTo(planned.Count), "notes are converted or added, never dropped");
        Assert.That(a.Select(n => n.start), Is.Ordered);
    }
    // ---------- MGP-BASS-DEGREES-1 (D-BASS-CARDS=B) ----------

    [Test]
    public void DegreeCycle_RootFifthOctave_WithApproachIntoTheNextRoot()
    {
        var C = Melanchall.DryWetMidi.MusicTheory.NoteName.C;
        var E = Melanchall.DryWetMidi.MusicTheory.NoteName.E;
        var G = Melanchall.DryWetMidi.MusicTheory.NoteName.G;
        var F = Melanchall.DryWetMidi.MusicTheory.NoteName.F;
        var cycle = new List<BassCycleDegree>
            { BassCycleDegree.Root, BassCycleDegree.Fifth, BassCycleDegree.Octave, BassCycleDegree.Fifth };

        var plain = BassTrackComposer.BuildDegreeCycleLine(new[] { C, E, G }, F, 2, 127, 8, cycle, false);
        Assert.That(plain.Select(n => (int)n.NoteNumber),
            Is.EqualTo(new[] { 36, 43, 48, 43, 36, 43, 48, 43 }), "C2 G2 C3 G2, twice");

        var appr = BassTrackComposer.BuildDegreeCycleLine(new[] { C, E, G }, F, 2, 127, 8, cycle, true);
        Assert.That((int)appr[7].NoteNumber, Is.EqualTo(40), "E2: half step under F2");
        Assert.That((int)appr[6].NoteNumber, Is.EqualTo(48), "only the last hit changes");

        var folded = BassTrackComposer.BuildDegreeCycleLine(new[] { C, E, G }, C, 2, 45, 4, cycle, false);
        Assert.That(folded.Select(n => (int)n.NoteNumber), Is.EqualTo(new[] { 36, 43, 36, 43 }), "octave over the ceiling folds");

        var third = BassTrackComposer.BuildDegreeCycleLine(
            new[] { Melanchall.DryWetMidi.MusicTheory.NoteName.A, C, E }, F, 2, 127, 2,
            new List<BassCycleDegree> { BassCycleDegree.Root, BassCycleDegree.Third }, false);
        Assert.That((int)third[1].NoteNumber - (int)third[0].NoteNumber, Is.EqualTo(3), "minor chord: minor third");
    }
    // ---------- MGP-BASS-PALETTE-1 (D-BASS-PALETTE=A, D-BASS-DRAW) ----------

    private static BasslineCardConfigSO Cfg(string name, ChordExpressionType expr)
    {
        var c = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
        c.name = name; c.chordExpression = expr; c.arpeggioRate = ArpeggioRate.Eighth;
        return c;
    }

    private static BasslineCardConfigSO Palette(out BasslineCardConfigSO a, out BasslineCardConfigSO b, out BasslineCardConfigSO c)
    {
        a = Cfg("Basic", ChordExpressionType.Block);
        b = Cfg("Mid", ChordExpressionType.ArpeggioUp);
        c = Cfg("Adv", ChordExpressionType.Offbeat);
        var card = Cfg("Card", ChordExpressionType.Staccato);
        card.variants = new List<BassVariant>
        {
            new BassVariant { config = a, weight = 1, level = TrackLevel.Basic },
            new BassVariant { config = b, weight = 1, level = TrackLevel.Mid, label = "Mid one" },
            new BassVariant { config = c, weight = 1, level = TrackLevel.Advanced },
        };
        return card;
    }

    [Test]
    public void Palette_Empty_PlaysTheCardItself()
    {
        var card = Cfg("Plain", ChordExpressionType.Block);
        var got = BassTrackComposer.ResolveBassVariant(card, -1, 1, 2, out var v, out _);
        Assert.That(got, Is.SameAs(card));
        Assert.That(v, Is.Null);
    }

    [Test]
    public void Palette_AllLevels_OneVariantPerSong_EveryVariantReachable()
    {
        var card = Palette(out var a, out var b, out var c);
        var seen = new HashSet<BasslineCardConfigSO>();
        for (int song = 1; song <= 60; song++)
        {
            var first = BassTrackComposer.ResolveBassVariant(card, -1, song, 1000, out _, out bool perSong);
            Assert.That(perSong, Is.True);
            for (int loop = 1001; loop <= 1005; loop++)
                Assert.That(BassTrackComposer.ResolveBassVariant(card, -1, song, loop, out _, out _),
                    Is.SameAs(first), "same song, any loop: same variant");
            seen.Add(first);
        }
        Assert.That(seen, Is.EquivalentTo(new[] { a, b, c }), "60 songs reach the 3 variants");
    }

    [Test]
    public void Palette_OneLevel_DrawsPerLoop_OnlyThatLevel()
    {
        var card = Palette(out var a, out var b, out _);
        var b2 = Cfg("Mid2", ChordExpressionType.PerBeat);
        card.variants.Add(new BassVariant { config = b2, weight = 1, level = TrackLevel.Mid });
        var seen = new HashSet<BasslineCardConfigSO>();
        for (int loop = 1; loop <= 40; loop++)
        {
            var got = BassTrackComposer.ResolveBassVariant(card, (int)TrackLevel.Mid, 7, loop, out _, out bool perSong);
            Assert.That(perSong, Is.False);
            seen.Add(got);
        }
        Assert.That(seen, Is.EquivalentTo(new[] { b, b2 }), "Mid only, and both Mid variants per loop");
    }

    [Test]
    public void Palette_Card_RendersExactlyAsItsVariant()
    {
        var card = Palette(out _, out _, out _);
        var chosen = BassTrackComposer.ResolveBassVariant(card, -1, 4242, 0, out var v, out _);

        byte[] Render(BasslineCardConfigSO style, out ResolvedTrackChoice rb)
        {
            var settings = Dbg1Fixtures.Settings();
            var composer = new BassTrackComposer(settings);
            var prog = ScriptableObject.CreateInstance<ChordProgressionData>();
            prog.TimeSignature = TimeSignature.FourFour; prog.Measures = 4; prog.subdivisions = 1;
            prog.events = new List<ChordProgressionData.ChordEvent>();
            for (int i = 0; i < 4; i++)
                prog.events.Add(new ChordProgressionData.ChordEvent { startStep = i * 4, lengthSteps = 4, degree = (ScaleDegree)(i % 4), velocity = 96 });
            var part = Dbg1Fixtures.Part(Dbg1Fixtures.Track(TrackRole.Bassline, Dbg1Fixtures.Instrument(), pattern: prog, style: style));
            part.TimeSignature = TimeSignature.FourFour; part.Measures = 4;
            ResolvedTrackChoice got = null;
            var ctx = new MidiGenerator.GenContext
            {
                Settings = settings, rng = new System.Random(11), trackSeed = 11, songSeed = 4242,
                ReportResolved = r => got = r,
            };
            var file = composer.Compose(part, part.Tracks[0], 120, 1, ctx);
            rb = got;
            using (var ms = new System.IO.MemoryStream()) { file.Write(ms); return ms.ToArray(); }
        }

        var viaPalette = Render(card, out var rbPalette);
        var direct = Render(chosen, out _);
        Assert.That(viaPalette, Is.EqualTo(direct));
        Assert.That(rbPalette.paletteVariant, Is.EqualTo(string.IsNullOrEmpty(v.label) ? chosen.name : v.label));
        Assert.That(rbPalette.palettePerSong, Is.True);
    }

    [Test]
    public void Palette_ListensToDrums_SeesTheVariants()
    {
        var card = Palette(out _, out var b, out _);
        Assert.That(card.ListensToDrums(), Is.False);
        b.accentFollowSettings.mode = AccentFollowMode.Phrases;
        Assert.That(card.ListensToDrums(), Is.True);
    }
    // ---------- MGP-BASS-DEGREES-2 (half notes) ----------

    [Test]
    public void HalfRate_TwoBeatsPerHit_AndNeverInTheRandomPool()
    {
        Assert.That(ChordArticulator.ArpeggioIntervalBeats(ArpeggioRate.Half), Is.EqualTo(2.0));
        var hits = ChordArticulator.PlanHits(ChordExpressionType.ArpeggioUp, ArpeggioRate.Half,
            0, 8, 4, 1, 96, default);
        Assert.That(hits.Select(h => h.StartBeats), Is.EqualTo(new[] { 0.0, 2.0, 4.0, 6.0 }));
        Assert.That((int)ArpeggioRate.Half, Is.GreaterThan((int)ArpeggioRate.Random),
            "the Random pool is the members below the sentinel");
        Assert.That(ChordArticulator.ArpeggioFits(1.0, ArpeggioRate.Half), Is.False, "a 1-beat chord degrades");
    }
}
}
