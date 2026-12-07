#if UNITY_EDITOR
// MGP-STEP-PATTERN-1 — the «step pattern» chord articulation (Funk16, gallop).
//
//   1. Parser: the four step kinds, ignored spaces, clear failures.
//   2. Pure plan (ChordArticulator.PlanHits + StepPatternPlan): onsets,
//      template tiers (velocity / length), bar anchoring in 4/4, 3/4, 5/4 and
//      6/8, two-bar templates, phase inheritance, swing, clipping, the Block
//      degrade (never silent), and that figures 0..10 do not see the template.
//   3. Card palette (StepPatternPlan.Resolve): weights, exact-fit preference,
//      invalid entries, determinism per seed, no draw for a single template.
//   4. Orchestrator: default card = no card (byte-identical), an unused list
//      is inert, the template's onsets reach the stem, determinism, invalid
//      template = Block, power-chord reduction, coexistence with the push.
//
// See runtime/SSoT_Composer_Backing_Track.md §8.10.

using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Composing;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using MidiGenPlay;
using MidiGenPlay.Composition;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;
using DwmNote = Melanchall.DryWetMidi.MusicTheory.Note;
using DwmNoteName = Melanchall.DryWetMidi.MusicTheory.NoteName;
using Hit = MidiGenPlay.Composition.ChordArticulator.Hit;

namespace MidiGenPlay.Tests.Editor
{
public class ChordStepPatternTests
{
    private const double Tol = 1e-9;

    // The four templates of the brief (A, B, C approved by ear in the
    // prototype; G = gallop).
    private const string A = "X g x g  x g X g  g x g X  g x x g";
    private const string B = "X g g x  g g X g  g x g g  X g x g";
    private const string C = "X . . x  . . X .  . . x .  . X . .";
    private const string G = "X . x x  X . x x  X . x x  X . x x";

    private static StepPatternPlan P(string text, int beatsPerBar = 4, int beatUnit = 4,
                                     int swing = 50, bool power = false)
    {
        var plan = StepPatternPlan.FromText(text, beatsPerBar, beatUnit, swing, power, out _);
        Assert.That(plan, Is.Not.Null, "fixture template must parse");
        return plan;
    }

    private static IReadOnlyList<Hit> Plan(StepPatternPlan plan, double start, double dur,
                                           int beatsPerBar = 4, int baseVelocity = 100)
        => ChordArticulator.PlanHits(ChordExpressionType.StepPattern, ArpeggioRate.Eighth,
                                     start, dur, beatsPerBar, 3, baseVelocity,
                                     stepPattern: plan);

    private static double[] Starts(IReadOnlyList<Hit> hits) => hits.Select(h => h.StartBeats).ToArray();

    private static ChordStepPatternEntry E(string steps, float weight = 1f, int swing = 50, bool power = false)
        => new ChordStepPatternEntry { steps = steps, weight = weight, swingPercent = swing, powerChord = power };

    // ------------------------------------------------------------------
    // 1. parser
    // ------------------------------------------------------------------

    [Test]
    public void Parse_FourKinds_SpacesAndBarsIgnored()
    {
        Assert.That(StepPatternPlan.TryParse(" X g | x .\t\n", out var steps, out var warning), Is.True);
        Assert.That(warning, Is.Null);
        Assert.That(steps, Is.EqualTo(new[]
        {
            ChordStepKind.Accent, ChordStepKind.Ghost, ChordStepKind.Normal, ChordStepKind.Rest,
        }));
        Assert.That(P(A).Text, Is.EqualTo("XgxgxgXggxgXgxxg"), "canonical text has no spaces");
        Assert.That(P(A).Length, Is.EqualTo(16));
    }

    [Test]
    public void Parse_UnknownCharacter_FailsAndSaysWhich()
    {
        Assert.That(StepPatternPlan.TryParse("X.x-", out var steps, out var warning), Is.False);
        Assert.That(steps, Is.Null);
        Assert.That(warning, Does.Contain("'-'").And.Contain("character 4"));

        // Case matters: G is not a ghost.
        Assert.That(StepPatternPlan.TryParse("XGxx", out _, out warning), Is.False);
        Assert.That(warning, Does.Contain("'G'"));
    }

    [Test]
    public void Parse_EmptyOnlyRestsOrTooLong_Fail()
    {
        Assert.That(StepPatternPlan.TryParse(null, out _, out var w), Is.False);
        Assert.That(w, Does.Contain("empty"));
        Assert.That(StepPatternPlan.TryParse("   ", out _, out w), Is.False);
        Assert.That(StepPatternPlan.TryParse(". . . .", out _, out w), Is.False);
        Assert.That(w, Does.Contain("no sounding step"));
        Assert.That(StepPatternPlan.TryParse(new string('x', StepPatternPlan.MaxSteps + 1), out _, out w), Is.False);
        Assert.That(w, Does.Contain("limit"));
        Assert.That(StepPatternPlan.TryParse(new string('x', StepPatternPlan.MaxSteps), out _, out w), Is.True);
    }

    [Test]
    public void Parse_LengthNotWholeBeats_IsValidWithWarning()
    {
        Assert.That(StepPatternPlan.TryParse("X.x", out var steps, out var warning), Is.True);
        Assert.That(steps.Length, Is.EqualTo(3));
        Assert.That(warning, Does.Contain("not a whole number of beats"));
    }

    // ------------------------------------------------------------------
    // 2. pure plan
    // ------------------------------------------------------------------

    [Test]
    public void EnumValues_ArePinned_AndStepPatternIsOutOfTheRandomPool()
    {
        Assert.That((int)ChordExpressionType.Block, Is.EqualTo(0));
        Assert.That((int)ChordExpressionType.Random, Is.EqualTo(6));
        Assert.That((int)ChordExpressionType.Chugging, Is.EqualTo(8));
        Assert.That((int)ChordExpressionType.Bossa, Is.EqualTo(10));
        Assert.That((int)ChordExpressionType.StepPattern, Is.EqualTo(11));
        Assert.That((int)ChordExpressionType.StepPattern,
            Is.GreaterThanOrEqualTo(RandomArticulationRoller.ConcretePoolSize));
    }

    [Test]
    public void TemplateA_OneBar_TiersByKind()
    {
        var hits = Plan(P(A), 0, 4);
        Assert.That(hits.Count, Is.EqualTo(16), "no rests in A");
        Assert.That(Starts(hits), Is.EqualTo(Enumerable.Range(0, 16).Select(i => i * 0.25)).Within(Tol));
        Assert.That(hits.All(h => h.NoteIndex == -1), "every hit is the full chord");

        // X g x g ...
        Assert.That(hits[0].Velocity, Is.EqualTo(115));
        Assert.That(hits[0].DurBeats, Is.EqualTo(0.25 * 0.90).Within(Tol));
        Assert.That(hits[1].Velocity, Is.EqualTo(42));
        Assert.That(hits[1].DurBeats, Is.EqualTo(0.25 * 0.20).Within(Tol));
        Assert.That(hits[2].Velocity, Is.EqualTo(85));
        Assert.That(hits[2].DurBeats, Is.EqualTo(0.25 * 0.55).Within(Tol));

        Assert.That(hits.Count(h => h.Velocity == 115), Is.EqualTo(3), "3 accents");
        Assert.That(hits.Count(h => h.Velocity == 85), Is.EqualTo(5), "5 normals");
        Assert.That(hits.Count(h => h.Velocity == 42), Is.EqualTo(8), "8 ghosts");
    }

    [Test]
    public void TemplateB_Counts()
    {
        var hits = Plan(P(B), 0, 4);
        Assert.That(hits.Count(h => h.Velocity == 115), Is.EqualTo(3));
        Assert.That(hits.Count(h => h.Velocity == 85), Is.EqualTo(3));
        Assert.That(hits.Count(h => h.Velocity == 42), Is.EqualTo(10));
    }

    [Test]
    public void TemplateC_Stabs_RestsAreSilent_AndTheCycleRepeatsPerBar()
    {
        var hits = Plan(P(C), 0, 8);
        Assert.That(Starts(hits), Is.EqualTo(new[]
        {
            0, 0.75, 1.5, 2.5, 3.25,
            4, 4.75, 5.5, 6.5, 7.25,
        }).Within(Tol));
    }

    [Test]
    public void Gallop_FourFour()
    {
        var hits = Plan(P(G), 0, 4);
        Assert.That(Starts(hits), Is.EqualTo(new[]
        {
            0, 0.5, 0.75, 1, 1.5, 1.75, 2, 2.5, 2.75, 3, 3.5, 3.75,
        }).Within(Tol));
        Assert.That(hits.Where((h, i) => i % 3 == 0).All(h => h.Velocity == 115), "X on every beat");
    }

    [Test]
    public void ThreeFour_TruncatesTheTemplate_EveryBarRestartsAtStepZero()
    {
        var plan = P(C, beatsPerBar: 3);
        Assert.That(plan.ExactFit, Is.False);
        var hits = Plan(plan, 0, 6, beatsPerBar: 3);
        Assert.That(Starts(hits), Is.EqualTo(new[]
        {
            0, 0.75, 1.5, 2.5,      // first 12 steps of C
            3, 3.75, 4.5, 5.5,      // again from step 0
        }).Within(Tol));
    }

    [Test]
    public void FiveFour_WrapsToStepZero_OnTheFifthBeat()
    {
        var hits = Plan(P(G, beatsPerBar: 5), 0, 10, beatsPerBar: 5);
        var bar = new[] { 0, 0.5, 0.75 };
        var expected = Enumerable.Range(0, 10).SelectMany(beat => bar.Select(o => beat + o));
        Assert.That(Starts(hits), Is.EqualTo(expected).Within(Tol), "a gallop cell on each of the five beats");

        // C over 5/4: 16 steps, then its first four (X . . x) on beat 5.
        var c = Plan(P(C, beatsPerBar: 5), 0, 5, beatsPerBar: 5);
        Assert.That(Starts(c), Is.EqualTo(new[] { 0, 0.75, 1.5, 2.5, 3.25, 4, 4.75 }).Within(Tol));
    }

    [Test]
    public void SixEight_AStepIsARealSixteenth_TwoPerBeat()
    {
        // 6/8: the beat is the eighth, so 12 sixteenths per bar.
        var exact = P("X . x X . x X . x X . x", beatsPerBar: 6, beatUnit: 8);
        Assert.That(exact.StepsPerBeat, Is.EqualTo(2));
        Assert.That(exact.StepsPerBar, Is.EqualTo(12));
        Assert.That(exact.ExactFit, Is.True);
        Assert.That(Starts(Plan(exact, 0, 6, beatsPerBar: 6)),
            Is.EqualTo(new[] { 0, 1, 1.5, 2.5, 3, 4, 4.5, 5.5 }).Within(Tol));

        // A 16-step template is truncated to its first 12 steps.
        var cut = Plan(P(G, beatsPerBar: 6, beatUnit: 8), 0, 12, beatsPerBar: 6);
        var bar = new[] { 0, 1, 1.5, 2, 3, 3.5, 4, 5, 5.5 };
        Assert.That(Starts(cut), Is.EqualTo(bar.Concat(bar.Select(x => x + 6))).Within(Tol));
    }

    [Test]
    public void TwoBarTemplate_AlternatesBars_AnchoredAtBeatZero()
    {
        var two = P("X... .... .... ....  .... .... .... ...x");
        Assert.That(two.AuthoredBars, Is.EqualTo(2));
        Assert.That(Starts(Plan(two, 0, 12)), Is.EqualTo(new[] { 0, 7.75, 8 }).Within(Tol));

        // An event that starts on the second bar reads the SECOND authored bar.
        Assert.That(Starts(Plan(two, 4, 4)), Is.EqualTo(new[] { 7.75 }).Within(Tol));

        // In 5/4 each authored bar wraps to its own step 0.
        var five = P("X... .... .... ....  .x.. .... .... ....", beatsPerBar: 5);
        Assert.That(Starts(Plan(five, 0, 10, beatsPerBar: 5)),
            Is.EqualTo(new[] { 0, 4, 5.25, 9.25 }).Within(Tol));
    }

    [Test]
    public void ExactFit_TwentySteps_IsOneFiveFourBar()
    {
        var plan = P("X... x... x... X... x.x.", beatsPerBar: 5);
        Assert.That(plan.ExactFit, Is.True);
        Assert.That(plan.AuthoredBars, Is.EqualTo(1));
        Assert.That(Starts(Plan(plan, 0, 5, beatsPerBar: 5)),
            Is.EqualTo(new[] { 0, 1, 2, 3, 4, 4.5 }).Within(Tol));
    }

    [Test]
    public void ChordChangeMidBar_InheritsThePhase_NoForcedOnsetHit()
    {
        var hits = Plan(P(C), 2, 2);
        Assert.That(Starts(hits), Is.EqualTo(new[] { 2.5, 3.25 }).Within(Tol));
    }

    [Test]
    public void NoAttackInTheWindow_OrNoTemplate_DegradesToBlock_NeverSilent()
    {
        var gap = Plan(P(C), 0.25, 0.5); // steps 1 and 2 of C are rests
        Assert.That(gap.Count, Is.EqualTo(1));
        Assert.That(gap[0].StartBeats, Is.EqualTo(0.25).Within(Tol));
        Assert.That(gap[0].DurBeats, Is.EqualTo(0.5).Within(Tol));
        Assert.That(gap[0].Velocity, Is.EqualTo(100), "Block velocity");

        var none = Plan(null, 0, 4);
        Assert.That(none.Count, Is.EqualTo(1));
        Assert.That(none[0].DurBeats, Is.EqualTo(4).Within(Tol));
    }

    [Test]
    public void HitsAreClippedAtTheEventEnd()
    {
        var hits = Plan(P(G), 0, 0.8);
        Assert.That(Starts(hits), Is.EqualTo(new[] { 0, 0.5, 0.75 }).Within(Tol));
        Assert.That(hits[2].DurBeats, Is.EqualTo(0.05).Within(Tol), "cut at 0.8");
        Assert.That(hits.All(h => h.StartBeats + h.DurBeats <= 0.8 + Tol));
    }

    [Test]
    public void Swing_DelaysTheOffSixteenth_AndHitsNeverOverlap()
    {
        var hits = Plan(P(A, swing: 60), 0, 4);
        Assert.That(hits.Count, Is.EqualTo(16));
        Assert.That(hits[0].StartBeats, Is.EqualTo(0).Within(Tol));
        Assert.That(hits[1].StartBeats, Is.EqualTo(0.30).Within(Tol), "the «e» at 60 % of the eighth");
        Assert.That(hits[2].StartBeats, Is.EqualTo(0.50).Within(Tol), "the «&» does not move");
        Assert.That(hits[3].StartBeats, Is.EqualTo(0.80).Within(Tol), "the «a»");
        Assert.That(hits[0].DurBeats, Is.EqualTo(0.30 * 0.90).Within(Tol), "X fills 90 % of its longer slot");
        Assert.That(hits[1].DurBeats, Is.EqualTo(0.20 * 0.20).Within(Tol), "ghost on the shorter slot");
        for (int i = 0; i + 1 < hits.Count; i++)
            Assert.That(hits[i].StartBeats + hits[i].DurBeats, Is.LessThanOrEqualTo(hits[i + 1].StartBeats + Tol));

        // Straight = 50; out-of-range values are clamped.
        Assert.That(P(A, swing: 0).Swing, Is.EqualTo(0.5));
        Assert.That(P(A, swing: 90).Swing, Is.EqualTo(0.75));
    }

    [Test]
    public void Velocities_AreClampedTo1_127()
    {
        var loud = Plan(P("Xxg."), 0, 1, baseVelocity: 127);
        Assert.That(loud.Select(h => h.Velocity), Is.EqualTo(new[] { 127, 108, 53 }));
        var quiet = Plan(P("Xxg."), 0, 1, baseVelocity: 1);
        Assert.That(quiet.All(h => h.Velocity >= 1), "velocity 0 would be a note-off");
    }

    [Test]
    public void Plan_IsDeterministic()
    {
        var a = Plan(P(A, swing: 56), 3, 9);
        var b = Plan(P(A, swing: 56), 3, 9);
        Assert.That(a.Count, Is.EqualTo(b.Count));
        for (int i = 0; i < a.Count; i++)
        {
            Assert.That(a[i].StartBeats, Is.EqualTo(b[i].StartBeats));
            Assert.That(a[i].DurBeats, Is.EqualTo(b[i].DurBeats));
            Assert.That(a[i].Velocity, Is.EqualTo(b[i].Velocity));
        }
    }

    [Test]
    public void FiguresZeroToTen_IgnoreTheTemplate()
    {
        var plan = P(A, swing: 60);
        for (int v = 0; v <= 10; v++)
        {
            var expr = (ChordExpressionType)v;
            foreach (var (start, dur, bpb) in new[] { (0.0, 4.0, 4), (1.5, 2.5, 4), (0.0, 6.0, 3), (2.0, 8.0, 5) })
            {
                var plain = ChordArticulator.PlanHits(expr, ArpeggioRate.Sixteenth, start, dur, bpb, 3, 96);
                var with = ChordArticulator.PlanHits(expr, ArpeggioRate.Sixteenth, start, dur, bpb, 3, 96,
                                                     stepPattern: plan);
                Assert.That(with.Count, Is.EqualTo(plain.Count), $"{expr}");
                for (int i = 0; i < plain.Count; i++)
                {
                    Assert.That(with[i].StartBeats, Is.EqualTo(plain[i].StartBeats), $"{expr} start {i}");
                    Assert.That(with[i].DurBeats, Is.EqualTo(plain[i].DurBeats), $"{expr} dur {i}");
                    Assert.That(with[i].Velocity, Is.EqualTo(plain[i].Velocity), $"{expr} vel {i}");
                    Assert.That(with[i].NoteIndex, Is.EqualTo(plain[i].NoteIndex), $"{expr} idx {i}");
                }
            }
        }
    }

    [Test]
    public void Emit_PreservesTheVoicing_EveryHitStrikesExactlyItsPitches()
    {
        var voicing = new List<DwmNote>
        {
            DwmNote.Get(DwmNoteName.G, 4), DwmNote.Get(DwmNoteName.C, 4),
            DwmNote.Get(DwmNoteName.E, 4), DwmNote.Get(DwmNoteName.B, 4),
        };
        var hits = ChordArticulator.PlanHits(ChordExpressionType.StepPattern, ArpeggioRate.Eighth,
                                             0, 4, 4, voicing.Count, 100, stepPattern: P(A));
        var pb = new PatternBuilder();
        ChordArticulator.EmitHits(pb, voicing, MusicalTimeSpan.Quarter, ChordExpressionType.StepPattern, hits);
        var file = pb.Build().ToFile(TempoMap.Create(Tempo.FromBeatsPerMinute(120)));

        var expected = voicing.Select(n => (int)n.NoteNumber).OrderBy(x => x).ToArray();
        var groups = file.GetNotes().GroupBy(n => n.Time).ToList();
        Assert.That(groups.Count, Is.EqualTo(16));
        foreach (var g in groups)
            Assert.That(g.Select(n => (int)n.NoteNumber).OrderBy(x => x), Is.EqualTo(expected),
                "no pitch created, dropped or moved");
    }

    // ------------------------------------------------------------------
    // 3. card palette
    // ------------------------------------------------------------------

    [Test]
    public void Resolve_EmptyOrAllInvalid_IsNull_WithReasons()
    {
        var warnings = new List<string>();
        Assert.That(StepPatternPlan.Resolve(null, 4, 4, new System.Random(1), warnings), Is.Null);
        Assert.That(warnings, Has.Count.EqualTo(1));

        warnings.Clear();
        var bad = new List<ChordStepPatternEntry> { E("X?x"), E("....") };
        Assert.That(StepPatternPlan.Resolve(bad, 4, 4, new System.Random(1), warnings), Is.Null);
        Assert.That(warnings.Count, Is.EqualTo(2));
        Assert.That(warnings[0], Does.Contain("stepPatterns[0]"));
    }

    [Test]
    public void Resolve_SingleTemplate_DrawsNothing()
    {
        var rng = new System.Random(99);
        var plan = StepPatternPlan.Resolve(new List<ChordStepPatternEntry> { E(A, swing: 56) }, 4, 4, rng);
        Assert.That(plan.Text, Is.EqualTo("XgxgxgXggxgXgxxg"));
        Assert.That(plan.Swing, Is.EqualTo(0.56).Within(Tol));
        Assert.That(rng.Next(), Is.EqualTo(new System.Random(99).Next()), "the stream was not consumed");

        // An invalid neighbour is dropped and still nothing is drawn.
        rng = new System.Random(99);
        StepPatternPlan.Resolve(new List<ChordStepPatternEntry> { E("nope"), E(C) }, 4, 4, rng);
        Assert.That(rng.Next(), Is.EqualTo(new System.Random(99).Next()));
    }

    [Test]
    public void Resolve_PrefersTheTemplateThatFitsTheMeter()
    {
        var card = new List<ChordStepPatternEntry> { E(G), E("X.xx X.xx X.xx X.xx X.xx") };
        for (int seed = 0; seed < 20; seed++)
        {
            Assert.That(StepPatternPlan.Resolve(card, 4, 4, new System.Random(seed)).Length, Is.EqualTo(16));
            Assert.That(StepPatternPlan.Resolve(card, 5, 4, new System.Random(seed)).Length, Is.EqualTo(20));
            // 3/4: neither fits, so both compete.
            Assert.That(StepPatternPlan.Resolve(card, 3, 4, new System.Random(seed)), Is.Not.Null);
        }
    }

    [Test]
    public void Resolve_Weights_AndDeterminismPerSeed()
    {
        var card = new List<ChordStepPatternEntry> { E(A), E(B), E(C, weight: 0f) };
        var seen = new HashSet<string>();
        for (int seed = 0; seed < 64; seed++)
        {
            var first = StepPatternPlan.Resolve(card, 4, 4, new System.Random(seed)).Text;
            var again = StepPatternPlan.Resolve(card, 4, 4, new System.Random(seed)).Text;
            Assert.That(again, Is.EqualTo(first), "same seed, same template");
            seen.Add(first);
        }
        Assert.That(seen, Is.EquivalentTo(new[] { P(A).Text, P(B).Text }), "weight 0 never plays; A and B both do");

        // Every weight <= 0: they all count 1 (never silent), with a warning.
        var zero = new List<ChordStepPatternEntry> { E(A, weight: 0f), E(B, weight: -1f) };
        var warnings = new List<string>();
        Assert.That(StepPatternPlan.Resolve(zero, 4, 4, new System.Random(3), warnings), Is.Not.Null);
        Assert.That(warnings.Any(w => w.Contains("weight")));
    }

    // ------------------------------------------------------------------
    // 4. orchestrator
    // ------------------------------------------------------------------

    private static ChordProgressionData TwoBarsEach()
    {
        var p = Dbg1Fixtures.Progression("StepPatternProg",
            (ScaleDegree.Tonic, ChordQuality.Major), (ScaleDegree.Subdominant, ChordQuality.Major));
        // subdivisions = 4 (Dbg1Fixtures) → 16 steps per bar: two bars = 32 steps.
        p.Measures = 4;
        p.events[0].startStep = 0;  p.events[0].lengthSteps = 32;
        p.events[1].startStep = 32; p.events[1].lengthSteps = 32;
        return p;
    }

    private static BackingCardConfigSO Card(ChordExpressionType expr, params ChordStepPatternEntry[] entries)
    {
        var c = ScriptableObject.CreateInstance<BackingCardConfigSO>();
        c.name = "StepCard";
        c.chordExpression = expr;
        c.stepPatterns = entries.ToList();
        return c;
    }

    private static PartRender Render(TrackStyleBundleSO backing, int seed = 7)
    {
        var orch = Dbg1Fixtures.Orchestrator(Dbg1Fixtures.Settings());
        var part = Dbg1Fixtures.Part(
            Dbg1Fixtures.Track(TrackRole.Backing, Dbg1Fixtures.Instrument(), pattern: TwoBarsEach(), style: backing));
        part.Measures = 4;
        return Dbg1Fixtures.Render(orch, part, null, seed: seed);
    }

    private static MidiFile Stem(PartRender r)
        => r.stemsByMusician[new MusicianTrackKey(Dbg1Fixtures.Musician, TrackRole.Backing)];

    /// <summary>Distinct note-on instants of the backing stem, in beats from its first note.</summary>
    private static double[] Onsets(PartRender r)
    {
        var f = Stem(r);
        var tpq = ((TicksPerQuarterNoteTimeDivision)f.TimeDivision).TicksPerQuarterNote;
        var t = f.GetNotes().Select(n => n.Time).Distinct().OrderBy(x => x).ToArray();
        return t.Select(x => (x - t[0]) / (double)tpq).ToArray();
    }

    private static ulong H(TrackStyleBundleSO backing, int seed = 7) => Dbg1Fixtures.Fnv(Render(backing, seed).merged);

    [Test]
    public void DefaultCard_AndUnusedTemplateList_AreByteIdentical()
    {
        var none = H(null);
        Assert.That(H(Card(ChordExpressionType.Block)), Is.EqualTo(none), "default card = no card");
        Assert.That(H(Card(ChordExpressionType.Block, E(A), E(C))), Is.EqualTo(none),
            "templates are inert unless the expression is StepPattern");

        var staccato = H(Card(ChordExpressionType.Staccato));
        Assert.That(H(Card(ChordExpressionType.Staccato, E(A, swing: 60, power: true))), Is.EqualTo(staccato));
    }

    [Test]
    public void StepPattern_OnsetsReachTheStem_AndAreDeterministic()
    {
        var card = Card(ChordExpressionType.StepPattern, E(C));
        var r = Render(card);
        var bar = new[] { 0, 0.75, 1.5, 2.5, 3.25 };
        var expected = Enumerable.Range(0, 4).SelectMany(b => bar.Select(o => b * 4 + o));
        Assert.That(Onsets(r), Is.EqualTo(expected).Within(1e-6));

        Assert.That(Dbg1Fixtures.Fnv(Render(card).merged), Is.EqualTo(Dbg1Fixtures.Fnv(r.merged)), "determinism");

        // Several templates: still the same bytes for the same seed.
        var palette = Card(ChordExpressionType.StepPattern, E(A), E(B), E(C), E(G));
        Assert.That(H(palette, seed: 21), Is.EqualTo(H(palette, seed: 21)));
    }

    [Test]
    public void StepPattern_WithoutAValidTemplate_RendersAsBlock()
    {
        var block = H(Card(ChordExpressionType.Block));
        Assert.That(H(Card(ChordExpressionType.StepPattern)), Is.EqualTo(block), "empty list");
        Assert.That(H(Card(ChordExpressionType.StepPattern, E("X?xx"))), Is.EqualTo(block), "invalid text");
    }

    [Test]
    public void PowerChordTemplate_StrikesRootAndFifthOnly()
    {
        var full = Stem(Render(Card(ChordExpressionType.StepPattern, E(G))));
        var power = Stem(Render(Card(ChordExpressionType.StepPattern, E(G, power: true))));

        // The stem does not start at tick 0: read the chord at its first onset.
        int Classes(MidiFile f)
        {
            var notes = f.GetNotes();
            long first = notes.Min(n => n.Time);
            return notes.Where(n => n.Time == first)
                        .Select(n => (int)n.NoteNumber % 12).Distinct().Count();
        }
        Assert.That(Classes(full), Is.EqualTo(3), "major triad");
        Assert.That(Classes(power), Is.EqualTo(2), "root and fifth");
        Assert.That(power.GetNotes().Select(n => n.Time).Distinct().Count(),
            Is.EqualTo(full.GetNotes().Select(n => n.Time).Distinct().Count()), "same rhythm");
    }

    [Test]
    public void StepPattern_WithThePush_TheNewChordStartsEarly_AndNothingOverlaps()
    {
        var card = Card(ChordExpressionType.StepPattern, E(C));
        card.harmonicRhythm.anticipation = HarmonicRhythmSettings.Anticipation.Eighth;
        var r = Render(card);
        var onsets = Onsets(r);
        Assert.That(onsets, Has.Some.EqualTo(7.5).Within(1e-6), "the IV chord is pushed an eighth");
        Assert.That(onsets, Has.None.EqualTo(8.0).Within(1e-6), "its downbeat accent moved, it was not doubled");

        // No two notes of the same pitch sound at once.
        foreach (var g in Stem(r).GetNotes().GroupBy(n => (int)n.NoteNumber))
        {
            var ordered = g.OrderBy(n => n.Time).ToList();
            for (int i = 0; i + 1 < ordered.Count; i++)
                Assert.That(ordered[i].Time + ordered[i].Length, Is.LessThanOrEqualTo(ordered[i + 1].Time));
        }
        Assert.That(Dbg1Fixtures.Fnv(Render(card).merged), Is.EqualTo(Dbg1Fixtures.Fnv(r.merged)));
    }
}
}
#endif
