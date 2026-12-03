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

using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Standards;
using MidiGenPlay;
using MidiGenPlay.Composition;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;
using static MidiGenPlay.Composition.BasslineCardConfigSO;
using T = MidiGenPlay.Composition.BandConnectionTable;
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
        for (int s = 0; s < 4; s++)
            Assert.That(Sig(Render(Commands[s], Plain())), Is.EqualTo(Sig(Render(BandConnection.ByCards, ByHand(s)))),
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
            Assert.That(Sig(Render(f, ByHand(3))), Is.EqualTo(byCards), f.ToString());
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
