#if UNITY_EDITOR
// MGP-BAND-CONNECTION-3 (CONEXION-1, slice 3): the connection level also rules the
// musicians that follow the band — the chords' and the bass's Accent Follow, the
// bass following the push, the drums marking it (Orchestration SSoT §5.7).
//   1. Resolvers (pure): ByCards = the card's block (same object); a command = the
//      step's row, also downwards; a floor only adds (R2), field by field; style
//      modes (Phrases, Random) are never touched (R6); the card is never written;
//      a custom table rules (R1) and a missing step falls back to the default.
//   2. Orchestrator: each command step sounds like the cards that say the same
//      (parity); ByCards is byte-identical whatever the table; the four steps are
//      four different songs; a floor over cards already at step 3 changes no
//      byte; a floor over plain cards is its command; deterministic.
//
// MGP-BAND-CONNECTION-4 (slice 4): the unison gesture, the fill that knows about the
// turn, the echo in the card's style and the slow-tempo answer.
//   3. Resolvers: ByCards = no unison, the fill as composed, the card's answer (same
//      object); a floor over a card that strikes keeps its own hits; style cards are
//      never touched; the card is never written.
//   4. Planners (pure): the bass copies the chords' claims in the unison bars; the
//      echo's default contour is V7x's, a flat call draws the arch; the rewritten
//      fill plays the answer's rhythm and keeps the kick and the claimed strokes.
//   5. Orchestrator: the unison is style data, off in the default table; a table
//      that turns it on moves only the bass, only in the phrase's last bar, and
//      there the bass strikes where the chords do; deterministic.

using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.Standards;
using MidiGenPlay;
using MidiGenPlay.Composition;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;
using static MidiGenPlay.Composition.BasslineCardConfigSO;
using T = MidiGenPlay.Composition.BandConnectionTable;
using TimeSignature = MidiGenPlay.MusicTheory.MusicTheory.TimeSignature;
using Note = Melanchall.DryWetMidi.Interaction.Note;
using Mark = MidiGenPlay.Composition.HarmonicRhythmMarkSettings;

namespace MidiGenPlay.Tests.Editor
{
public class BandConnectionTableTests
{
    private static readonly BandConnection[] Commands =
        { BandConnection.Independent, BandConnection.Listening, BandConnection.Conversation, BandConnection.Echo };
    private static readonly BandConnection[] Floors =
        { BandConnection.AtLeastListening, BandConnection.AtLeastConversation, BandConnection.AtLeastEcho };

    // ------------------------------------------------------------------
    // 1. resolvers
    // ------------------------------------------------------------------

    [Test]
    public void StepOf_MapsEveryLevel()
    {
        Assert.That(T.StepOf(BandConnection.ByCards, out bool f), Is.EqualTo(-1)); Assert.That(f, Is.False);
        for (int i = 0; i < Commands.Length; i++)
        {
            Assert.That(T.StepOf(Commands[i], out f), Is.EqualTo(i)); Assert.That(f, Is.False);
        }
        for (int i = 0; i < Floors.Length; i++)
        {
            Assert.That(T.StepOf(Floors[i], out f), Is.EqualTo(i + 1)); Assert.That(f, Is.True);
        }
    }

    [Test]
    public void ByCards_IsTheCardsOwnBlock()
    {
        var a = new AccentFollowSettings { mode = AccentFollowMode.Reinforce };
        var m = new Mark { crash = Mark.Crash.PhraseStart };
        Assert.That(T.AccentAt(a, true, BandConnection.ByCards), Is.SameAs(a));
        Assert.That(T.AccentAt(a, false, BandConnection.ByCards), Is.SameAs(a));
        Assert.That(T.AccentAt(null, true, BandConnection.ByCards), Is.Null);
        Assert.That(T.DrumMarksAt(m, BandConnection.ByCards), Is.SameAs(m));
        Assert.That(T.BassFollowsPushAt(false, BandConnection.ByCards), Is.False);
        Assert.That(T.BassFollowsPushAt(true, BandConnection.ByCards), Is.True);
    }

    [Test]
    public void ACommand_IsTheStepsRow_AlsoDownwards_AndTheCardIsNeverWritten()
    {
        var d = T.Default;
        var rich = new AccentFollowSettings
        {
            mode = AccentFollowMode.AttacksAndGaps, lanes = AccentLanes.All, maxAttacksPerBar = 8,
            fillEntryHit = true, fillCloseHit = true, fullChordOnAccent = true,
        };
        var marks = new Mark { kick = Mark.Kick.Move, crash = Mark.Crash.EveryChange, setupSnare = true };
        for (int s = 0; s < 4; s++)
        {
            var bass = T.AccentAt(rich, true, Commands[s]);
            var chords = T.AccentAt(rich, false, Commands[s]);
            Assert.That(Fields(bass), Is.EqualTo(Fields(d.At(s).bass)), $"bass step {s}");
            Assert.That(Fields(chords), Is.EqualTo(Fields(d.At(s).chords)), $"chords step {s}");
            Assert.That(bass, Is.Not.SameAs(d.At(s).bass), "a copy, never the table's object");
            Assert.That(Marks(T.DrumMarksAt(marks, Commands[s])), Is.EqualTo(Marks(d.At(s).drums)), $"drums step {s}");
            Assert.That(T.BassFollowsPushAt(true, Commands[s]), Is.EqualTo(d.At(s).bassFollowsPush));
        }
        Assert.That(T.AccentAt(rich, true, BandConnection.Independent).mode, Is.EqualTo(AccentFollowMode.Off),
            "the command lowers too");
        Assert.That(rich.mode, Is.EqualTo(AccentFollowMode.AttacksAndGaps), "the card is never written");
        Assert.That(rich.maxAttacksPerBar, Is.EqualTo(8));
        Assert.That(marks.kick, Is.EqualTo(Mark.Kick.Move));
        Assert.That(marks.crash, Is.EqualTo(Mark.Crash.EveryChange));
    }

    [Test]
    public void TheDefaultTable_IsTheOneHeard()
    {
        var d = T.Default;
        Assert.That(d.At(0).chords.mode, Is.EqualTo(AccentFollowMode.Off));
        Assert.That(d.At(0).bass.mode, Is.EqualTo(AccentFollowMode.Off));
        Assert.That(d.At(0).bassFollowsPush, Is.False);
        Assert.That(d.At(0).drums.Marks, Is.False, "step 0: the drums do not mark the push");
        // step 1 (R3 = A): new hits, one per bar each
        Assert.That((d.At(1).chords.mode, d.At(1).chords.lanes, d.At(1).chords.maxAttacksPerBar),
            Is.EqualTo((AccentFollowMode.AttacksAndGaps, AccentLanes.Snare, 1)));
        Assert.That((d.At(1).bass.mode, d.At(1).bass.lanes, d.At(1).bass.maxAttacksPerBar),
            Is.EqualTo((AccentFollowMode.Attacks, AccentLanes.Kick, 1)));
        Assert.That(d.At(1).drums.kick, Is.EqualTo(Mark.Kick.Add));
        Assert.That(d.At(2).drums.crash, Is.EqualTo(Mark.Crash.AlternateChanges));
        // step 3 (R4 = A): crash on every change stays in connection
        Assert.That(d.At(3).drums.crash, Is.EqualTo(Mark.Crash.EveryChange));
        Assert.That(d.At(3).chords.lanes, Is.EqualTo(AccentLanes.Snare | AccentLanes.Cymbals));
        Assert.That(d.At(3).bass.lanes, Is.EqualTo(AccentLanes.Kick | AccentLanes.Toms));
        Assert.That(d.At(3).chords.fullChordOnAccent && d.At(3).chords.fillEntryHit && d.At(3).bass.fillCloseHit, Is.True);
        Assert.That(d.At(1).chords.avoidClaimedAccents && d.At(2).bass.avoidClaimedAccents, Is.True, "never on top of each other");
    }

    private static IEnumerable<AccentFollowSettings> SampleCards()
    {
        yield return new AccentFollowSettings();
        yield return new AccentFollowSettings { mode = AccentFollowMode.Reinforce, velocityBoost = 30 };
        yield return new AccentFollowSettings { mode = AccentFollowMode.Attacks, lanes = AccentLanes.Kick, maxAttacksPerBar = 4 };
        yield return new AccentFollowSettings { mode = AccentFollowMode.Attacks, lanes = AccentLanes.HiHat, maxAttacksPerBar = 1, stabBeats = 0.25f };
        yield return new AccentFollowSettings
        {
            mode = AccentFollowMode.AttacksAndGaps, lanes = AccentLanes.All, maxAttacksPerBar = 6,
            fillEntryHit = true, fillCloseHit = true, fullChordOnAccent = true, fullChordBoost = 20,
        };
    }

    [Test]
    public void AFloor_NeverLowersTheCard_FieldByField()
    {
        foreach (bool isBass in new[] { true, false })
        foreach (var card in SampleCards())
        foreach (var f in Floors)
        {
            var before = Fields(card);
            var r = T.AccentAt(card, isBass, f);
            string at = $"{(isBass ? "bass" : "chords")} {card.mode}/{card.lanes} at {f}";
            Assert.That(T.Rank(r.mode), Is.GreaterThanOrEqualTo(T.Rank(card.mode)), at);
            if (T.Strikes(card.mode))
            {
                Assert.That(r.maxAttacksPerBar, Is.GreaterThanOrEqualTo(card.maxAttacksPerBar), at);
                Assert.That(r.lanes & card.lanes, Is.EqualTo(card.lanes), at + ": lanes are a union");
                Assert.That(!card.fillEntryHit || r.fillEntryHit, Is.True, at);
                Assert.That(!card.fillCloseHit || r.fillCloseHit, Is.True, at);
                Assert.That(!card.fullChordOnAccent || r.fullChordOnAccent, Is.True, at);
                Assert.That(r.stabBeats, Is.EqualTo(card.stabBeats), at + ": the card's style fields stay");
                Assert.That(r.threshold, Is.EqualTo(card.threshold), at);
            }
            Assert.That(Fields(card), Is.EqualTo(before), at + ": the card is never written");
        }
    }

    [Test]
    public void AFloor_OverACardThatAlreadyDoesIt_IsTheSameObject()
    {
        var three = T.Default.At(3);
        var bass = three.bass.Clone();
        var chords = three.chords.Clone();
        foreach (var f in Floors)
        {
            Assert.That(T.AccentAt(bass, true, f), Is.SameAs(bass), f.ToString());
            Assert.That(T.AccentAt(chords, false, f), Is.SameAs(chords), f.ToString());
        }
        var marks = new Mark
        {
            kick = Mark.Kick.Add, crash = Mark.Crash.EveryChange, openHatPrep = true, setupSnare = true, leadIn = true,
        };
        foreach (var f in Floors) Assert.That(T.DrumMarksAt(marks, f), Is.SameAs(marks), f.ToString());
    }

    [Test]
    public void AFloor_OverACardThatDoesNotStrike_TakesTheStep()
    {
        var reinforce = new AccentFollowSettings { mode = AccentFollowMode.Reinforce };
        var r = T.AccentAt(reinforce, true, BandConnection.AtLeastListening);
        Assert.That(Fields(r), Is.EqualTo(Fields(T.Default.At(1).bass)));
        // a custom step that asks for less than the card does keeps the card
        var soft = new T { steps = new[] { new T.Step(), new T.Step() } };   // step 1: Off everywhere
        Assert.That(T.AccentAt(reinforce, true, BandConnection.AtLeastListening, soft), Is.SameAs(reinforce));
        Assert.That(T.AccentAt(reinforce, true, BandConnection.Listening, soft).mode, Is.EqualTo(AccentFollowMode.Off),
            "the command still lowers it");
    }

    [Test]
    public void AFloor_OnTheDrums_KeepsMove_AndRaisesTheCrash()
    {
        var move = new Mark { kick = Mark.Kick.Move, crash = Mark.Crash.PhraseStart, leadIn = false, hatOnOne = Mark.HatOnOne.Mute };
        var r = T.DrumMarksAt(move, BandConnection.AtLeastConversation);
        Assert.That(r.kick, Is.EqualTo(Mark.Kick.Move), "Move is the card's style");
        Assert.That(r.crash, Is.EqualTo(Mark.Crash.AlternateChanges));
        Assert.That(r.leadIn, Is.True);
        Assert.That(r.hatOnOne, Is.EqualTo(Mark.HatOnOne.Mute), "the card's");
        Assert.That(move.crash, Is.EqualTo(Mark.Crash.PhraseStart), "the card is never written");
        var off = new Mark { kick = Mark.Kick.Off, crash = Mark.Crash.Off, leadIn = false };
        Assert.That(T.DrumMarksAt(off, BandConnection.AtLeastListening).kick, Is.EqualTo(Mark.Kick.Add));
        var every = new Mark { crash = Mark.Crash.EveryChange };
        Assert.That(T.DrumMarksAt(every, BandConnection.AtLeastConversation).crash, Is.EqualTo(Mark.Crash.EveryChange),
            "a floor never lowers the crash");
    }

    [Test]
    public void AFloor_OnThePush_IsAnOr()
    {
        Assert.That(T.BassFollowsPushAt(false, BandConnection.AtLeastListening), Is.True);
        Assert.That(T.BassFollowsPushAt(true, BandConnection.AtLeastListening), Is.True);
        Assert.That(T.BassFollowsPushAt(true, BandConnection.Independent), Is.False, "the command lowers it");
    }

    [Test]
    public void StyleModes_AreNeverTouched()
    {
        foreach (var mode in new[] { AccentFollowMode.Phrases, AccentFollowMode.Random })
        {
            var card = new AccentFollowSettings { mode = mode };
            foreach (var l in Commands.Concat(Floors))
            {
                Assert.That(T.AccentAt(card, true, l), Is.SameAs(card), $"{mode} at {l}");
                Assert.That(T.AccentAt(card, false, l), Is.SameAs(card), $"{mode} at {l}");
            }
        }
    }

    [Test]
    public void ACustomTable_Rules_AndAMissingStepFallsBackToTheDefault()
    {
        var custom = new T
        {
            steps = new[]
            {
                new T.Step(),
                new T.Step
                {
                    bass = new AccentFollowSettings { mode = AccentFollowMode.AttacksAndGaps, lanes = AccentLanes.Cymbals, maxAttacksPerBar = 3 },
                    chords = new AccentFollowSettings { mode = AccentFollowMode.Reinforce },
                    bassFollowsPush = false,
                    drums = new Mark { kick = Mark.Kick.Off, crash = Mark.Crash.PhraseStart, leadIn = false },
                },
            },
        };
        var b = T.AccentAt(null, true, BandConnection.Listening, custom);
        Assert.That((b.mode, b.lanes, b.maxAttacksPerBar), Is.EqualTo((AccentFollowMode.AttacksAndGaps, AccentLanes.Cymbals, 3)));
        Assert.That(T.BassFollowsPushAt(true, BandConnection.Listening, custom), Is.False);
        Assert.That(T.DrumMarksAt(null, BandConnection.Listening, custom).crash, Is.EqualTo(Mark.Crash.PhraseStart));
        // steps 2 and 3 are missing: the default's
        Assert.That(Fields(T.AccentAt(null, false, BandConnection.Echo, custom)), Is.EqualTo(Fields(T.Default.At(3).chords)));
    }

    // ------------------------------------------------------------------
    // 2. orchestrator
    // ------------------------------------------------------------------

    /// <summary>Kick on 1 and 3, snare on 2 and 4, hat in eighths, a crash on the 1
    /// of the pattern: every lane the table uses has something to hear.</summary>
    private static DrumPatternData Groove()
    {
        var d = ScriptableObject.CreateInstance<DrumPatternData>();
        d.name = d.DisplayName = "CX3Drums";
        d.TimeSignature = TimeSignature.FourFour;
        d.beatsPerMeasure = 4; d.subdivisions = 4; d.Measures = 1;
        d.lanes = new List<DrumPatternData.Lane>();
        DrumPatternData.Lane Lane(GeneralMidiPercussion i, int vel, System.Func<int, bool> on)
        {
            var l = new DrumPatternData.Lane { instrument = i, defaultVelocity = vel, steps = new List<DrumPatternData.StepState>() };
            for (int s = 0; s < 16; s++) l.steps.Add(on(s) ? DrumPatternData.StepState.On() : DrumPatternData.StepState.Off);
            return l;
        }
        d.lanes.Add(Lane(GeneralMidiPercussion.AcousticBassDrum, 120, s => s % 8 == 0 || s == 10));
        d.lanes.Add(Lane(GeneralMidiPercussion.AcousticSnare, 120, s => s % 8 == 4 || s == 14));
        d.lanes.Add(Lane(GeneralMidiPercussion.ClosedHiHat, 80, s => s % 2 == 0));
        d.lanes.Add(Lane(GeneralMidiPercussion.CrashCymbal1, 120, s => s == 0));
        return d;
    }

    private static ChordProgressionData TwoBarsEach()
    {
        var p = Dbg1Fixtures.Progression("CX3Prog",
            (ScaleDegree.Tonic, ChordQuality.Major), (ScaleDegree.Subdominant, ChordQuality.Major));
        p.Measures = 4;
        p.events[0].startStep = 0;  p.events[0].lengthSteps = 32;
        p.events[1].startStep = 32; p.events[1].lengthSteps = 32;
        return p;
    }

    /// <summary>The three cards of the band. The chords push an eighth (style, D7):
    /// the same at every level.</summary>
    private sealed class Band
    {
        public BackingCardConfigSO chords;
        public BasslineCardConfigSO bass;
        public RhythmCardConfigSO drums;
    }

    private static Band Plain()
    {
        var b = new Band
        {
            chords = ScriptableObject.CreateInstance<BackingCardConfigSO>(),
            bass = ScriptableObject.CreateInstance<BasslineCardConfigSO>(),
            drums = ScriptableObject.CreateInstance<RhythmCardConfigSO>(),
        };
        b.chords.harmonicRhythm.anticipation = HarmonicRhythmSettings.Anticipation.Eighth;
        return b;
    }

    /// <summary>Plain cards set BY HAND to what the step says.</summary>
    private static Band ByHand(int step)
    {
        var b = Plain();
        var row = T.Default.At(step);
        b.chords.accentFollowSettings = row.chords.Clone();
        b.bass.accentFollowSettings = row.bass.Clone();
        b.bass.followHarmonicRhythm = row.bassFollowsPush;
        b.drums.harmonicRhythmMark = T.DrumMarksAt(null, BandConnection.Independent + step);   // a copy of the row
        return b;
    }

    private static PartRender Render(BandConnection level, Band band, BandConnectionTable table = null)
    {
        var inst = Dbg1Fixtures.Instrument();
        var prog = TwoBarsEach();
        var part = Dbg1Fixtures.Part(
            new SongConfig.PartConfig.TrackConfig
            {
                Role = TrackRole.Rhythm, MusicianId = "drummer", PercussionInstrument = Dbg1Fixtures.Kit(),
                Parameters = new TrackParameters { Pattern = Groove(), Style = band.drums },
            },
            Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog, style: band.chords, musicianId: "keys"),
            Dbg1Fixtures.Track(TrackRole.Bassline, inst, pattern: prog, style: band.bass, musicianId: "bassist"));
        part.Measures = 8;
        part.Connection = level;
        part.ConnectionTable = table;
        return Dbg1Fixtures.Render(Dbg1Fixtures.OrchestratorWithRhythm(Dbg1Fixtures.Settings()), part, null, seed: 7);
    }

    private static ulong Stem(PartRender r, string who, TrackRole role)
        => Dbg1Fixtures.Fnv(r.stemsByMusician[new MusicianTrackKey(who, role)]);

    private static string Sig(PartRender r, bool drums = true)
        => Stem(r, "keys", TrackRole.Backing) + "|" + Stem(r, "bassist", TrackRole.Bassline)
           + (drums ? "|" + Stem(r, "drummer", TrackRole.Rhythm) : "");

    [Test]
    public void EachStep_SoundsLikeTheCardsThatSayTheSame()
    {
        // slice 4: the unison of step 3 cannot be said with cards, so the parity of
        // the rows is checked on the table without it (the unison has its own tests).
        for (int s = 0; s < 4; s++)
            Assert.That(Sig(Render(Commands[s], Plain(), NoUnison())), Is.EqualTo(Sig(Render(BandConnection.ByCards, ByHand(s)))),
                $"step {s}");
    }

    [Test]
    public void ByCards_IsByteIdentical_WhateverTheTable()
    {
        var weird = new T { steps = new[] { new T.Step { bassFollowsPush = false } } };
        Assert.That(Sig(Render(BandConnection.ByCards, Plain(), weird)), Is.EqualTo(Sig(Render(BandConnection.ByCards, Plain()))));
        Assert.That(Sig(Render(BandConnection.ByCards, ByHand(3), weird)), Is.EqualTo(Sig(Render(BandConnection.ByCards, ByHand(3)))));
    }

    [Test]
    public void TheFourSteps_AreFourDifferentSongs_OnTheSameCards()
    {
        var sigs = Commands.Select(l => Sig(Render(l, Plain()))).ToList();
        Assert.That(sigs.Distinct().Count(), Is.EqualTo(4), string.Join("\n", sigs));
        // and each musician moves at least once along the ladder
        Assert.That(Commands.Select(l => Stem(Render(l, Plain()), "keys", TrackRole.Backing)).Distinct().Count(), Is.GreaterThan(1));
        Assert.That(Commands.Select(l => Stem(Render(l, Plain()), "bassist", TrackRole.Bassline)).Distinct().Count(), Is.GreaterThan(1));
        Assert.That(Commands.Select(l => Stem(Render(l, Plain()), "drummer", TrackRole.Rhythm)).Distinct().Count(), Is.GreaterThan(1));
    }

    [Test]
    public void AFloor_OverCardsAlreadyAtStepThree_ChangesNoByte()
    {
        var byCards = Sig(Render(BandConnection.ByCards, ByHand(3)));
        foreach (var f in Floors)
            Assert.That(Sig(Render(f, ByHand(3), NoUnison())), Is.EqualTo(byCards), f.ToString());
        // slice 4: below step 3 the default table has no unison either
        Assert.That(Sig(Render(BandConnection.AtLeastListening, ByHand(3))), Is.EqualTo(byCards));
        Assert.That(Sig(Render(BandConnection.AtLeastConversation, ByHand(3))), Is.EqualTo(byCards));
    }

    // ------------------------------------------------------------------
    // 3. slice 4 · resolvers
    // ------------------------------------------------------------------

    /// <summary>The default table with the unison of every step off.</summary>
    private static T NoUnison()
    {
        var t = T.Default;
        foreach (var s in t.steps) s.unison = new T.UnisonSettings();
        return t;
    }

    private static T WithUnison(T.UnisonWhere where, T.UnisonLead lead)
    {
        var t = T.Default;
        t.steps[3].unison = new T.UnisonSettings { where = where, lead = lead };
        return t;
    }

    [Test]
    public void Unison_IsStyleData_OffByDefault_AStylesTableTurnsItOn_StyleCardsAreNeverTouched()
    {
        var plain = new AccentFollowSettings();
        // the default table has no unison at any level (CONEXION-R4, 2026-12-08)
        foreach (var l in Commands.Concat(Floors).Concat(new[] { BandConnection.ByCards }))
            Assert.That(T.UnisonAt(plain, l), Is.Null, l.ToString());
        var style = WithUnison(T.UnisonWhere.PhraseEnd, T.UnisonLead.Chords);
        Assert.That(T.UnisonAt(plain, BandConnection.ByCards, style), Is.Null, "ByCards never sees it");
        Assert.That(T.UnisonAt(plain, BandConnection.Conversation, style), Is.Null, "only the step that has it");
        foreach (var l in new[] { BandConnection.Echo, BandConnection.AtLeastEcho })
        {
            var u = T.UnisonAt(plain, l, style);
            Assert.That(u, Is.Not.Null, l.ToString());
            Assert.That((u.where, u.lead, u.phraseBars), Is.EqualTo((T.UnisonWhere.PhraseEnd, T.UnisonLead.Chords, 4)));
            Assert.That(T.UnisonAt(null, l, style), Is.Not.Null, "a missing card takes the row");
        }
        foreach (var mode in new[] { AccentFollowMode.Phrases, AccentFollowMode.Random })
            Assert.That(T.UnisonAt(new AccentFollowSettings { mode = mode }, BandConnection.Echo, style), Is.Null, mode.ToString());

        var end = new T.UnisonSettings { where = T.UnisonWhere.PhraseEnd };
        Assert.That(Enumerable.Range(0, 8).Where(end.IsUnisonBar), Is.EqualTo(new[] { 3, 7 }));
        var all = new T.UnisonSettings { where = T.UnisonWhere.EveryBar };
        Assert.That(Enumerable.Range(0, 4).All(all.IsUnisonBar), Is.True);
        Assert.That(Enumerable.Range(0, 8).Any(new T.UnisonSettings().IsUnisonBar), Is.False);
    }

    [Test]
    public void Unison_AFloorOverACardThatStrikes_KeepsItsOwnHits()
    {
        var strikes = new AccentFollowSettings { mode = AccentFollowMode.Attacks };
        var reinforce = new AccentFollowSettings { mode = AccentFollowMode.Reinforce };
        Assert.That(T.UnisonKeepsOwnHits(strikes, BandConnection.AtLeastEcho), Is.True, "a floor never takes a hit away");
        Assert.That(T.UnisonKeepsOwnHits(strikes, BandConnection.Echo), Is.False, "the command is exact");
        Assert.That(T.UnisonKeepsOwnHits(reinforce, BandConnection.AtLeastEcho), Is.False, "the row's hits are the level's");
        Assert.That(T.UnisonKeepsOwnHits(null, BandConnection.AtLeastEcho), Is.False);
    }

    [Test]
    public void TurnFill_OnlyStepThreeClosesWithTheAnswer()
    {
        Assert.That(T.TurnFillAt(BandConnection.ByCards), Is.EqualTo(T.TurnFill.Card));
        Assert.That(T.TurnFillAt(BandConnection.Independent), Is.EqualTo(T.TurnFill.Card));
        Assert.That(T.TurnFillAt(BandConnection.Conversation), Is.EqualTo(T.TurnFill.Card));
        Assert.That(T.TurnFillAt(BandConnection.Echo), Is.EqualTo(T.TurnFill.CloseWithAnswer));
        Assert.That(T.TurnFillAt(BandConnection.AtLeastEcho), Is.EqualTo(T.TurnFill.CloseWithAnswer));
        Assert.That(T.TurnFillAt(BandConnection.Echo, new T { steps = new[] { new T.Step(), new T.Step(), new T.Step(), new T.Step() } }),
            Is.EqualTo(T.TurnFill.Card), "a custom table rules");
    }

    [Test]
    public void Answer_InASlowSong_TheLevelsAnswerDoesNotRestInTheFill()
    {
        var rest = new BassAnswerSettings { mode = BassAnswerSettings.AnswerMode.Off, fills = BassAnswerPlanner.FillMode.Rest };
        Assert.That(T.AnswerAt(rest, BandConnection.ByCards, 60), Is.SameAs(rest));
        Assert.That(T.AnswerAt(rest, BandConnection.Listening, 60), Is.SameAs(rest));
        Assert.That(T.AnswerAt(rest, BandConnection.Conversation, 84).fills, Is.EqualTo(BassAnswerPlanner.FillMode.Play), "the Balada");
        Assert.That(T.AnswerAt(rest, BandConnection.AtLeastConversation, 84).fills, Is.EqualTo(BassAnswerPlanner.FillMode.Play));
        Assert.That(T.AnswerAt(rest, BandConnection.Conversation, T.SlowAnswerBpm).fills, Is.EqualTo(BassAnswerPlanner.FillMode.Rest));
        Assert.That(T.AnswerAt(rest, BandConnection.Conversation, 120).fills, Is.EqualTo(BassAnswerPlanner.FillMode.Rest));
        Assert.That(rest.fills, Is.EqualTo(BassAnswerPlanner.FillMode.Rest), "the card is never written");
        Assert.That(rest.IsActive, Is.False);
        // a floor over a card that already answers: the card rules, slow or not
        var answers = new BassAnswerSettings { fills = BassAnswerPlanner.FillMode.Rest };
        Assert.That(T.AnswerAt(answers, BandConnection.AtLeastConversation, 60), Is.SameAs(answers));
        // a fixed note under the fill is the card's style and stays
        var pedal = new BassAnswerSettings { mode = BassAnswerSettings.AnswerMode.Off, fills = BassAnswerPlanner.FillMode.Pedal };
        Assert.That(T.AnswerAt(pedal, BandConnection.Conversation, 60).fills, Is.EqualTo(BassAnswerPlanner.FillMode.Pedal));
        // a table without the rule
        Assert.That(T.AnswerAt(rest, BandConnection.Conversation, 60, new T { steps = new[] { new T.Step(), new T.Step(), new T.Step() } }).fills,
            Is.EqualTo(BassAnswerPlanner.FillMode.Rest));
        Assert.That(T.AnswerAt(null, BandConnection.Echo, 60), Is.Null);
    }

    // ------------------------------------------------------------------
    // 4. slice 4 · planners (pure)
    // ------------------------------------------------------------------

    private static MidiGenerator.AccentPoint Acc(double beat, float w = 1f, bool fill = false) =>
        new MidiGenerator.AccentPoint { beat = beat, weight = w, isFill = fill };

    [Test]
    public void Unison_TheBassCopiesTheChordsClaims_OnlyInTheUnisonBars()
    {
        var heard = new List<MidiGenerator.AccentPoint> { Acc(0), Acc(2), Acc(12), Acc(14) };
        var claims = new List<MidiGenerator.AccentPoint> { Acc(1), Acc(13), Acc(14), Acc(15) };
        var end = new T.UnisonSettings { where = T.UnisonWhere.PhraseEnd };
        var forced = new List<double> { 2 };
        var budget = new Dictionary<int, int>();
        var r = AccentFollowPlanner.CopyClaimsInUnisonBars(heard, claims, end.IsUnisonBar, 4, false, forced, budget, out int copied);
        Assert.That(copied, Is.EqualTo(3));
        Assert.That(forced, Is.EqualTo(new[] { 2.0, 13, 14, 15 }), "the claim of bar 1 is not copied");
        Assert.That(r.Select(a => a.beat), Is.EqualTo(new[] { 0.0, 2, 12, 13, 14, 15 }), "the accents the bass did not hear are added");
        Assert.That(heard.Count, Is.EqualTo(4), "the list it was given is never written");
        Assert.That(budget.Keys, Is.EqualTo(new[] { 3 }));
        Assert.That(budget[3], Is.EqualTo(AccentFollowPlanner.NoBudget), "its own hits leave the unison bar");

        // a floor over a card that strikes: its own budget stays
        var budget2 = new Dictionary<int, int>();
        AccentFollowPlanner.CopyClaimsInUnisonBars(heard, claims, end.IsUnisonBar, 4, true, new List<double>(), budget2, out _);
        Assert.That(budget2, Is.Empty);

        // no claims in the unison bars = the same list, nothing forced, the budget free
        var f3 = new List<double>(); var b3 = new Dictionary<int, int>();
        var same = AccentFollowPlanner.CopyClaimsInUnisonBars(heard, new List<MidiGenerator.AccentPoint> { Acc(1) },
            end.IsUnisonBar, 4, false, f3, b3, out int none);
        Assert.That(same, Is.SameAs(heard));
        Assert.That((none, f3.Count, b3.Count), Is.EqualTo((0, 0, 0)));
    }

    [Test]
    public void Unison_PlannedOnASustainedNote_StrikesExactlyTheClaims()
    {
        // one whole note in bar 3 (beats 12..16); the bass hears kicks on 12, 14 and 14.5
        var atoms = new List<AccentFollowPlanner.Atom>
        { new AccentFollowPlanner.Atom { start = 12, dur = 4, velocity = 100, source = 0, noteIndex = -1, canAttack = true } };
        var block = T.Default.At(3).bass.Clone(); block.fillEntryHit = false; block.fillCloseHit = false;
        var heard = new List<MidiGenerator.AccentPoint> { Acc(12), Acc(14), Acc(14.5) };
        var claims = new List<MidiGenerator.AccentPoint> { Acc(13), Acc(15) };
        var end = new T.UnisonSettings { where = T.UnisonWhere.PhraseEnd };
        List<double> Hits(bool unison, bool keepOwn)
        {
            var forced = new List<double>(); var budget = new Dictionary<int, int>();
            var acc = unison
                ? AccentFollowPlanner.CopyClaimsInUnisonBars(heard, claims, end.IsUnisonBar, 4, keepOwn, forced, budget, out _)
                : heard;
            return AccentFollowPlanner.PlanEvent(atoms, acc, block,
                    new AccentFollowPlanner.EventInfo { from = 12, end = 16, baseVelocity = 100, forced = forced, claimed = new List<double>() },
                    4, budget)
                .Where(a => a.isAttack).Select(a => a.start).ToList();
        }
        Assert.That(Hits(false, false), Is.EqualTo(new[] { 14.0, 14.5 }), "today: its own kick hits");
        Assert.That(Hits(true, false), Is.EqualTo(new[] { 13.0, 15.0 }), "unison: exactly where the chords struck");
        Assert.That(Hits(true, true), Is.EqualTo(new[] { 13.0, 14.0, 14.5, 15.0 }), "a floor over a card that strikes: both");
    }

    private static List<BassAnswerPlanner.BNote> Call(params (double s, int m)[] notes) =>
        notes.Select(n => new BassAnswerPlanner.BNote { s = n.s, d = 0.4, m = n.m, v = 100 }).ToList();

    private static List<int> EchoPitches(List<BassAnswerPlanner.BNote> call, BassAnswerPlanner.EchoContour contour)
    {
        var ctx = new BassAnswerPlanner.Context
        {
            bpb = 4, len = 16, call = call,
            chords = new List<BassAnswerPlanner.Chord> { new BassAnswerPlanner.Chord { start = 0, root = 36, third = 4, fifth = 7, pc = 0 } },
        };
        var o = BassAnswerPlanner.Options.Default;
        o.phrase = BassAnswerPlanner.Phrase.Echo; o.echoContour = contour;
        return BassAnswerPlanner.Answer(new List<BassAnswerPlanner.BNote>(), ctx, o).Select(n => n.m).ToList();
    }

    [Test]
    public void Echo_AFlatCallDrawsTheArch_AMovingCallFollowsTheVoice()
    {
        // the Grito's shape: it repeats the note most of the time
        var flat = Call((0, 60), (0.5, 60), (1, 60), (1.5, 62), (2, 62), (2.5, 62), (3, 62));
        var moving = Call((0, 60), (1, 62), (2, 64), (3, 62));
        Assert.That(BassAnswerPlanner.ChangeRate(flat), Is.LessThan(BassAnswerPlanner.FlatCallChangeRate));
        Assert.That(BassAnswerPlanner.ChangeRate(moving), Is.EqualTo(1));
        Assert.That(BassAnswerPlanner.ChangeRate(Call((0, 60))), Is.EqualTo(0));

        var voice = EchoPitches(flat, BassAnswerPlanner.EchoContour.Voice);
        Assert.That(EchoPitches(flat, default), Is.EqualTo(voice), "the default contour is V7x's");
        // root, 3rd, 5th, octave, 5th, 3rd and the window closes on the root
        Assert.That(EchoPitches(flat, BassAnswerPlanner.EchoContour.Arch), Is.EqualTo(new[] { 36, 40, 43, 48, 43, 40, 36 }));
        Assert.That(EchoPitches(flat, BassAnswerPlanner.EchoContour.Auto), Is.EqualTo(new[] { 36, 40, 43, 48, 43, 40, 36 }), "flat = the arch");
        Assert.That(EchoPitches(moving, BassAnswerPlanner.EchoContour.Auto),
            Is.EqualTo(EchoPitches(moving, BassAnswerPlanner.EchoContour.Voice)), "a voice that moves is followed");
        Assert.That(voice.Distinct().Count(), Is.LessThan(4), "what the arch fixes: the plain echo of a flat voice barely moves");
    }

    [Test]
    public void TurnFill_TheStrokesAreTheAnswersRhythm_PlusWhatWasClaimed()
    {
        var answer = new List<double> { 12, 13, 14, 14.5, 15.5, 16 };
        Assert.That(DrumTurnFill.Strokes(14, 16, answer, null).Select(x => x.beat), Is.EqualTo(new[] { 14.0, 14.5, 15.5 }));
        var withClaim = DrumTurnFill.Strokes(14, 16, answer, new List<double> { 13, 15.75, 14.5 });
        Assert.That(withClaim.Select(x => x.beat), Is.EqualTo(new[] { 14.0, 14.5, 15.5, 15.75 }), "the close the chords answered stays");
        Assert.That(withClaim.First().velocity, Is.EqualTo(DrumTurnFill.VelocityStart));
        Assert.That(withClaim.Last().velocity, Is.EqualTo(DrumTurnFill.VelocityEnd), "a crescendo");
        Assert.That(DrumTurnFill.Strokes(14, 16, new List<double> { 15 }, new List<double> { 14, 15.75 }), Is.Null,
            "fewer than two answer notes: the fill stays");
        Assert.That(DrumTurnFill.Strokes(14, 16, null, null), Is.Null);
    }

    [Test]
    public void TurnFill_RewritesTheFill_KeepsTheKickAndWhatIsOutside()
    {
        const int tpq = 480;
        Note N(GeneralMidiPercussion p, double beat) =>
            new Note((SevenBitNumber)(byte)p, 60, (long)(beat * tpq)) { Channel = (FourBitNumber)9, Velocity = (SevenBitNumber)100 };
        MidiFile Drums()
        {
            var chunk = new TrackChunk();
            using (var m = chunk.ManageNotes())
            {
                m.Objects.Add(N(GeneralMidiPercussion.AcousticBassDrum, 12));
                m.Objects.Add(N(GeneralMidiPercussion.AcousticSnare, 13));
                m.Objects.Add(N(GeneralMidiPercussion.AcousticBassDrum, 14));
                for (int j = 0; j < 8; j++) m.Objects.Add(N(GeneralMidiPercussion.ElectricSnare, 14 + j * 0.25));   // the fill
                m.Objects.Add(N(GeneralMidiPercussion.CrashCymbal1, 16));
            }
            return new MidiFile(chunk) { TimeDivision = new TicksPerQuarterNoteTimeDivision(tpq) };
        }
        List<(double beat, int pitch, int vel)> Read(MidiFile f) =>
            f.GetNotes().OrderBy(n => n.Time).ThenBy(n => (int)n.NoteNumber)
             .Select(n => (n.Time / (double)tpq, (int)n.NoteNumber, (int)n.Velocity)).ToList();

        var fills = new List<(double s, double e)> { (14, 16) };
        var file = Drums();
        int changed = DrumTurnFill.Apply(file, 0, tpq, fills, new List<double> { 14, 14.5, 15.5 }, null);
        Assert.That(changed, Is.EqualTo(1));
        var notes = Read(file);
        int kick = (int)GeneralMidiPercussion.AcousticBassDrum, snare = (int)GeneralMidiPercussion.ElectricSnare;
        Assert.That(notes.Where(n => n.beat < 14).Select(n => (n.beat, n.pitch)),
            Is.EqualTo(new[] { (12.0, kick), (13.0, (int)GeneralMidiPercussion.AcousticSnare) }), "before the fill: untouched");
        Assert.That(notes.Count(n => n.pitch == kick && n.beat == 14), Is.EqualTo(1), "the kick stays");
        Assert.That(notes.Where(n => n.pitch == snare).Select(n => n.beat), Is.EqualTo(new[] { 14.0, 14.5, 15.5 }),
            "the fill plays the answer's rhythm, on the fill's own snare");
        Assert.That(notes.Where(n => n.pitch == snare).Select(n => n.vel),
            Is.EqualTo(new[] { DrumTurnFill.VelocityStart, 98, DrumTurnFill.VelocityEnd }));
        Assert.That(notes.Last().beat, Is.EqualTo(16), "the crash on the next downbeat stays");

        // fewer than two answer notes, or no fill: no byte changes
        var keep = Drums(); var before = Read(keep);
        Assert.That(DrumTurnFill.Apply(keep, 0, tpq, fills, new List<double> { 15 }, null), Is.EqualTo(0));
        Assert.That(Read(keep), Is.EqualTo(before));
        Assert.That(DrumTurnFill.Apply(keep, 0, tpq, new List<(double s, double e)>(), new List<double> { 14, 15 }, null), Is.EqualTo(0));
        Assert.That(Read(keep), Is.EqualTo(before));

        // the same twice
        var again = Drums();
        DrumTurnFill.Apply(again, 0, tpq, fills, new List<double> { 14, 14.5, 15.5 }, null);
        Assert.That(Read(again), Is.EqualTo(notes));
    }

    [Test]
    public void TurnFill_OnlyTheFillsInsideTheAnswer()
    {
        // fills in the second half of bars 2 and 4 (beats 6..8 and 14..16); the bass answers in bars 3–4
        var accents = new List<MidiGenerator.AccentPoint>();
        for (int b = 0; b < 16; b++) accents.Add(Acc(b, 1f, fill: (b >= 6 && b < 8) || b >= 14));
        var turns = new BassAnswerPlanner.Turns { phraseBars = 4, from = 2, bars = 2 };
        Assert.That(DrumTurnFill.FillsInsideAnswer(accents, 4, 16, turns), Is.EqualTo(new[] { (14.0, 16.0) }));
        Assert.That(DrumTurnFill.FillsInsideAnswer(accents, 3, 16, turns), Is.Empty, "the turns are 4/4 only");
    }

    // ------------------------------------------------------------------
    // 5. slice 4 · orchestrator
    // ------------------------------------------------------------------

    private static List<(double beat, int pitch)> Onsets(PartRender r, string who, TrackRole role)
    {
        var f = r.stemsByMusician[new MusicianTrackKey(who, role)];
        double tpq = ((TicksPerQuarterNoteTimeDivision)f.TimeDivision).TicksPerQuarterNote;
        return f.GetNotes().OrderBy(n => n.Time).ThenBy(n => (int)n.NoteNumber)
                .Select(n => (System.Math.Round(n.Time / tpq, 4), (int)n.NoteNumber)).ToList();
    }

    private static bool InPhraseEnd(double beat) => (int)System.Math.Floor(beat / 4 + 1e-9) % 4 == 3;

    [Test]
    public void Unison_MovesOnlyTheBass_OnlyInThePhrasesLastBar_AndThereItStrikesWithTheChords()
    {
        var with = Render(BandConnection.Echo, Plain(), WithUnison(T.UnisonWhere.PhraseEnd, T.UnisonLead.Chords));
        Assert.That(Sig(Render(BandConnection.Echo, Plain())), Is.EqualTo(Sig(Render(BandConnection.Echo, Plain(), NoUnison()))),
            "the default table has no unison");
        var without = Render(BandConnection.Echo, Plain(), NoUnison());
        Assert.That(Stem(with, "keys", TrackRole.Backing), Is.EqualTo(Stem(without, "keys", TrackRole.Backing)),
            "led by the chords: the chords do not move");
        Assert.That(Stem(with, "drummer", TrackRole.Rhythm), Is.EqualTo(Stem(without, "drummer", TrackRole.Rhythm)));
        Assert.That(Stem(with, "bassist", TrackRole.Bassline), Is.Not.EqualTo(Stem(without, "bassist", TrackRole.Bassline)),
            "the bass copies the chords");

        var bass = Onsets(with, "bassist", TrackRole.Bassline);
        var bassWithout = Onsets(without, "bassist", TrackRole.Bassline);
        Assert.That(bass.Where(n => !InPhraseEnd(n.beat)), Is.EqualTo(bassWithout.Where(n => !InPhraseEnd(n.beat))),
            "outside the unison bars the bass is the same");

        // the chords' new hits = what the level added to the plain chords
        var plainChords = Onsets(Render(BandConnection.Independent, Plain()), "keys", TrackRole.Backing)
            .Select(n => n.beat).Distinct().ToList();
        var newHits = Onsets(with, "keys", TrackRole.Backing).Select(n => n.beat).Distinct()
            .Where(b => InPhraseEnd(b) && !plainChords.Contains(b)).ToList();
        Assert.That(newHits, Is.Not.Empty, "the fixture's chords strike in bars 4 and 8");
        var bassBeats = bass.Select(n => n.beat).Distinct().ToList();
        foreach (double b in newHits)
            Assert.That(bassBeats, Does.Contain(b), $"the bass strikes with the chords at beat {b}");
    }

    [Test]
    public void Unison_LedByTheBass_MovesTheChordsToo_AndEveryBarIsAnotherSong()
    {
        string chordsLed = Sig(Render(BandConnection.Echo, Plain(), WithUnison(T.UnisonWhere.PhraseEnd, T.UnisonLead.Chords)));
        string bassLed = Sig(Render(BandConnection.Echo, Plain(), WithUnison(T.UnisonWhere.PhraseEnd, T.UnisonLead.Bass)));
        string both = Sig(Render(BandConnection.Echo, Plain(), WithUnison(T.UnisonWhere.PhraseEnd, T.UnisonLead.Both)));
        string everyBar = Sig(Render(BandConnection.Echo, Plain(), WithUnison(T.UnisonWhere.EveryBar, T.UnisonLead.Chords)));
        string none = Sig(Render(BandConnection.Echo, Plain(), NoUnison()));
        Assert.That(new[] { chordsLed, bassLed, both, everyBar, none }.Distinct().Count(), Is.EqualTo(5));
        var keysNone = Stem(Render(BandConnection.Echo, Plain(), NoUnison()), "keys", TrackRole.Backing);
        Assert.That(Stem(Render(BandConnection.Echo, Plain(), WithUnison(T.UnisonWhere.PhraseEnd, T.UnisonLead.Bass)), "keys", TrackRole.Backing),
            Is.Not.EqualTo(keysNone), "led by the bass: the chords strike on the bass's lanes");
    }

    [Test]
    public void Unison_ByCards_IsByteIdentical_AndAFloorOverCardsThatStrike_OnlyAdds()
    {
        // ByCards never sees the unison, whatever the table says
        var loud = WithUnison(T.UnisonWhere.EveryBar, T.UnisonLead.Both);
        Assert.That(Sig(Render(BandConnection.ByCards, ByHand(3), loud)), Is.EqualTo(Sig(Render(BandConnection.ByCards, ByHand(3)))));
        Assert.That(Sig(Render(BandConnection.ByCards, Plain(), loud)), Is.EqualTo(Sig(Render(BandConnection.ByCards, Plain()))));
        // a floor over cards that already strike: every onset of the card's bass is still there
        var card = Onsets(Render(BandConnection.ByCards, ByHand(3)), "bassist", TrackRole.Bassline).Select(n => n.beat).Distinct().ToList();
        var floor = Onsets(Render(BandConnection.AtLeastEcho, ByHand(3), WithUnison(T.UnisonWhere.PhraseEnd, T.UnisonLead.Chords)), "bassist", TrackRole.Bassline).Select(n => n.beat).Distinct().ToList();
        foreach (double b in card) Assert.That(floor, Does.Contain(b), $"the floor keeps the card's hit at beat {b}");
        Assert.That(floor.Count, Is.GreaterThanOrEqualTo(card.Count));
    }

    [Test]
    public void Unison_Deterministic()
    {
        foreach (var lead in new[] { T.UnisonLead.Chords, T.UnisonLead.Bass, T.UnisonLead.Both })
        foreach (var where in new[] { T.UnisonWhere.PhraseEnd, T.UnisonWhere.EveryBar })
            Assert.That(Sig(Render(BandConnection.Echo, Plain(), WithUnison(where, lead))),
                Is.EqualTo(Sig(Render(BandConnection.Echo, Plain(), WithUnison(where, lead)))), $"{where}/{lead}");
    }

    [Test]
    public void AFloor_OverPlainCards_IsItsCommand()
    {
        // chords and bass (the drums' lead-in may differ: a plain card keeps its own,
        // and the plan has no lead-in, so it is inert either way)
        for (int i = 0; i < Floors.Length; i++)
            Assert.That(Sig(Render(Floors[i], Plain()), drums: false),
                Is.EqualTo(Sig(Render(Commands[i + 1], Plain()), drums: false)), Floors[i].ToString());
    }

    [Test]
    public void Deterministic()
    {
        foreach (var l in Commands.Concat(Floors))
            Assert.That(Sig(Render(l, Plain())), Is.EqualTo(Sig(Render(l, Plain()))), l.ToString());
    }

    // ------------------------------------------------------------------

    private static string Fields(AccentFollowSettings s) =>
        $"{s.mode}|{s.threshold}|{s.maxAttacksPerBar}|{s.velocityBoost}|{s.offVelocityCut}|{s.fillMode}|" +
        $"{s.stabBeats}|{s.fullChordOnAccent}|{s.fullChordBoost}|{s.fillEntryHit}|{s.fillCloseHit}|{s.lanes}|{s.avoidClaimedAccents}";

    private static string Marks(Mark m) =>
        $"{m.kick}|{m.crash}|{m.hatOnOne}|{m.snareUnison}|{m.openHatPrep}|{m.setupSnare}|{m.leadIn}";
}
}
#endif
