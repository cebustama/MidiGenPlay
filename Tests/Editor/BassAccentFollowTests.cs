using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Standards;
using MidiGenPlay.Composition;
using MidiGenPlay;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;

namespace MidiGenPlay.Tests.Editor
{
// MGP-BASS-ACCENT-1 — the bass follows the Rhythm track's published accents.
// Pure planner (BassAccentFollow.PlanEvent), fill tagging (AccentDeriver.
// MarkFills) and the orchestrator gates: Off / no source => byte-identical,
// Rhythm composes first (D0=A), determinism.
public class BassAccentFollowTests
{
    // ------------------------------------------------------------------
    // helpers
    // ------------------------------------------------------------------

    private static MidiGenerator.AccentPoint A(double beat, float w, bool fill = false)
        => new MidiGenerator.AccentPoint { beat = beat, weight = w, isFill = fill };

    private static BassAccentFollow.Atom At(double start, double dur, int vel,
        bool canAttack = true, int source = 0)
        => new BassAccentFollow.Atom
        {
            start = start, dur = dur, velocity = vel, source = source, canAttack = canAttack,
        };

    private static BassAccentFollow.Settings S(
        BasslineCardConfigSO.AccentFollowMode mode, int cap = 4,
        BasslineCardConfigSO.AccentFillMode fill = BasslineCardConfigSO.AccentFillMode.Gap)
        => new BassAccentFollow.Settings
        {
            mode = mode, threshold = 0.6f, maxAttacksPerBar = cap,
            boost = 16, offCut = 8, fillMode = fill,
        };

    // Rock bar: kick 1, snare 2, kick 3 + "and of 3", snare 4, hats on eighths.
    private static List<MidiGenerator.AccentPoint> RockBar() => new List<MidiGenerator.AccentPoint>
    {
        A(0, 1f), A(0.5, 0.2f), A(1, 0.85f), A(1.5, 0.2f),
        A(2, 0.9f), A(2.5, 0.75f), A(3, 0.85f), A(3.5, 0.2f),
    };

    private static List<BassAccentFollow.Atom> Plan(
        IReadOnlyList<BassAccentFollow.Atom> atoms,
        IReadOnlyList<MidiGenerator.AccentPoint> acc,
        BassAccentFollow.Settings s,
        Dictionary<int, int> budget = null)
        => BassAccentFollow.PlanEvent(atoms, acc, s, 4, budget ?? new Dictionary<int, int>());

    // ------------------------------------------------------------------
    // pure planner
    // ------------------------------------------------------------------

    [Test]
    public void Off_IsIdentity()
    {
        var atoms = new[] { At(0, 4, 96) };
        var r = Plan(atoms, RockBar(), S(BasslineCardConfigSO.AccentFollowMode.Off));
        Assert.That(r.Count, Is.EqualTo(1));
        Assert.That(r[0].velocity, Is.EqualTo(96));
        Assert.That(r[0].dur, Is.EqualTo(4));
    }

    [Test]
    public void Reinforce_BoostsOnAccent_CutsOffAccent_NoNewNotes()
    {
        // eighth pulse over one bar
        var atoms = Enumerable.Range(0, 8).Select(i => At(i * 0.5, 0.5, 80, source: i)).ToList();
        var r = Plan(atoms, RockBar(), S(BasslineCardConfigSO.AccentFollowMode.Reinforce));

        Assert.That(r.Count, Is.EqualTo(8), "Reinforce never adds notes");
        var on = new HashSet<double> { 0, 1, 2, 2.5, 3 };
        foreach (var a in r)
            Assert.That(a.velocity, Is.EqualTo(on.Contains(a.start) ? 96 : 72), $"beat {a.start}");
    }

    [Test]
    public void OffCut_NeverPushesBelowFloor()
    {
        Assert.That(BassAccentFollow.CutVelocity(55, 8), Is.EqualTo(50));
        Assert.That(BassAccentFollow.CutVelocity(40, 8), Is.EqualTo(40));
        Assert.That(BassAccentFollow.CutVelocity(90, 8), Is.EqualTo(82));
        Assert.That(BassAccentFollow.CutVelocity(90, 0), Is.EqualTo(90));
    }

    [Test]
    public void Attacks_SplitLongNote_OnStrongAccents_Rearticulated()
    {
        var r = Plan(new[] { At(0, 4, 80) }, RockBar(),
            S(BasslineCardConfigSO.AccentFollowMode.Attacks));

        CollectionAssert.AreEqual(new[] { 0, 1, 2, 2.5, 3 }, r.Select(a => a.start).ToArray());
        Assert.That(r[0].velocity, Is.EqualTo(96), "the 1 is on the kick: reinforced");
        Assert.That(r.Skip(1).All(a => a.isAttack && a.velocity == 96));
        Assert.That(r[0].dur, Is.EqualTo(0.9).Within(1e-9), "re-articulation gap");
        Assert.That(r[2].dur, Is.EqualTo(0.45).Within(1e-9));
        Assert.That(r[4].dur, Is.EqualTo(1.0).Within(1e-9), "last piece runs to the end");
    }

    [Test]
    public void Attacks_CapPerBar_HeaviestWin_TiesToEarlier()
    {
        var r = Plan(new[] { At(0, 4, 80) }, RockBar(),
            S(BasslineCardConfigSO.AccentFollowMode.Attacks, cap: 2));
        // candidates: 2 (.9), 1 (.85), 3 (.85), 2.5 (.75) -> 2 and 1
        CollectionAssert.AreEqual(new[] { 0, 1, 2 }, r.Select(a => a.start).ToArray());
    }

    [Test]
    public void Attacks_RespectMinGap_FromNoteEdges()
    {
        // accent 0.1 beats after the start and 0.1 before the end: no split
        var acc = new[] { A(0.1, 1f), A(0.9, 1f) };
        var r = Plan(new[] { At(0, 1, 80) }, acc, S(BasslineCardConfigSO.AccentFollowMode.Attacks));
        Assert.That(r.Count, Is.EqualTo(1));
    }

    [Test]
    public void Attacks_NeverOnWalkOrPocketHits_ButReinforce()
    {
        var r = Plan(new[] { At(0, 4, 80, canAttack: false) }, RockBar(),
            S(BasslineCardConfigSO.AccentFollowMode.Attacks));
        Assert.That(r.Count, Is.EqualTo(1));
        Assert.That(r[0].velocity, Is.EqualTo(96));
    }

    [Test]
    public void FillAccents_GapLeavesRoom_FollowAttacks()
    {
        var acc = new[] { A(0, 1f), A(2, 1f, fill: true), A(3, 1f, fill: true) };
        var gap = Plan(new[] { At(0, 4, 80) }, acc,
            S(BasslineCardConfigSO.AccentFollowMode.Attacks));
        var follow = Plan(new[] { At(0, 4, 80) }, acc,
            S(BasslineCardConfigSO.AccentFollowMode.Attacks,
              fill: BasslineCardConfigSO.AccentFillMode.Follow));

        Assert.That(gap.Count, Is.EqualTo(1), "Gap: no attacks inside a fill");
        Assert.That(follow.Count, Is.EqualTo(3));
    }

    [Test]
    public void BarBudget_IsSharedAcrossEvents()
    {
        var budget = new Dictionary<int, int>();
        var s = S(BasslineCardConfigSO.AccentFollowMode.Attacks, cap: 1);
        var acc = new[] { A(1, 1f), A(3, 1f) };
        var e1 = Plan(new[] { At(0, 2, 80) }, acc, s, budget);
        var e2 = Plan(new[] { At(2, 2, 80) }, acc, s, budget);
        Assert.That(e1.Count, Is.EqualTo(2));
        Assert.That(e2.Count, Is.EqualTo(1), "the bar's single attack was spent by event 1");
    }

    [Test]
    public void Plan_IsPure_SameInputSameOutput()
    {
        var s = S(BasslineCardConfigSO.AccentFollowMode.Attacks);
        var a = Plan(new[] { At(0, 4, 80) }, RockBar(), s);
        var b = Plan(new[] { At(0, 4, 80) }, RockBar(), s);
        CollectionAssert.AreEqual(a.Select(x => (x.start, x.dur, x.velocity)).ToArray(),
                                  b.Select(x => (x.start, x.dur, x.velocity)).ToArray());
    }

    // ------------------------------------------------------------------
    // fill tagging
    // ------------------------------------------------------------------

    [Test]
    public void MarkFills_TagsFillWindowOnly_NotTheCrashAfter()
    {
        var acc = new List<MidiGenerator.AccentPoint>
            { A(0, 1f), A(3, 1f), A(5, 1f), A(7.5, 1f), A(8, 1f) };
        var fills = new List<DrumFillPlanner.FillChoice>
            { new DrumFillPlanner.FillChoice { measure = 1, startBeat = 2 } }; // beats 6..8
        AccentDeriver.MarkFills(acc, fills, 4);
        CollectionAssert.AreEqual(new[] { false, false, false, true, false },
            acc.Select(a => a.isFill).ToArray());
    }

    // ------------------------------------------------------------------
    // orchestrator gates (Dbg1Fixtures + FNV idiom)
    // ------------------------------------------------------------------

    private static BasslineCardConfigSO Card(BasslineCardConfigSO.AccentFollowMode mode)
    {
        var c = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
        c.accentFollow = mode;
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

    private static ChordProgressionData Prog() => Dbg1Fixtures.Progression("AccProg",
        (ScaleDegree.Tonic, ChordQuality.Major));

    [Test]
    public void FollowOn_WithoutRhythm_IsByteIdenticalToOff()
    {
        var settings = Dbg1Fixtures.Settings();
        var orch = Dbg1Fixtures.Orchestrator(settings);
        var inst = Dbg1Fixtures.Instrument();
        var prog = Prog();

        ulong Render(BasslineCardConfigSO.AccentFollowMode m) => Dbg1Fixtures.Fnv(
            Dbg1Fixtures.Render(orch, Dbg1Fixtures.Part(
                Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, style: Card(m))),
                null, seed: 7).merged);

        var off = Render(BasslineCardConfigSO.AccentFollowMode.Off);
        Assert.That(Render(BasslineCardConfigSO.AccentFollowMode.Reinforce), Is.EqualTo(off));
        Assert.That(Render(BasslineCardConfigSO.AccentFollowMode.Attacks), Is.EqualTo(off));
    }

    [Test]
    public void FollowOn_BassPlayedBeforeDrums_StillHearsThem_AndIsDeterministic()
    {
        var settings = Dbg1Fixtures.Settings();
        var orch = Dbg1Fixtures.OrchestratorWithRhythm(settings);
        var inst = Dbg1Fixtures.Instrument();
        var kit = Dbg1Fixtures.Kit();
        var prog = Prog();
        var drums = Dbg1Fixtures.DrumPattern("AccDrums"); // kick on 1 and 3

        ulong Render(BasslineCardConfigSO.AccentFollowMode m) => Dbg1Fixtures.Fnv(
            Dbg1Fixtures.Render(orch, Dbg1Fixtures.Part(
                Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, style: Card(m)),
                RhythmTrack(kit, drums)), // bass FIRST in the list (D0=A)
                null, seed: 7).merged);

        var off = Render(BasslineCardConfigSO.AccentFollowMode.Off);
        var att1 = Render(BasslineCardConfigSO.AccentFollowMode.Attacks);
        var att2 = Render(BasslineCardConfigSO.AccentFollowMode.Attacks);
        var rein = Render(BasslineCardConfigSO.AccentFollowMode.Reinforce);

        Assert.That(att1, Is.Not.EqualTo(off), "Attacks must change the render");
        Assert.That(rein, Is.Not.EqualTo(off), "Reinforce must change the render");
        Assert.That(att1, Is.Not.EqualTo(rein));
        Assert.That(att1, Is.EqualTo(att2), "determinism");
    }

    [Test]
    public void Attacks_OnBlockBass_ReStrikesOnBeat3Kick()
    {
        var settings = Dbg1Fixtures.Settings();
        var orch = Dbg1Fixtures.OrchestratorWithRhythm(settings);
        var inst = Dbg1Fixtures.Instrument();
        var kit = Dbg1Fixtures.Kit();
        var prog = Prog(); // one chord, whole bar, Block
        var drums = Dbg1Fixtures.DrumPattern("AccDrums"); // kick 110 on 1 and 3

        int BassNotes(BasslineCardConfigSO.AccentFollowMode m)
        {
            var render = Dbg1Fixtures.Render(orch, Dbg1Fixtures.Part(
                RhythmTrack(kit, drums),
                Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, style: Card(m))),
                null, seed: 7);
            var stem = render.stemsByMusician[
                new MusicianTrackKey(Dbg1Fixtures.Musician, TrackRole.Bassline)];
            return Melanchall.DryWetMidi.Interaction.NotesManagingUtilities
                .GetNotes(stem).Count;
        }

        Assert.That(BassNotes(BasslineCardConfigSO.AccentFollowMode.Off), Is.EqualTo(1));
        Assert.That(BassNotes(BasslineCardConfigSO.AccentFollowMode.Attacks), Is.EqualTo(2),
            "one long note re-struck on the beat-3 kick (hats weigh 0.3·(80/127)² < 0.6)");
    }
}
}
