#if UNITY_EDITOR
// WH-1b — the shared harmonic-rhythm plan (D1–D7,
// Documentation~/research/2026-11-28-wh1b-pruebas/decisiones.md).
//   1. Pure planner: first chord on the ground, the rest pushed an eighth,
//      pass 2 pushes the first chord, off-beat / short-previous rules,
//      density as a hash, breath, phrase data, restrike points.
//   2. Apply (D5): the push carries the NEXT chord (its first hit moves and
//      stays tied), the previous chord is cut, push stab for figures that
//      do not play on the 1, restrike only splits sustained hits.
//   3. Orchestrator: Off is byte-identical; chords and bass push on the SAME
//      instants; followHarmonicRhythm = false keeps the bass on the beat.

using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using MidiGenPlay;
using MidiGenPlay.Composition;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;
using Hit = MidiGenPlay.Composition.ChordArticulator.Hit;
using HR = MidiGenPlay.Composition.HarmonicRhythmPlanner;

namespace MidiGenPlay.Tests.Editor
{
public class HarmonicRhythmPlannerTests
{
    // ------------------------------------------------------------------
    // helpers
    // ------------------------------------------------------------------

    private static HR.Options O(double ant = 0.5, bool restrike = false, double breath = 0,
                                double density = 1, int seed = 7)
        => new HR.Options
        {
            anticipation = ant, restrike = restrike, breath = breath,
            density = density, phraseBars = 4, seed = seed,
        };

    /// <summary>Events of <paramref name="bars"/> bars each, repeated <paramref name="passes"/> times (4/4).</summary>
    private static List<HR.Event> Ev(int passes, params int[] bars)
    {
        var l = new List<HR.Event>();
        double t = 0;
        for (int r = 0; r < passes; r++)
            foreach (var b in bars) { l.Add(new HR.Event(t, b * 4)); t += b * 4; }
        return l;
    }

    private static List<Hit> Block(double s, double d, int v = 90)
        => ChordArticulator.PlanHits(ChordExpressionType.Block, ArpeggioRate.Eighth, s, d, 4, 4, v).ToList();

    // ------------------------------------------------------------------
    // 1. the plan
    // ------------------------------------------------------------------

    [Test]
    public void FirstChordOnTheGround_TheRestPushedAnEighth()
    {
        var p = HR.Plan(Ev(1, 1, 1, 1, 1), 4, O(), 4);
        Assert.That(p[0].first, Is.True);
        Assert.That(p[0].ant, Is.EqualTo(0));
        Assert.That(p[0].at, Is.EqualTo(0));
        Assert.That(p[0].why, Is.EqualTo(HR.Why.Ground));
        for (int i = 1; i < 4; i++)
        {
            Assert.That(p[i].ant, Is.EqualTo(0.5));
            Assert.That(p[i].at, Is.EqualTo(i * 4 - 0.5).Within(1e-9));
            Assert.That(p[i].why, Is.EqualTo(HR.Why.Pushed));
        }
        Assert.That(p[0].winEnd, Is.EqualTo(3.5).Within(1e-9), "the previous chord is cut at the push");
        Assert.That(p[3].winEnd, Is.EqualTo(16), "the last chord of the render is not cut");
    }

    [Test]
    public void SecondPass_PushesTheFirstChordToo()
    {
        var p = HR.Plan(Ev(2, 1, 1), 4, O(), 2);
        Assert.That(p[2].ant, Is.EqualTo(0.5));
        Assert.That(p[2].pass, Is.EqualTo(1));
        Assert.That(p[0].pass, Is.EqualTo(0));
    }

    [Test]
    public void NoPush_OffBeatChange_OrPreviousShorterThanABeat()
    {
        var ev = new List<HR.Event>
        {
            new HR.Event(0, 2.5), new HR.Event(2.5, 1.5),   // change on the & of 3
            new HR.Event(4, 0.5), new HR.Event(4.5, 3.5),   // previous lasts half a beat
        };
        var p = HR.Plan(ev, 4, O(), 4);
        Assert.That(p[1].why, Is.EqualTo(HR.Why.OffBeat));
        Assert.That(p[2].why, Is.EqualTo(HR.Why.Pushed));
        Assert.That(p[3].why, Is.EqualTo(HR.Why.OffBeat));
        var q = HR.Plan(new List<HR.Event> { new HR.Event(0, 0.5), new HR.Event(0.5, 0.5), new HR.Event(1, 3) }, 4, O(), 3);
        Assert.That(q[2].why, Is.EqualTo(HR.Why.ShortPrevious));
    }

    [Test]
    public void Density_IsAHash_SameSeedSamePushes()
    {
        var ev = Ev(4, 1, 1, 1, 1);
        Assert.That(HR.Plan(ev, 4, O(density: 0), 4).Count(x => x.ant > 0), Is.EqualTo(0));
        Assert.That(HR.Plan(ev, 4, O(density: 1), 4).Count(x => x.ant > 0), Is.EqualTo(15));
        var a = HR.Plan(ev, 4, O(density: 0.5, seed: 3), 4).Select(x => x.ant).ToArray();
        var b = HR.Plan(ev, 4, O(density: 0.5, seed: 3), 4).Select(x => x.ant).ToArray();
        Assert.That(a, Is.EqualTo(b));
        int pushed = a.Count(x => x > 0);
        Assert.That(pushed, Is.GreaterThan(0).And.LessThan(15));
    }

    [Test]
    public void Breath_SilenceBeforeThePush_PreviousKeepsAnEighth()
    {
        var p = HR.Plan(Ev(1, 1, 1), 4, O(breath: 0.25), 2);
        Assert.That(p[0].breath, Is.EqualTo(0), "the first chord has no breath");
        Assert.That(p[1].breath, Is.EqualTo(0.25));
        Assert.That(p[0].winEnd, Is.EqualTo(3.25).Within(1e-9));

        var shortPrev = new List<HR.Event> { new HR.Event(0, 1), new HR.Event(1, 3) };
        var q = HR.Plan(shortPrev, 4, O(breath: 0.25), 2);
        Assert.That(q[1].breath, Is.EqualTo(0), "1 - (0.5 + 0.25) < an eighth");
    }

    [Test]
    public void PhraseData_BarInPhrase_TurnBar_Phrase()
    {
        var p = HR.Plan(Ev(1, 1, 1, 1, 1, 1), 4, O(), 5);
        Assert.That(p.Select(x => x.barInPhrase), Is.EqualTo(new[] { 0, 1, 2, 3, 0 }));
        Assert.That(p.Select(x => x.turnBar), Is.EqualTo(new[] { false, false, false, true, false }));
        Assert.That(p[4].phrase, Is.EqualTo(1));
    }

    [Test]
    public void Restrike_OnTheAndOf3_InEveryBarOfTheWindow()
    {
        var p = HR.Plan(Ev(1, 1, 2), 4, O(restrike: true), 2);
        Assert.That(p[0].restrikes, Is.EqualTo(new[] { 2.5 }));
        Assert.That(p[1].restrikes, Is.EqualTo(new[] { 6.5, 10.5 }));
        var three = HR.Plan(new List<HR.Event> { new HR.Event(0, 3), new HR.Event(3, 3) }, 3, O(ant: 0, restrike: true), 2);
        Assert.That(three[0].restrikes, Is.EqualTo(new[] { 1.5 }), "3/4: the & of 2");
    }

    [Test]
    public void FromCard_AllOff_IsNoPlan()
    {
        var card = new HarmonicRhythmSettings();
        Assert.That(HR.FromCard(card, 4, 1), Is.Null);
        Assert.That(HR.FromCard(null, 4, 1), Is.Null);
        card.anticipation = HarmonicRhythmSettings.Anticipation.Eighth;
        var o = HR.FromCard(card, 4, 1);
        Assert.That(o.HasValue, Is.True);
        Assert.That(o.Value.anticipation, Is.EqualTo(0.5));
        Assert.That(o.Value.density, Is.EqualTo(1));
    }

    [Test]
    public void BuildEvents_TilesLikeTheBass_AndTruncatesAtThePartEnd()
    {
        // 2 events of 2 bars (16 steps/bar), part of 6 bars: 2 + 2 + 2.
        var ev = HR.BuildEvents(new[] { (32, 32), (0, 32) }, 4, 64, 96);
        Assert.That(ev.Select(e => e.start), Is.EqualTo(new[] { 0.0, 8, 16 }));
        Assert.That(ev.All(e => e.len == 8));
    }

    // ------------------------------------------------------------------
    // 2. applying the plan (D5)
    // ------------------------------------------------------------------

    [Test]
    public void Apply_ThePushCarriesTheNextChord_AndCutsThePrevious()
    {
        var p = HR.Plan(Ev(1, 1, 1), 4, O(), 2);
        var prev = HR.Apply(Block(0, 4), p[0], 90, 0);
        Assert.That(prev.Count, Is.EqualTo(1));
        Assert.That(prev[0].DurBeats, Is.EqualTo(3.5).Within(1e-9));

        var next = HR.Apply(Block(4, 4), p[1], 90, 4);
        Assert.That(next.Count, Is.EqualTo(1));
        Assert.That(next[0].StartBeats, Is.EqualTo(3.5).Within(1e-9), "sounds an eighth early");
        Assert.That(next[0].DurBeats, Is.EqualTo(4.5).Within(1e-9), "tied over the barline");
        Assert.That(next[0].NoteIndex, Is.EqualTo(-1), "the new chord's own voicing");
    }

    [Test]
    public void Apply_Offbeat_GetsAPushStab_WithTheNewChord()
    {
        var p = HR.Plan(Ev(1, 1, 1), 4, O(), 2);
        var off = ChordArticulator.PlanHits(ChordExpressionType.Offbeat, ArpeggioRate.Eighth, 4, 4, 4, 4, 90);
        var r = HR.Apply(off, p[1], 90, 4);
        Assert.That(r.Count, Is.EqualTo(off.Count + 1));
        Assert.That(r[0].StartBeats, Is.EqualTo(3.5).Within(1e-9));
        Assert.That(r[0].DurBeats, Is.EqualTo(0.5).Within(1e-9));
        Assert.That(r[0].NoteIndex, Is.EqualTo(-1));
        Assert.That(r[0].Velocity, Is.EqualTo(90));
    }

    [Test]
    public void Apply_Arpeggio_PushesOnlyTheFirstNote()
    {
        var p = HR.Plan(Ev(1, 1, 1), 4, O(), 2);
        var arp = ChordArticulator.PlanHits(ChordExpressionType.ArpeggioUp, ArpeggioRate.Eighth, 4, 4, 4, 4, 90);
        var r = HR.Apply(arp, p[1], 90, 4);
        Assert.That(r.Count, Is.EqualTo(arp.Count));
        Assert.That(r[0].StartBeats, Is.EqualTo(3.5).Within(1e-9));
        Assert.That(r[0].NoteIndex, Is.EqualTo(0));
        Assert.That(r[1].StartBeats, Is.EqualTo(4.5).Within(1e-9), "the rest of the arpeggio is untouched");
    }

    [Test]
    public void Apply_Restrike_SplitsASustainedHit_LeavesRhythmicFiguresAlone()
    {
        var p = HR.Plan(Ev(1, 1, 1), 4, O(restrike: true), 2);
        var r = HR.Apply(Block(0, 4), p[0], 90, 0);
        Assert.That(r.Select(h => h.StartBeats), Is.EqualTo(new[] { 0.0, 2.5 }));
        Assert.That(r[0].DurBeats, Is.EqualTo(2.5).Within(1e-9));
        Assert.That(r[1].DurBeats, Is.EqualTo(1.0).Within(1e-9), "to the push at 3.5");
        Assert.That(r[1].Velocity, Is.EqualTo(72), "80 % of the base");

        var perBeat = ChordArticulator.PlanHits(ChordExpressionType.PerBeat, ArpeggioRate.Eighth, 0, 4, 4, 4, 90);
        Assert.That(HR.Apply(perBeat, p[0], 90, 0).Count, Is.EqualTo(perBeat.Count));
    }

    [Test]
    public void Apply_LaterSegment_IsNotPushed()
    {
        // HoldThenTurn split: the second segment of the event starts at a bar, not at the nominal start.
        var p = HR.Plan(Ev(1, 2, 1), 4, O(), 2);
        var seg2 = HR.Apply(Block(4, 4), p[0], 90, 4);
        Assert.That(seg2[0].StartBeats, Is.EqualTo(4));
        Assert.That(seg2[0].DurBeats, Is.EqualTo(3.5).Within(1e-9), "cut at the next push (7.5)");
    }

    // ------------------------------------------------------------------
    // 3. orchestrator
    // ------------------------------------------------------------------

    private static ChordProgressionData TwoBarsEach()
    {
        var p = Dbg1Fixtures.Progression("WH1bProg",
            (ScaleDegree.Tonic, ChordQuality.Major), (ScaleDegree.Subdominant, ChordQuality.Major));
        // subdivisions = 4 (Dbg1Fixtures) → 16 steps per bar: two bars = 32 steps.
        // (The first version used 16 steps, i.e. one bar each, so the expected
        // onsets below — chords every 8 beats — never matched; first run 2026-11-28.)
        p.Measures = 4;
        p.events[0].startStep = 0;  p.events[0].lengthSteps = 32;
        p.events[1].startStep = 32; p.events[1].lengthSteps = 32;
        return p;
    }

    private static BackingCardConfigSO Backing(HarmonicRhythmSettings.Anticipation ant, bool restrike = false)
    {
        var c = ScriptableObject.CreateInstance<BackingCardConfigSO>();
        c.harmonicRhythm.anticipation = ant;
        c.harmonicRhythm.restrike = restrike;
        return c;
    }

    private static BasslineCardConfigSO Bass(bool follow)
    {
        var c = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
        c.followHarmonicRhythm = follow;
        return c;
    }

    private static PartRender Render(TrackStyleBundleSO backing, TrackStyleBundleSO bass)
    {
        var orch = Dbg1Fixtures.Orchestrator(Dbg1Fixtures.Settings());
        var inst = Dbg1Fixtures.Instrument();
        var prog = TwoBarsEach();
        var part = Dbg1Fixtures.Part(
            Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog, style: backing),
            Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, style: bass));
        part.Measures = 8; // two passes of the 4-bar progression
        return Dbg1Fixtures.Render(orch, part, null, seed: 7);
    }

    /// <summary>Distinct note-on instants of a stem, in beats from its first note.</summary>
    private static double[] Onsets(PartRender r, TrackRole role)
    {
        var f = r.stemsByMusician[new MusicianTrackKey(Dbg1Fixtures.Musician, role)];
        var tpq = ((TicksPerQuarterNoteTimeDivision)f.TimeDivision).TicksPerQuarterNote;
        var t = f.GetNotes().Select(n => n.Time).Distinct().OrderBy(x => x).ToArray();
        return t.Select(x => (x - t[0]) / (double)tpq).ToArray();
    }

    [Test]
    public void Off_IsByteIdentical()
    {
        ulong H(TrackStyleBundleSO backing, TrackStyleBundleSO bass) => Dbg1Fixtures.Fnv(Render(backing, bass).merged);
        var offCard = Backing(HarmonicRhythmSettings.Anticipation.Off);
        Assert.That(H(offCard, null), Is.EqualTo(H(null, null)), "a card with the block Off = no card");
        var off = H(Backing(HarmonicRhythmSettings.Anticipation.Off), Bass(true));
        Assert.That(H(Backing(HarmonicRhythmSettings.Anticipation.Off), Bass(false)), Is.EqualTo(off),
            "followHarmonicRhythm is inert without a plan");

        // A plan that moves nothing (density 0, no restrike, no breath) goes
        // through the PlanHits + Apply + EmitHits path and must render exactly
        // like Emit: the plan path is transparent.
        var none = Backing(HarmonicRhythmSettings.Anticipation.Eighth);
        none.harmonicRhythm.density = 0f;
        Assert.That(H(none, Bass(true)), Is.EqualTo(off));
    }

    [Test]
    public void ChordsAndBass_PushOnTheSameInstants()
    {
        var r = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth), Bass(true));
        var expected = new[] { 0, 7.5, 15.5, 23.5 };
        Assert.That(Onsets(r, TrackRole.Backing), Is.EqualTo(expected).Within(1e-6));
        Assert.That(Onsets(r, TrackRole.Bassline), Is.EqualTo(expected).Within(1e-6), "the same plan");

        var again = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth), Bass(true));
        Assert.That(Dbg1Fixtures.Fnv(again.merged), Is.EqualTo(Dbg1Fixtures.Fnv(r.merged)), "determinism");
    }

    [Test]
    public void Restrike_ChordsAndBass_OnTheAndOf3()
    {
        var r = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth, restrike: true), Bass(true));
        var expected = new[] { 0, 2.5, 6.5, 7.5, 10.5, 14.5, 15.5, 18.5, 22.5, 23.5, 26.5, 30.5 };
        Assert.That(Onsets(r, TrackRole.Backing), Is.EqualTo(expected).Within(1e-6));
        Assert.That(Onsets(r, TrackRole.Bassline), Is.EqualTo(expected).Within(1e-6));
    }

    [Test]
    public void BassNotFollowing_StaysOnTheBeat_WhileTheChordsPush()
    {
        var r = Render(Backing(HarmonicRhythmSettings.Anticipation.Eighth), Bass(false));
        Assert.That(Onsets(r, TrackRole.Backing), Is.EqualTo(new[] { 0, 7.5, 15.5, 23.5 }).Within(1e-6));
        Assert.That(Onsets(r, TrackRole.Bassline), Is.EqualTo(new[] { 0.0, 8, 16, 24 }).Within(1e-6));
    }
}
}
#endif
