#if UNITY_EDITOR
// BAJO-LINEA-1 — the bass sings a line (Documentation~/research/2026-12-23-bajo-linea-pruebas).
//   1. Pure planner: outputs of linea.js {alcance: "toda", norep: 1, centro: 38, largo: 1} (4,000 cases compared with dotnet).
//   2. A held chord in Phrases plays one note.
//   3. Orchestrator: Off is the default; Line changes the notes, never when they sound.

using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using MidiGenPlay;
using MidiGenPlay.Composition;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;

namespace MidiGenPlay.Tests.Editor
{
public class BassLinePlannerTests
{
    private static BassLinePlanner.Chord M(int root) => new BassLinePlanner.Chord { root = root, tones = new[] { 0, 4, 7 } };
    private static BassLinePlanner.Chord Mi(int root) => new BassLinePlanner.Chord { root = root, tones = new[] { 0, 3, 7 } };
    private static int[] Midi(params BassLinePlanner.Chord[] ch) =>
        BassLinePlanner.Plan(ch, BassPhrasePlanner.DefaultFloorMidi).Select(s => s.midi).ToArray();

    [Test]
    public void Lament_GoesDownBySemitones() =>
        Assert.That(Midi(Mi(0), M(7), Mi(7), M(5), Mi(5), M(7)), Is.EqualTo(new[] { 36, 35, 34, 33, 32, 31 }));

    [Test]
    public void Canon_GoesDownTheScale() =>
        Assert.That(Midi(M(0), M(7), Mi(9), Mi(4), M(5), M(0), M(5), M(7)),
            Is.EqualTo(new[] { 48, 47, 45, 43, 41, 40, 41, 43 }));

    [Test]
    public void PlagalSigh_SixFlatSixFive()
    {
        var m = Midi(M(0), M(7), Mi(9), M(5), Mi(5), M(0));
        Assert.That(m.Skip(3), Is.EqualTo(new[] { 33, 32, 31 }));
    }

    [Test]
    public void SameNote_OnlyRepeatsOverTheSameChord() =>
        Assert.That(Midi(M(0), M(0), M(5), M(5), M(7), M(0)), Is.EqualTo(new[] { 36, 36, 33, 33, 35, 36 }));

    [Test]
    public void LastingChord_DoesNotStayOnItsSeventh()
    {
        // Unity battery, case 6 (D, harmony 3): Dmaj9 | Bm7 E7 | A9 | C#m7b5 F#7 | Bm9 (two bars) | Gmaj9 (two bars)
        BassLinePlanner.Chord C(int root, bool lasting, params int[] tones) =>
            new BassLinePlanner.Chord { root = root, tones = tones, lasting = lasting };
        var ch = new[]
        {
            C(2, true, 0, 4, 7, 11, 2), C(11, false, 0, 3, 7, 10), C(4, false, 0, 4, 7, 10), C(9, true, 0, 4, 7, 10, 2),
            C(1, false, 0, 3, 6, 10), C(6, false, 0, 4, 7, 10), C(11, true, 0, 3, 7, 10, 2), C(7, true, 0, 4, 7, 11, 2),
        };
        Assert.That(Midi(ch), Is.EqualTo(new[] { 38, 35, 38, 37, 35, 34, 35, 31 }));
    }

    [Test]
    public void StartsOnTheRoot_AndEveryNoteIsAChordTone()
    {
        var ch = new[] { Mi(2), M(10), Mi(7), M(9), M(3), Mi(0) };
        var m = Midi(ch);
        Assert.That(m[0] % 12, Is.EqualTo(2));
        for (int i = 0; i < m.Length; i++)
            CollectionAssert.Contains(ch[i].tones, ((m[i] - ch[i].root) % 12 + 12) % 12);
        Assert.That(m.Min(), Is.GreaterThanOrEqualTo(28));
        Assert.That(m.Max(), Is.LessThanOrEqualTo(28 + BassLinePlanner.Span));
    }

    [Test]
    public void HomeRoot_FallsAFifth_OrRisesAFourthAtTheFloor()
    {
        Assert.That(BassLinePlanner.HomeRoot(43, 28), Is.EqualTo(36));
        Assert.That(BassLinePlanner.HomeRoot(31, 28), Is.EqualTo(36));
    }

    [Test]
    public void Phrases_HeldChord_IsOneNote()
    {
        BassPhrasePlanner.ChordEv Ev(double start, int root, bool hold) => new BassPhrasePlanner.ChordEv
        { start = start, velocity = 90, rootMidi = root, quality = 0, scale = new[] { 0, 2, 4, 5, 7, 9, 11 }, hold = hold };
        var s = new BassPhrasePlanner.Settings
        { style = BasslineCardConfigSO.PhraseStyle.Ballad, seed = 5, threshold = .6, floorMidi = 28 };
        List<BassPhrasePlanner.Note> Play(bool hold) => BassPhrasePlanner.Render(null, null,
            new[] { Ev(0, 45, hold), Ev(4, 44, hold) }, s, 4, 8, out _);

        var held = Play(true);
        Assert.That(held.Select(n => n.midi), Is.EqualTo(new[] { 45, 44 }));
        Assert.That(held[0].dur, Is.EqualTo(3.875).Within(1e-9), "the tail before the next chord");
        Assert.That(held[1].dur, Is.EqualTo(4).Within(1e-9));
        Assert.That(Play(false).Count, Is.GreaterThan(2), "without hold the ornaments stay");
    }

    // ------------------------------------------------------------------

    private static PartRender Render(BasslineCardConfigSO bass, bool withDrums = false)
    {
        var inst = Dbg1Fixtures.Instrument();
        var prog = Dbg1Fixtures.Progression("LineProg",
            (ScaleDegree.Tonic, ChordQuality.Major), (ScaleDegree.Subdominant, ChordQuality.Major),
            (ScaleDegree.Subdominant, ChordQuality.Minor), (ScaleDegree.Tonic, ChordQuality.Major));
        var part = Dbg1Fixtures.Part(
            Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog),
            Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, style: bass, musicianId: "bassist"));
        part.Measures = 4;
        return Dbg1Fixtures.Render(Dbg1Fixtures.OrchestratorWithRhythm(Dbg1Fixtures.Settings()), part, null, seed: 7);
    }

    private static List<(long t, long d, int m)> Notes(PartRender r) =>
        r.stemsByMusician[new MusicianTrackKey("bassist", TrackRole.Bassline)].GetNotes()
            .OrderBy(n => n.Time).Select(n => (n.Time, n.Length, (int)n.NoteNumber)).ToList();

    private static BasslineCardConfigSO Card(BasslineCardConfigSO.BassLineMode mode)
    {
        var c = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
        c.lineMode = mode;
        return c;
    }

    [Test]
    public void NewCard_HasTheLineOff() =>
        Assert.That(ScriptableObject.CreateInstance<BasslineCardConfigSO>().lineMode,
            Is.EqualTo(BasslineCardConfigSO.BassLineMode.Off));

    [Test]
    public void Line_ChangesTheNotes_NotWhenTheyStart_AndIsDeterministic()
    {
        var off = Notes(Render(Card(BasslineCardConfigSO.BassLineMode.Off)));
        var on = Notes(Render(Card(BasslineCardConfigSO.BassLineMode.Line)));
        var again = Notes(Render(Card(BasslineCardConfigSO.BassLineMode.Line)));
        Assert.That(on, Is.EqualTo(again));
        CollectionAssert.IsSubsetOf(off.Select(n => n.t), on.Select(n => n.t),
            "same onsets (the last chord may add its root halfway)");
        Assert.That(on.Count - off.Count, Is.InRange(0, 1));
        Assert.That(on.Select(n => n.m), Is.Not.EqualTo(off.Select(n => n.m)));
    }
}
}
#endif
