using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Standards;
using MidiGenPlay.Composition;
using MidiGenPlay;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;
using Mode = MidiGenPlay.Composition.BasslineCardConfigSO.AccentFollowMode;
using Fill = MidiGenPlay.Composition.BasslineCardConfigSO.AccentFillMode;

namespace MidiGenPlay.Tests.Editor
{
// MGP-COMP-ACCENT-1 (V4) — the chords follow the drum accents, as the bass
// does. Shared planner (AccentFollowPlanner), lanes (D8=B), fill entry/close
// hits, claims between followers (D10), the bass-card migration to the shared
// block (D3=B), Rhythm in pass 0 (D1=D) and the byte-identity gates.
public class CompAccentFollowTests
{
    // ------------------------------------------------------------------
    // helpers
    // ------------------------------------------------------------------

    private static MidiGenerator.AccentPoint A(double beat, float w, bool fill = false)
        => new MidiGenerator.AccentPoint { beat = beat, weight = w, isFill = fill };

    private static AccentFollowPlanner.Atom At(double start, double dur, int vel,
        int noteIndex = AccentFollowPlanner.FullChord, int source = 0)
        => new AccentFollowPlanner.Atom
        {
            start = start, dur = dur, velocity = vel, source = source,
            noteIndex = noteIndex, canAttack = true,
        };

    private static AccentFollowSettings S(Mode mode, int cap = 4) => new AccentFollowSettings
    {
        mode = mode, threshold = 0.6f, maxAttacksPerBar = cap,
        velocityBoost = 16, offVelocityCut = 8, fillMode = Fill.Gap,
    };

    private static List<AccentFollowPlanner.Atom> Plan(
        IReadOnlyList<AccentFollowPlanner.Atom> atoms,
        IReadOnlyList<MidiGenerator.AccentPoint> acc,
        AccentFollowSettings s,
        AccentFollowPlanner.EventInfo ev = default,
        Dictionary<int, int> budget = null)
    {
        if (ev.end <= ev.from) { ev.from = 0; ev.end = 4; ev.baseVelocity = 96; }
        return AccentFollowPlanner.PlanEvent(atoms, acc, s, ev, 4, budget ?? new Dictionary<int, int>());
    }

    // ------------------------------------------------------------------
    // pure planner
    // ------------------------------------------------------------------

    [Test]
    public void OffAndPhrases_AreIdentity()
    {
        var atoms = new[] { At(0, 4, 96) };
        var acc = new[] { A(0, 1f), A(2, 1f) };
        foreach (var m in new[] { Mode.Off, Mode.Phrases })
        {
            var r = Plan(atoms, acc, S(m));
            Assert.That(r.Count, Is.EqualTo(1));
            Assert.That(r[0].velocity, Is.EqualTo(96));
            Assert.That(r[0].dur, Is.EqualTo(4));
        }
    }

    [Test]
    public void ShortFigure_SplitsOnSixteenthAccent()
    {
        // Offbeat hit [0.5, 1.0); a 16th accent at 0.75 is 0.25 from both edges.
        var r = Plan(new[] { At(0.5, 0.5, 77) }, new[] { A(0.75, 1f) }, S(Mode.Attacks));
        Assert.That(r.Count, Is.EqualTo(2));
        Assert.That(r[1].start, Is.EqualTo(0.75).Within(1e-9));
        Assert.That(r[1].isAttack, Is.True);
        Assert.That(r[1].velocity, Is.EqualTo(77 + 16));
    }

    [Test]
    public void SimultaneousAtoms_SplitAtTheSameInstant_ForOneBudgetSlot()
    {
        // Bossa-like: a low note [0,2) and the upper voices [0,1) under an
        // accent at 0.5 — both split, and the bar budget of 1 is enough.
        var atoms = new[] { At(0, 2, 82, noteIndex: 0, source: 0), At(0, 1, 82, noteIndex: -2, source: 1) };
        var budget = new Dictionary<int, int>();
        var r = Plan(atoms, new[] { A(0.5, 1f) }, S(Mode.Attacks, cap: 1), budget: budget);
        Assert.That(r.Count(a => a.isAttack), Is.EqualTo(2));
        Assert.That(r.Where(a => a.isAttack).All(a => System.Math.Abs(a.start - 0.5) < 1e-9));
        Assert.That(budget[0], Is.EqualTo(1));
    }

    [Test]
    public void AttacksAndGaps_AddsShortHitInSilence_AttacksDoesNot()
    {
        // Staccato: [0,0.5) and [1,1.5); the accent at 0.5 falls in silence.
        var atoms = new[] { At(0, 0.5, 96), At(1, 0.5, 82, source: 1) };
        var acc = new[] { A(0.5, 1f) };
        Assert.That(Plan(atoms, acc, S(Mode.Attacks)).Count, Is.EqualTo(2));

        var r = Plan(atoms, acc, S(Mode.AttacksAndGaps));
        Assert.That(r.Count, Is.EqualTo(3));
        var gap = r[1];
        Assert.That(gap.isGapHit, Is.True);
        Assert.That(gap.start, Is.EqualTo(0.5).Within(1e-9));
        Assert.That(gap.dur, Is.EqualTo(0.45).Within(1e-9), "min(0.5, 0.9 × gap to next hit)");
        Assert.That(gap.source, Is.EqualTo(-1));
        Assert.That(gap.noteIndex, Is.EqualTo(AccentFollowPlanner.FullChord));
        Assert.That(gap.velocity, Is.EqualTo(Mathf.RoundToInt(96 * 0.8f) + 16), "off-beat curve + boost");
    }

    [Test]
    public void Gaps_StayInsideTheEventWindow()
    {
        var atoms = new[] { At(0, 0.5, 96) };
        var acc = new[] { A(2.5, 1f) };
        var ev = new AccentFollowPlanner.EventInfo { from = 0, end = 2, baseVelocity = 96 };
        Assert.That(Plan(atoms, acc, S(Mode.AttacksAndGaps), ev).Count, Is.EqualTo(1));
    }

    [Test]
    public void Stab_CapsReStrikeLength()
    {
        var s = S(Mode.Attacks); s.stabBeats = 0.5f;
        var r = Plan(new[] { At(0, 4, 96) }, new[] { A(2, 1f) }, s);
        Assert.That(r.Count, Is.EqualTo(2));
        Assert.That(r[0].dur, Is.EqualTo(1.8).Within(1e-9));
        Assert.That(r[1].dur, Is.EqualTo(0.5).Within(1e-9));
    }

    [Test]
    public void FullChordOnAccent_TurnsArpeggioHitIntoChord_WithItsOwnBoost()
    {
        var s = S(Mode.Reinforce); s.fullChordOnAccent = true; s.fullChordBoost = 4;
        var r = Plan(new[] { At(0, 0.5, 96, noteIndex: 2), At(0.5, 0.5, 77, noteIndex: 3) },
            new[] { A(0, 1f) }, s);
        Assert.That(r[0].noteIndex, Is.EqualTo(AccentFollowPlanner.FullChord));
        Assert.That(r[0].velocity, Is.EqualTo(100));
        Assert.That(r[1].noteIndex, Is.EqualTo(3), "off the accent: unchanged");
    }

    [Test]
    public void ForcedFillBeats_IgnoreThresholdBudgetAndGap()
    {
        var s = S(Mode.Attacks, cap: 0);
        var acc = new[] { A(0, 1f), A(2, 0.4f, fill: true), A(3.5, 0.3f, fill: true) };
        var ev = new AccentFollowPlanner.EventInfo
        { from = 0, end = 4, baseVelocity = 96, forced = new List<double> { 2, 3.5 } };
        var r = Plan(new[] { At(0, 4, 96) }, acc, s, ev);
        CollectionAssert.AreEqual(new[] { 0.0, 2.0, 3.5 }, r.Select(a => a.start).ToArray());
    }

    [Test]
    public void ClaimedBeats_AreSkipped_UnlessSharingOnPurpose()
    {
        var ev = new AccentFollowPlanner.EventInfo
        { from = 0, end = 4, baseVelocity = 96, claimed = new List<double> { 2 } };
        var s = S(Mode.Attacks);
        Assert.That(Plan(new[] { At(0, 4, 96) }, new[] { A(2, 1f) }, s, ev).Count, Is.EqualTo(1));
        s.avoidClaimedAccents = false;
        Assert.That(Plan(new[] { At(0, 4, 96) }, new[] { A(2, 1f) }, s, ev).Count, Is.EqualTo(2));
    }

    [Test]
    public void Plan_IsPure()
    {
        var atoms = new[] { At(0, 0.5, 96), At(1, 0.5, 82, source: 1), At(2, 2, 90, source: 2) };
        var acc = new[] { A(0.5, 1f), A(2.75, 0.9f), A(3.25, 0.7f, fill: true) };
        var s = S(Mode.AttacksAndGaps); s.stabBeats = 0.25f;
        string Dump() => string.Join(";", Plan(atoms, acc, s)
            .Select(a => $"{a.start}/{a.dur}/{a.velocity}/{a.noteIndex}/{a.isAttack}"));
        Assert.That(Dump(), Is.EqualTo(Dump()));
    }

    // ------------------------------------------------------------------
    // inputs: lanes, fill edges, claims
    // ------------------------------------------------------------------

    private static MidiGenerator.RhythmOnset On(GeneralMidiPercussion i, double b, int v)
        => new MidiGenerator.RhythmOnset { instrument = i, beat = b, velocity = v };

    [Test]
    public void Lanes_All_ReturnsThePublishedList_Filter_ReDerivesAndKeepsFill()
    {
        var onsets = new List<MidiGenerator.RhythmOnset>
        {
            On(GeneralMidiPercussion.AcousticBassDrum, 0, 127),
            On(GeneralMidiPercussion.ClosedHiHat, 0.5, 127),
            On(GeneralMidiPercussion.AcousticSnare, 1, 127),
        };
        var published = AccentDeriver.FromOnsets(onsets);
        published[2] = A(1, published[2].weight, fill: true);

        Assert.That(AccentFollowPlanner.FilterByLanes(published, onsets, AccentLanes.All),
            Is.SameAs(published));

        var snare = AccentFollowPlanner.FilterByLanes(published, onsets, AccentLanes.Snare);
        Assert.That(snare.Count, Is.EqualTo(1));
        Assert.That(snare[0].beat, Is.EqualTo(1));
        Assert.That(snare[0].isFill, Is.True);

        var kick = AccentFollowPlanner.FilterByLanes(published, onsets, AccentLanes.Kick);
        Assert.That(kick.Select(a => a.beat), Is.EqualTo(new[] { 0.0 }));
    }

    [Test]
    public void LaneOf_SortsTheKit()
    {
        Assert.That(AccentFollowPlanner.LaneOf(GeneralMidiPercussion.BassDrum1), Is.EqualTo(AccentLanes.Kick));
        Assert.That(AccentFollowPlanner.LaneOf(GeneralMidiPercussion.HandClap), Is.EqualTo(AccentLanes.Snare));
        Assert.That(AccentFollowPlanner.LaneOf(GeneralMidiPercussion.LowFloorTom), Is.EqualTo(AccentLanes.Toms));
        Assert.That(AccentFollowPlanner.LaneOf(GeneralMidiPercussion.RideCymbal1), Is.EqualTo(AccentLanes.Cymbals));
        Assert.That(AccentFollowPlanner.LaneOf(GeneralMidiPercussion.OpenHiHat), Is.EqualTo(AccentLanes.HiHat));
        Assert.That(AccentFollowPlanner.LaneOf(GeneralMidiPercussion.Cowbell), Is.EqualTo(AccentLanes.Percussion));
    }

    [Test]
    public void FillEdges_FirstAndLastAccentOfEachFill()
    {
        var acc = new[] { A(0, 1f), A(2, .5f, true), A(2.5, .2f, true), A(3, .4f, true),
                          A(4, 1f), A(6, .9f, true) };
        var entries = new List<double>(); var closes = new List<double>();
        AccentFollowPlanner.FillEdges(acc, entries, closes);
        Assert.That(entries, Is.EqualTo(new[] { 2.0, 6.0 }));
        Assert.That(closes, Is.EqualTo(new[] { 3.0, 6.0 }));

        var s = new AccentFollowSettings { fillCloseHit = true };
        Assert.That(AccentFollowPlanner.ForcedBeats(acc, s), Is.EqualTo(new[] { 3.0, 6.0 }));
        Assert.That(AccentFollowPlanner.ForcedBeats(acc, new AccentFollowSettings()), Is.Empty);
    }

    [Test]
    public void ClaimsOf_AreTheNewHitInstants()
    {
        var planned = new[]
        {
            new AccentFollowPlanner.Atom { start = 0, isAttack = false },
            new AccentFollowPlanner.Atom { start = 2, isAttack = true },
            new AccentFollowPlanner.Atom { start = 2, isAttack = true },
            new AccentFollowPlanner.Atom { start = 3.5, isAttack = true },
        };
        var claims = AccentFollowPlanner.ClaimsOf(planned, new[] { A(3.5, .3f, true) });
        Assert.That(claims.Select(c => c.beat), Is.EqualTo(new[] { 2.0, 3.5 }));
        Assert.That(claims[1].isFill, Is.True);
    }

    // ------------------------------------------------------------------
    // D3=B: the bass card moves its ACCENT-1 fields into the shared block
    // ------------------------------------------------------------------

    [Test]
    public void BassCard_MigratesLegacyFields_OnceAndIdempotently()
    {
        var c = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
        c.SetLegacyAccentFieldsForTest(Mode.Attacks, 0.75f, 3, 20, 5, Fill.Follow);
        c.MigrateLegacyAccentFields();
        var b = c.accentFollowSettings;
        Assert.That(b.mode, Is.EqualTo(Mode.Attacks));
        Assert.That(b.threshold, Is.EqualTo(0.75f));
        Assert.That(b.maxAttacksPerBar, Is.EqualTo(3));
        Assert.That(b.velocityBoost, Is.EqualTo(20));
        Assert.That(b.offVelocityCut, Is.EqualTo(5));
        Assert.That(b.fillMode, Is.EqualTo(Fill.Follow));
        Assert.That(b.lanes, Is.EqualTo(AccentLanes.All), "V4 fields keep their defaults");

        c.accentFollow = Mode.Reinforce; // an edit after the migration
        c.MigrateLegacyAccentFields();
        Assert.That(c.accentFollowSettings.mode, Is.EqualTo(Mode.Reinforce), "runs once");
    }

    [Test]
    public void BassCard_WithoutLegacyKeys_KeepsTheBlock()
    {
        var c = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
        c.accentFollowSettings.threshold = 0.4f;
        c.MigrateLegacyAccentFields();
        Assert.That(c.accentFollowSettings.threshold, Is.EqualTo(0.4f));
        Assert.That(c.accentFollow, Is.EqualTo(Mode.Off));
    }

    // No JsonUtility round-trip here: JsonUtility ignores [FormerlySerializedAs]
    // (seen in the V4 suite, 2026-11-20), so it cannot stand in for an asset
    // load. The real YAML path is checked on ALWTTT's TEST_Bass_StyleBundle.

    // ------------------------------------------------------------------
    // orchestrator gates (Dbg1Fixtures + FNV idiom)
    // ------------------------------------------------------------------

    private static BackingCardConfigSO Backing(Mode mode, System.Action<AccentFollowSettings> tweak = null)
    {
        var c = ScriptableObject.CreateInstance<BackingCardConfigSO>();
        c.accentFollowSettings.mode = mode;
        tweak?.Invoke(c.accentFollowSettings);
        return c;
    }

    private static BasslineCardConfigSO Bass(Mode mode, System.Action<AccentFollowSettings> tweak = null)
    {
        var c = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
        c.accentFollowSettings.mode = mode;
        tweak?.Invoke(c.accentFollowSettings);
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

    private static ChordProgressionData Prog() => Dbg1Fixtures.Progression("CompAccProg",
        (ScaleDegree.Tonic, ChordQuality.Major));

    private static int Notes(Melanchall.DryWetMidi.Core.MidiFile f)
        => Melanchall.DryWetMidi.Interaction.NotesManagingUtilities.GetNotes(f).Count;

    [Test]
    public void BackingFollow_WithoutRhythm_IsByteIdenticalToOff()
    {
        var orch = Dbg1Fixtures.Orchestrator(Dbg1Fixtures.Settings());
        var inst = Dbg1Fixtures.Instrument();
        var prog = Prog();

        ulong Render(Mode m) => Dbg1Fixtures.Fnv(Dbg1Fixtures.Render(orch, Dbg1Fixtures.Part(
            Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog, style: Backing(m))),
            null, seed: 7).merged);

        var off = Render(Mode.Off);
        Assert.That(Render(Mode.Reinforce), Is.EqualTo(off));
        Assert.That(Render(Mode.Attacks), Is.EqualTo(off));
        Assert.That(Render(Mode.AttacksAndGaps), Is.EqualTo(off));
    }

    [Test]
    public void BackingOff_WithRhythm_IsByteIdenticalToNoCard()
    {
        var orch = Dbg1Fixtures.OrchestratorWithRhythm(Dbg1Fixtures.Settings());
        var inst = Dbg1Fixtures.Instrument();
        var kit = Dbg1Fixtures.Kit();
        var prog = Prog();
        var drums = Dbg1Fixtures.DrumPattern("CompAccDrums");

        ulong Render(TrackStyleBundleSO style) => Dbg1Fixtures.Fnv(Dbg1Fixtures.Render(orch,
            Dbg1Fixtures.Part(RhythmTrack(kit, drums),
                Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog, style: style)),
            null, seed: 7).merged);

        Assert.That(Render(Backing(Mode.Off)), Is.EqualTo(Render(null)));
    }

    [Test]
    public void BackingAttacks_ListedBeforeDrums_StillHearsThem_ReStrikesOnBeat3Kick()
    {
        var orch = Dbg1Fixtures.OrchestratorWithRhythm(Dbg1Fixtures.Settings());
        var inst = Dbg1Fixtures.Instrument();
        var kit = Dbg1Fixtures.Kit();
        var prog = Prog(); // one chord, whole bar, Block
        var drums = Dbg1Fixtures.DrumPattern("CompAccDrums"); // kick 110 on 1 and 3

        (int notes, ulong hash) Render(Mode m)
        {
            var r = Dbg1Fixtures.Render(orch, Dbg1Fixtures.Part(
                Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog, style: Backing(m)),
                RhythmTrack(kit, drums)), // Backing FIRST in the list (D1=D)
                null, seed: 7);
            var stem = r.stemsByMusician[new MusicianTrackKey(Dbg1Fixtures.Musician, TrackRole.Backing)];
            return (Notes(stem), Dbg1Fixtures.Fnv(r.merged));
        }

        var off = Render(Mode.Off);
        var att = Render(Mode.Attacks);
        Assert.That(off.notes, Is.GreaterThan(0));
        Assert.That(att.notes, Is.EqualTo(2 * off.notes), "the chord re-struck on the beat-3 kick");
        Assert.That(Render(Mode.Attacks).hash, Is.EqualTo(att.hash), "determinism");
        Assert.That(Render(Mode.Reinforce).notes, Is.EqualTo(off.notes));
    }

    [Test]
    public void Bass_AvoidsTheBeatTheChordsAlreadyStruck_UnlessSharing()
    {
        var orch = Dbg1Fixtures.OrchestratorWithRhythm(Dbg1Fixtures.Settings());
        var inst = Dbg1Fixtures.Instrument();
        var kit = Dbg1Fixtures.Kit();
        var prog = Prog();
        var drums = Dbg1Fixtures.DrumPattern("CompAccDrums");

        int BassNotes(Mode chords, bool avoid)
        {
            var r = Dbg1Fixtures.Render(orch, Dbg1Fixtures.Part(
                RhythmTrack(kit, drums),
                Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog, style: Backing(chords)),
                Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog,
                    style: Bass(Mode.Attacks, b => b.avoidClaimedAccents = avoid))),
                null, seed: 7);
            return Notes(r.stemsByMusician[new MusicianTrackKey(Dbg1Fixtures.Musician, TrackRole.Bassline)]);
        }

        Assert.That(BassNotes(Mode.Off, avoid: true), Is.EqualTo(2), "nobody claimed beat 3");
        Assert.That(BassNotes(Mode.Attacks, avoid: true), Is.EqualTo(1), "the chords took beat 3");
        Assert.That(BassNotes(Mode.Attacks, avoid: false), Is.EqualTo(2), "unison on purpose");
    }

    [Test]
    public void BassMigratedCard_RendersLikeACardSetThroughTheBlock()
    {
        var orch = Dbg1Fixtures.OrchestratorWithRhythm(Dbg1Fixtures.Settings());
        var inst = Dbg1Fixtures.Instrument();
        var kit = Dbg1Fixtures.Kit();
        var prog = Prog();
        var drums = Dbg1Fixtures.DrumPattern("CompAccDrums", denseKick: true);

        var legacy = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
        legacy.SetLegacyAccentFieldsForTest(Mode.Attacks, 0.6f, 4, 16, 8, Fill.Gap);
        legacy.MigrateLegacyAccentFields();
        var fresh = Bass(Mode.Attacks);

        ulong Render(BasslineCardConfigSO card) => Dbg1Fixtures.Fnv(Dbg1Fixtures.Render(orch,
            Dbg1Fixtures.Part(RhythmTrack(kit, drums),
                Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, style: card)),
            null, seed: 7).merged);

        Assert.That(Render(legacy), Is.EqualTo(Render(fresh)));
    }

    // ------------------------------------------------------------------
    // MGP-COMP-ACCENT-2 (D11=A / D12): Random mode and the readback
    // ------------------------------------------------------------------

    [Test]
    public void ResolveRandom_NotRandom_ReturnsTheCardBlockItself()
    {
        var card = S(Mode.Attacks);
        Assert.That(AccentFollowPlanner.ResolveRandom(card, 123, out bool r), Is.SameAs(card));
        Assert.That(r, Is.False);
        Assert.That(AccentFollowPlanner.ResolveRandom(null, 123, out r), Is.Null);
        Assert.That(r, Is.False);
    }

    [Test]
    public void ResolveRandom_IsDeterministic_PicksFromTheLists_KeepsTheCardNumbers()
    {
        var card = S(Mode.Random, cap: 2);
        card.threshold = 0.35f;
        var seen = new HashSet<string>();
        for (int seed = 0; seed < 200; seed++)
        {
            var a = AccentFollowPlanner.ResolveRandom(card, seed, out bool r);
            var b = AccentFollowPlanner.ResolveRandom(card, seed, out _);
            Assert.That(r, Is.True);
            Assert.That(a, Is.Not.SameAs(card), "the card block is never written");
            Assert.That(card.mode, Is.EqualTo(Mode.Random));
            Assert.That(AccentFollowPlanner.RandomModes, Does.Contain(a.mode));
            Assert.That(AccentFollowPlanner.RandomStabs, Does.Contain(a.stabBeats));
            Assert.That(AccentFollowPlanner.RandomLanes, Does.Contain(a.lanes));
            Assert.That(a.maxAttacksPerBar, Is.EqualTo(2));
            Assert.That(a.threshold, Is.EqualTo(0.35f));
            Assert.That((b.mode, b.stabBeats, b.lanes, b.fullChordOnAccent, b.fillEntryHit, b.fillCloseHit),
                Is.EqualTo((a.mode, a.stabBeats, a.lanes, a.fullChordOnAccent, a.fillEntryHit, a.fillCloseHit)));
            seen.Add($"{a.mode}|{a.stabBeats}|{a.lanes}|{a.fullChordOnAccent}|{a.fillEntryHit}|{a.fillCloseHit}");
        }
        Assert.That(seen.Count, Is.GreaterThan(20), "the seed explores many combinations");
    }

    [Test]
    public void BackingRandom_RendersTheResolvedCombination_AndReportsIt()
    {
        var orch = Dbg1Fixtures.OrchestratorWithRhythm(Dbg1Fixtures.Settings());
        var inst = Dbg1Fixtures.Instrument();
        var kit = Dbg1Fixtures.Kit();
        var prog = Prog();
        var drums = Dbg1Fixtures.DrumPattern("CompAccDrums");
        var key = new MusicianTrackKey(Dbg1Fixtures.Musician, TrackRole.Backing);

        PartRender Render(BackingCardConfigSO style) => Dbg1Fixtures.Render(orch, Dbg1Fixtures.Part(
            RhythmTrack(kit, drums),
            Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog, style: style)),
            null, seed: 7);

        var rnd = Render(Backing(Mode.Random));
        var rb = rnd.resolvedByTrack[key].accentFollow;
        Assert.That(rb, Is.Not.Null);
        Assert.That(rb.fromRandom, Is.True);
        Assert.That(rb.heard, Is.True);
        Assert.That(rb.settings.mode, Is.Not.EqualTo(Mode.Random));

        // The same combination set by hand renders the same bytes.
        var fixedStyle = Backing(rb.settings.mode, b =>
        {
            b.stabBeats = rb.settings.stabBeats; b.lanes = rb.settings.lanes;
            b.fullChordOnAccent = rb.settings.fullChordOnAccent;
            b.fillEntryHit = rb.settings.fillEntryHit; b.fillCloseHit = rb.settings.fillCloseHit;
        });
        var by = Render(fixedStyle);
        Assert.That(Dbg1Fixtures.Fnv(by.merged), Is.EqualTo(Dbg1Fixtures.Fnv(rnd.merged)));
        Assert.That(by.resolvedByTrack[key].accentFollow.fromRandom, Is.False);
        Assert.That(Dbg1Fixtures.Fnv(Render(Backing(Mode.Random)).merged),
            Is.EqualTo(Dbg1Fixtures.Fnv(rnd.merged)), "determinism");

        Assert.That(Render(Backing(Mode.Off)).resolvedByTrack[key].accentFollow, Is.Null,
            "Off reports nothing");
    }

    [Test]
    public void BassAttacks_ReportsWhatItDid()
    {
        var orch = Dbg1Fixtures.OrchestratorWithRhythm(Dbg1Fixtures.Settings());
        var inst = Dbg1Fixtures.Instrument();
        var kit = Dbg1Fixtures.Kit();
        var prog = Prog();
        var drums = Dbg1Fixtures.DrumPattern("CompAccDrums");
        var r = Dbg1Fixtures.Render(orch, Dbg1Fixtures.Part(
            RhythmTrack(kit, drums),
            Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, style: Bass(Mode.Attacks))),
            null, seed: 7);
        var rb = r.resolvedByTrack[new MusicianTrackKey(Dbg1Fixtures.Musician, TrackRole.Bassline)].accentFollow;
        Assert.That(rb, Is.Not.Null);
        Assert.That(rb.heard, Is.True);
        Assert.That(rb.settings.mode, Is.EqualTo(Mode.Attacks));
        Assert.That(rb.attacks, Is.EqualTo(1), "re-struck on the beat-3 kick");
    }

    // MGP-BASS-TILE-1: a progression shorter than the part repeats in the bass,
    // as in the chords (before: one pass, then silence).
    [Test]
    public void Bass_RepeatsAShortProgression_ToTheEndOfThePart()
    {
        var orch = Dbg1Fixtures.Orchestrator(Dbg1Fixtures.Settings());
        var inst = Dbg1Fixtures.Instrument();
        var prog = Prog(); // 1 bar
        var key = new MusicianTrackKey(Dbg1Fixtures.Musician, TrackRole.Bassline);

        int BassNotes(int measures)
        {
            var part = Dbg1Fixtures.Part(Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog,
                style: Bass(Mode.Off)));
            part.Measures = measures;
            return Notes(Dbg1Fixtures.Render(orch, part, null, seed: 7).stemsByMusician[key]);
        }

        int one = BassNotes(1);
        Assert.That(one, Is.GreaterThan(0));
        Assert.That(BassNotes(4), Is.EqualTo(4 * one), "one pass per bar, all four bars");
    }
}
}
