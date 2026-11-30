#if UNITY_EDITOR
// WH-1d — the drums mark the harmonic-rhythm plan (D1–D9,
// Documentation~/research/2026-11-28-wh1d-pruebas/decisiones.md and
// resultados-2026-11-28.md).
//   1. Plan additions: SwingEighth = a third of a beat; lead-in points
//      (OnBeat / BeatBefore / Sixteenth), every other change, never on the
//      first chord.
//   2. DrumPushPlanner (pure): first chord on the ground; Move / Add kick;
//      crash every / every other change; a crash on the beat moves; D4 the
//      fill flows into the push; hat muted on the 1; ghost-kick lead-in; a
//      card that marks nothing is the identity.
//   3. Orchestrator: the prepass plan is the chords' plan (kick on the
//      chords' push instants); no plan / a card that does not mark is
//      byte-identical; the chords and bass of WH-1b do not change when the
//      drums mark; the bass dead note; the Pocket bass follows the moved kick.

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
using DHit = MidiGenPlay.Composition.DrumFillPlanner.Hit;
using HR = MidiGenPlay.Composition.HarmonicRhythmPlanner;
using Mark = MidiGenPlay.Composition.HarmonicRhythmMarkSettings;

namespace MidiGenPlay.Tests.Editor
{
public class DrumPushPlannerTests
{
    // ------------------------------------------------------------------
    // helpers
    // ------------------------------------------------------------------

    private static HR.Options O(double ant = 0.5,
        HarmonicRhythmSettings.Lead lead = HarmonicRhythmSettings.Lead.Off, bool alt = false)
        => new HR.Options { anticipation = ant, density = 1, phraseBars = 4, seed = 7, lead = lead, leadAlternate = alt };

    /// <summary>One chord per bar, <paramref name="bars"/> bars (4/4): changes on 4, 8, 12…</summary>
    private static List<HR.Entry> PlanBars(int bars, HR.Options o)
    {
        var ev = Enumerable.Range(0, bars).Select(b => new HR.Event(b * 4, 4)).ToList();
        return HR.Plan(ev, 4, o, bars);
    }

    private static DHit H(GeneralMidiPercussion i, double beat, int v = 100)
        => DrumPushPlanner.MakeHit(i, beat, v, 4);

    /// <summary>Kick on 1 and 3, closed hat on every eighth, <paramref name="bars"/> bars.</summary>
    private static List<DHit> Groove(int bars)
    {
        var l = new List<DHit>();
        for (int b = 0; b < bars; b++)
        {
            l.Add(H(GeneralMidiPercussion.BassDrum1, b * 4));
            l.Add(H(GeneralMidiPercussion.BassDrum1, b * 4 + 2));
            for (int e = 0; e < 8; e++) l.Add(H(GeneralMidiPercussion.ClosedHiHat, b * 4 + e * 0.5, 80));
        }
        return l;
    }

    private static double[] At(IEnumerable<DHit> h, System.Func<GeneralMidiPercussion, bool> f)
        => h.Where(x => f(x.instrument)).Select(x => x.Beat).OrderBy(x => x).ToArray();
    private static bool IsKick(GeneralMidiPercussion p) => p == GeneralMidiPercussion.BassDrum1 || p == GeneralMidiPercussion.AcousticBassDrum;
    private static bool IsCrash(GeneralMidiPercussion p) => p == GeneralMidiPercussion.CrashCymbal1;

    private static Mark M(Mark.Kick k = Mark.Kick.Move, Mark.Crash c = Mark.Crash.Off,
                          Mark.HatOnOne hat = Mark.HatOnOne.Keep, bool lead = true)
        => new Mark { kick = k, crash = c, hatOnOne = hat, leadIn = lead };

    // ------------------------------------------------------------------
    // 1. the plan (WH-1d additions)
    // ------------------------------------------------------------------

    [Test]
    public void SwingEighth_IsAThirdOfABeat()
    {
        Assert.That(HarmonicRhythmSettings.AnticipationBeats(HarmonicRhythmSettings.Anticipation.SwingEighth),
            Is.EqualTo(1.0 / 3.0).Within(1e-12));
        var p = PlanBars(2, O(ant: 1.0 / 3.0));
        Assert.That(p[1].at, Is.EqualTo(4 - 1.0 / 3.0).Within(1e-9));
    }

    [Test]
    public void LeadBeat_ThreePlaces()
    {
        Assert.That(HR.LeadBeat(3.5, HarmonicRhythmSettings.Lead.OnBeat), Is.EqualTo(3).Within(1e-9));
        Assert.That(HR.LeadBeat(3.75, HarmonicRhythmSettings.Lead.OnBeat), Is.EqualTo(3).Within(1e-9));
        Assert.That(HR.LeadBeat(4.0, HarmonicRhythmSettings.Lead.OnBeat), Is.EqualTo(3).Within(1e-9), "strictly before");
        Assert.That(HR.LeadBeat(3.5, HarmonicRhythmSettings.Lead.BeatBefore), Is.EqualTo(2.5).Within(1e-9));
        Assert.That(HR.LeadBeat(3.5, HarmonicRhythmSettings.Lead.Sixteenth), Is.EqualTo(3.25).Within(1e-9));
    }

    [Test]
    public void Plan_LeadIns_OnPushedChangesOnly_EveryOtherWhenAsked()
    {
        var p = PlanBars(4, O(lead: HarmonicRhythmSettings.Lead.BeatBefore));
        Assert.That(p[0].HasLead, Is.False, "the first chord is on the ground");
        Assert.That(p.Skip(1).Select(e => e.leadAt), Is.EqualTo(new[] { 2.5, 6.5, 10.5 }).Within(1e-9));
        Assert.That(p.Skip(1).Select(e => e.pushIndex), Is.EqualTo(new[] { 0, 1, 2 }));

        var alt = PlanBars(4, O(lead: HarmonicRhythmSettings.Lead.BeatBefore, alt: true));
        Assert.That(alt.Select(e => e.HasLead), Is.EqualTo(new[] { false, true, false, true }));

        var none = PlanBars(4, O());
        Assert.That(none.Any(e => e.HasLead), Is.False, "Lead.Off (default)");
    }

    // ------------------------------------------------------------------
    // 2. DrumPushPlanner
    // ------------------------------------------------------------------

    [Test]
    public void Move_TheKickOfTheBeatGoesToThePush_FirstChordUntouched()
    {
        var o = DrumPushPlanner.Apply(Groove(4), PlanBars(4, O()), M(), null, 4, 16);
        Assert.That(At(o, IsKick), Is.EqualTo(new[] { 0, 2, 3.5, 6, 7.5, 10, 11.5, 14 }).Within(1e-9));
    }

    [Test]
    public void Add_KeepsTheKickOfTheBeat()
    {
        var o = DrumPushPlanner.Apply(Groove(4), PlanBars(4, O()), M(Mark.Kick.Add), null, 4, 16);
        Assert.That(At(o, IsKick), Is.EqualTo(new[] { 0, 2, 3.5, 4, 6, 7.5, 8, 10, 11.5, 12, 14 }).Within(1e-9));
    }

    [Test]
    public void Crash_EveryChange_EveryOther_AndAGrooveCrashMoves()
    {
        var plan = PlanBars(4, O());
        Assert.That(At(DrumPushPlanner.Apply(Groove(4), plan, M(c: Mark.Crash.EveryChange), null, 4, 16), IsCrash),
            Is.EqualTo(new[] { 3.5, 7.5, 11.5 }).Within(1e-9));
        Assert.That(At(DrumPushPlanner.Apply(Groove(4), plan, M(c: Mark.Crash.AlternateChanges), null, 4, 16), IsCrash),
            Is.EqualTo(new[] { 3.5, 11.5 }).Within(1e-9));

        var g = Groove(4);
        g.Add(H(GeneralMidiPercussion.CrashCymbal1, 8, 120)); // e.g. the crash after a fill
        var o = DrumPushPlanner.Apply(g, plan, M(c: Mark.Crash.Off), null, 4, 16);
        Assert.That(At(o, IsCrash), Is.EqualTo(new[] { 7.5 }).Within(1e-9), "a crash on the beat always moves");
        Assert.That(o.First(x => IsCrash(x.instrument)).velocity, Is.EqualTo(120));
    }

    [Test]
    public void Fill_FlowsIntoThePush()
    {
        var g = Groove(2);
        var fill = new DrumFillPlanner.FillChoice { measure = 0, startBeat = 2 };
        g.RemoveAll(x => x.Beat >= 2 && x.Beat < 4 && x.instrument == GeneralMidiPercussion.ClosedHiHat);
        for (int k = 0; k < 8; k++) g.Add(H(GeneralMidiPercussion.AcousticSnare, 2 + k * 0.25, 70 + k * 5));
        var o = DrumPushPlanner.Apply(g, PlanBars(2, O()), M(c: Mark.Crash.EveryChange),
                                      new[] { fill }, 4, 8);
        Assert.That(At(o, p => p == GeneralMidiPercussion.AcousticSnare),
            Is.EqualTo(new[] { 2, 2.25, 2.5, 2.75, 3, 3.25 }).Within(1e-9), "fill cut at the push");
        Assert.That(At(o, IsCrash), Is.EqualTo(new[] { 3.5 }).Within(1e-9));
    }

    [Test]
    public void HatOnOne_Mute_RemovesTheTimeKeeperOnTheBeat()
    {
        var o = DrumPushPlanner.Apply(Groove(2), PlanBars(2, O()), M(hat: Mark.HatOnOne.Mute), null, 4, 8);
        var hats = At(o, p => p == GeneralMidiPercussion.ClosedHiHat);
        Assert.That(hats, Has.No.Member(4.0));
        Assert.That(hats, Has.Member(3.5));
        Assert.That(hats.Length, Is.EqualTo(15));
    }

    [Test]
    public void LeadIn_GhostKick_NeverOverARealKick()
    {
        var plan = PlanBars(2, O(lead: HarmonicRhythmSettings.Lead.OnBeat)); // lead on 3
        var o = DrumPushPlanner.Apply(Groove(2), plan, M(), null, 4, 8);
        var ghost = o.Single(x => IsKick(x.instrument) && System.Math.Abs(x.Beat - 3) < 1e-9);
        Assert.That(ghost.velocity, Is.EqualTo(DrumPushPlanner.GhostVelocity));

        var bb = PlanBars(2, O(lead: HarmonicRhythmSettings.Lead.BeatBefore)); // 2.5
        var g = Groove(2); g.Add(H(GeneralMidiPercussion.BassDrum1, 2.5, 100));
        var o2 = DrumPushPlanner.Apply(g, bb, M(), null, 4, 8);
        Assert.That(o2.Single(x => IsKick(x.instrument) && System.Math.Abs(x.Beat - 2.5) < 1e-9).velocity,
            Is.EqualTo(100), "a real kick there stays");

        var off = DrumPushPlanner.Apply(Groove(2), plan, M(lead: false), null, 4, 8);
        Assert.That(At(off, IsKick), Has.No.Member(3.0));
    }

    [Test]
    public void NothingMarked_IsTheIdentity()
    {
        var g = Groove(4);
        var none = new Mark { kick = Mark.Kick.Off, leadIn = false };
        Assert.That(none.Marks, Is.False);
        var o = DrumPushPlanner.Apply(g, PlanBars(4, O()), none, null, 4, 16);
        Assert.That(o.Select(x => (x.instrument, x.Beat, x.velocity)),
            Is.EqualTo(g.Select(x => (x.instrument, x.Beat, x.velocity))));
        Assert.That(DrumPushPlanner.Apply(g, null, M(), null, 4, 16).Count, Is.EqualTo(g.Count), "no plan");
    }

    // ------------------------------------------------------------------
    // 3. orchestrator
    // ------------------------------------------------------------------

    private static ChordProgressionData TwoBarsEach()
    {
        var p = Dbg1Fixtures.Progression("WH1dProg",
            (ScaleDegree.Tonic, ChordQuality.Major), (ScaleDegree.Subdominant, ChordQuality.Major));
        p.Measures = 4;
        p.events[0].startStep = 0;  p.events[0].lengthSteps = 32;
        p.events[1].startStep = 32; p.events[1].lengthSteps = 32;
        return p;
    }

    private static BackingCardConfigSO Backing(HarmonicRhythmSettings.Anticipation ant,
        HarmonicRhythmSettings.Lead lead = HarmonicRhythmSettings.Lead.Off)
    {
        var c = ScriptableObject.CreateInstance<BackingCardConfigSO>();
        c.harmonicRhythm.anticipation = ant;
        c.harmonicRhythm.lead = lead;
        return c;
    }

    private static RhythmCardConfigSO Drums(Mark mark)
    {
        var c = ScriptableObject.CreateInstance<RhythmCardConfigSO>();
        c.harmonicRhythmMark = mark;
        return c;
    }

    private static PartRender Render(BackingCardConfigSO backing, RhythmCardConfigSO drums,
                                     BasslineCardConfigSO bass = null, bool withDrums = true)
    {
        var settings = Dbg1Fixtures.Settings();
        var orch = Dbg1Fixtures.OrchestratorWithRhythm(settings);
        var inst = Dbg1Fixtures.Instrument();
        var prog = TwoBarsEach();
        var tracks = new List<SongConfig.PartConfig.TrackConfig>
        {
            Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog, style: backing),
            Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, style: bass),
        };
        if (withDrums)
            tracks.Add(new SongConfig.PartConfig.TrackConfig
            {
                Role = TrackRole.Rhythm,
                MusicianId = Dbg1Fixtures.Musician,
                PercussionInstrument = Dbg1Fixtures.Kit(),
                Parameters = new TrackParameters { Pattern = Dbg1Fixtures.DrumPattern("WH1dDrums"), Style = drums },
            });
        var part = Dbg1Fixtures.Part(tracks.ToArray());
        part.Measures = 8;
        return Dbg1Fixtures.Render(orch, part, null, seed: 7);
    }

    private static MidiFile Stem(PartRender r, TrackRole role)
        => r.stemsByMusician[new MusicianTrackKey(Dbg1Fixtures.Musician, role)];

    private static double[] Beats(MidiFile f, System.Func<Melanchall.DryWetMidi.Interaction.Note, bool> pick)
    {
        var tpq = ((TicksPerQuarterNoteTimeDivision)f.TimeDivision).TicksPerQuarterNote;
        return f.GetNotes().Where(pick).Select(n => n.Time / (double)tpq).Distinct().OrderBy(x => x).ToArray();
    }

    private static double[] FromFirst(double[] b) => b.Select(x => x - b[0]).ToArray();

    private static bool KickNote(Melanchall.DryWetMidi.Interaction.Note n)
        => n.NoteNumber == (int)GeneralMidiPercussion.AcousticBassDrum || n.NoteNumber == (int)GeneralMidiPercussion.BassDrum1;

    [Test]
    public void Kick_LandsOnTheChordsPushInstants()
    {
        var r = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth), Drums(M()));
        var chords = FromFirst(Beats(Stem(r, TrackRole.Backing), n => true));
        Assert.That(chords, Is.EqualTo(new[] { 0, 7.5, 15.5, 23.5 }).Within(1e-6), "WH-1b, unchanged");

        var drums = Stem(r, TrackRole.Rhythm);
        double t0 = Beats(drums, n => true)[0];
        var kicks = Beats(drums, KickNote).Select(x => x - t0).ToArray();
        foreach (var push in new[] { 7.5, 15.5, 23.5 })
            Assert.That(kicks, Has.Some.EqualTo(push).Within(1e-6), $"kick on the push {push}");
        foreach (var beat in new[] { 8.0, 16, 24 })
            Assert.That(kicks, Has.None.EqualTo(beat).Within(1e-6), $"Move: no kick on {beat}");
        Assert.That(kicks, Has.Some.EqualTo(0).Within(1e-6), "the first chord is on the ground");
    }

    [Test]
    public void NoPlan_OrACardThatDoesNotMark_IsByteIdentical()
    {
        ulong Drm(PartRender r) => Dbg1Fixtures.Fnv(Stem(r, TrackRole.Rhythm));
        var off = Backing(HarmonicRhythmSettings.Anticipation.Off);
        var plain = Drm(Render(off, null));
        Assert.That(Drm(Render(off, Drums(M()))), Is.EqualTo(plain), "a marking card without a plan");
        Assert.That(Drm(Render(off, Drums(new Mark()))), Is.EqualTo(plain), "the defaults without a plan");

        var on = Backing(HarmonicRhythmSettings.Anticipation.Eighth);
        var none = new Mark { kick = Mark.Kick.Off, leadIn = false };
        Assert.That(Drm(Render(on, Drums(none))), Is.EqualTo(plain), "a plan, but the card marks nothing");
        Assert.That(Drm(Render(on, null)), Is.EqualTo(plain), "no drum card: nothing marks (the block lives on the card)");
        Assert.That(Drm(Render(on, Drums(new Mark()))), Is.Not.EqualTo(plain), "the defaults (Add) mark the plan");
    }

    [Test]
    public void ChordsAndBass_OfWH1b_DoNotChange_WhenTheDrumsMark()
    {
        ulong S(PartRender r, TrackRole role) => Dbg1Fixtures.Fnv(Stem(r, role));
        var a = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth), Drums(new Mark { kick = Mark.Kick.Off, leadIn = false }));
        var b = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth), Drums(M(c: Mark.Crash.EveryChange)));
        Assert.That(S(b, TrackRole.Backing), Is.EqualTo(S(a, TrackRole.Backing)));
        Assert.That(S(b, TrackRole.Bassline), Is.EqualTo(S(a, TrackRole.Bassline)));

        var noDrums = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth), null, withDrums: false);
        Assert.That(S(b, TrackRole.Backing), Is.EqualTo(S(noDrums, TrackRole.Backing)),
            "the prepass changes nothing in the chords");

        var again = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth), Drums(M(c: Mark.Crash.EveryChange)));
        Assert.That(Dbg1Fixtures.Fnv(again.merged), Is.EqualTo(Dbg1Fixtures.Fnv(b.merged)), "determinism");
    }

    [Test]
    public void LeadIn_BassDeadNote_AndGhostKick_OneBeatBeforeThePush()
    {
        var r = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth, HarmonicRhythmSettings.Lead.BeatBefore),
                       Drums(M()));
        var bass = Stem(r, TrackRole.Bassline);
        var tpq = ((TicksPerQuarterNoteTimeDivision)bass.TimeDivision).TicksPerQuarterNote;
        var notes = bass.GetNotes().OrderBy(n => n.Time).ToList();
        double b0 = notes[0].Time / (double)tpq;
        var dead = notes.Where(n => n.Velocity == HR.LeadDeadVelocity).Select(n => n.Time / (double)tpq - b0).ToArray();
        Assert.That(dead, Is.EqualTo(new[] { 6.5, 14.5, 22.5 }).Within(1e-6));

        var drums = Stem(r, TrackRole.Rhythm);
        var dtpq = ((TicksPerQuarterNoteTimeDivision)drums.TimeDivision).TicksPerQuarterNote;
        double t0 = Beats(drums, n => true)[0];
        var ghosts = drums.GetNotes().Where(n => KickNote(n) && n.Velocity == DrumPushPlanner.GhostVelocity)
                          .Select(n => n.Time / (double)dtpq - t0).ToArray();
        Assert.That(ghosts, Is.EqualTo(new[] { 6.5, 14.5, 22.5 }).Within(1e-6));

        var noLead = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth), Drums(M()));
        Assert.That(Dbg1Fixtures.Fnv(Stem(r, TrackRole.Backing)), Is.EqualTo(Dbg1Fixtures.Fnv(Stem(noLead, TrackRole.Backing))),
            "the chords do not play the lead-in");
    }

    [Test]
    public void PocketBass_FollowsTheMovedKick()
    {
        var pocket = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
        pocket.pocketMode = BasslineCardConfigSO.PocketCouplingMode.SlapPocket;
        pocket.followHarmonicRhythm = false; // only the drums tell it
        var marked = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth), Drums(M()), pocket);
        var bass = Stem(marked, TrackRole.Bassline);
        var onsets = FromFirst(Beats(bass, n => true));
        Assert.That(onsets, Has.Some.EqualTo(7.5).Within(1e-6), "the bass plays with the pushed kick");

        var plain = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth),
                           Drums(new Mark { kick = Mark.Kick.Off, leadIn = false }), pocket);
        Assert.That(FromFirst(Beats(Stem(plain, TrackRole.Bassline), n => true)),
            Has.None.EqualTo(7.5).Within(1e-6), "without the mark the kick (and the bass) stay on the beat");
    }
}
}
#endif
