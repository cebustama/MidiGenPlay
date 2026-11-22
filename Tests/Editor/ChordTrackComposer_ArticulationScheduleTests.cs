#if UNITY_EDITOR
// MGP-ARTIC-SCHED-1 — EditMode tests for the bar-plan articulation schedules
// (runtime/SSoT_Composer_Backing_Track.md §8.5, "Bar-plan schedules").
//
// Two layers, as in §8.5's test surface:
//   Seam     — RandomArticulationRoller: PerEvent identity with the ARTIC-1
//              draws, plan shapes, fixed 2-draw budget, B != A, pool edges.
//   Composer — ChordTrackComposer GRID path end-to-end with a real card:
//              off = identical render, plan figures land on the right BARS
//              (across repeats, in 3/4 and 5/4), a fixed figure ignores the
//              plan, same seed = same notes.
//
// Shared fixtures: Dbg1Fixtures (SongOrchestratorKeyingTests.cs, same assembly).

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using MidiGenPlay;
using MidiGenPlay.Composition;
using static MidiGenPlay.MusicTheory.MusicTheory;
using TimeSignature = MidiGenPlay.MusicTheory.MusicTheory.TimeSignature;

namespace MidiGenPlay.Tests.Editor
{
    public class ChordTrackComposer_ArticulationScheduleTests
    {
        private const int Channel = 3;
        private const int Bpm = 120;
        private const int Seed = 11;

        // ==================================================================
        // Seam — RandomArticulationRoller
        // ==================================================================

        private static RandomArticulationRoller Roller(
            int seed, ArticulationSchedule schedule,
            int phraseBars = 4, int alternateEvery = 1,
            float chance = 0.25f,
            IReadOnlyList<ChordExpressionWeight> weights = null)
            => new RandomArticulationRoller(
                new System.Random(seed), chance, weights,
                rateRng: null, schedule: schedule,
                phraseBars: phraseBars, alternateEvery: alternateEvery);

        private static List<ChordExpressionType> ByBar(
            RandomArticulationRoller r, int bars)
            => Enumerable.Range(0, bars).Select(bar => r.NextFigure(bar)).ToList();

        [Test]
        public void PerEvent_BarOverload_IsTheArtic1SequenceExactly()
        {
            // Off = byte-identical: with the default schedule the bar index is
            // ignored and the draws are the ARTIC-1 draws, event for event.
            foreach (float chance in new[] { 0f, 0.25f, 1f })
            for (int seed = 1; seed <= 20; seed++)
            {
                var legacy = new RandomArticulationRoller(
                    new System.Random(seed), chance, null);
                var scheduled = Roller(seed, ArticulationSchedule.PerEvent,
                                       chance: chance);

                var a = Enumerable.Range(0, 32).Select(_ => legacy.NextFigure()).ToList();
                var b = Enumerable.Range(0, 32).Select(i => scheduled.NextFigure(i / 3)).ToList();

                Assert.That(b, Is.EqualTo(a),
                    $"PerEvent must reproduce NextFigure() (seed={seed}, chance={chance}).");
            }
        }

        [Test]
        public void HoldThenTurn_HoldsAThenTurnsOnTheLastBarOfEachPhrase(
            [Values(4, 8)] int n)
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var figs = ByBar(Roller(seed, ArticulationSchedule.HoldThenTurn, phraseBars: n), n * 3);
                var a = figs[0];
                var b = figs[n - 1];

                Assert.That(b, Is.Not.EqualTo(a), $"B must differ from A (seed={seed}).");
                Assert.That(a, Is.Not.EqualTo(ChordExpressionType.Random));
                Assert.That(b, Is.Not.EqualTo(ChordExpressionType.Random));
                for (int bar = 0; bar < figs.Count; bar++)
                {
                    var expected = (bar % n) == n - 1 ? b : a;
                    Assert.That(figs[bar], Is.EqualTo(expected),
                        $"seed={seed} N={n} bar={bar}");
                }
            }
        }

        [Test]
        public void AlternateBars_AlternatesInBlocksOfN([Values(1, 2, 3)] int every)
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var figs = ByBar(Roller(seed, ArticulationSchedule.AlternateBars,
                                        alternateEvery: every), 12);
                var a = figs[0];
                var b = figs[every];
                Assert.That(b, Is.Not.EqualTo(a), $"B must differ from A (seed={seed}).");
                for (int bar = 0; bar < figs.Count; bar++)
                    Assert.That(figs[bar], Is.EqualTo(((bar / every) % 2) == 0 ? a : b),
                        $"seed={seed} every={every} bar={bar}");
            }
        }

        [Test]
        public void Plan_IsDeterministicPerSeed_AndVariesAcrossSeeds()
        {
            var pairs = new HashSet<(ChordExpressionType, ChordExpressionType)>();
            for (int seed = 1; seed <= 40; seed++)
            {
                var x = ByBar(Roller(seed, ArticulationSchedule.HoldThenTurn), 8);
                var y = ByBar(Roller(seed, ArticulationSchedule.HoldThenTurn), 8);
                Assert.That(y, Is.EqualTo(x), $"Same seed must give the same plan (seed={seed}).");
                pairs.Add((x[0], x[3]));
            }
            Assert.That(pairs.Count, Is.GreaterThan(3),
                "Different seeds must produce different (A, B) plans.");
        }

        [Test]
        public void Plan_ConsumesExactlyTwoDraws_RegardlessOfBarsOrChance()
        {
            // The plan draws A and B once; later bars are a pure lookup. Pinned
            // by reading the next value off the shared stream.
            foreach (float chance in new[] { 0f, 1f })
            {
                var rng = new System.Random(Seed);
                var r = new RandomArticulationRoller(rng, chance, null, null,
                    ArticulationSchedule.HoldThenTurn, 4, 1);
                for (int bar = 0; bar < 64; bar++) r.NextFigure(bar);

                var reference = new System.Random(Seed);
                reference.NextDouble(); reference.NextDouble();
                Assert.That(rng.NextDouble(), Is.EqualTo(reference.NextDouble()),
                    $"A plan must consume exactly two draws (chance={chance}).");
            }
        }

        [Test]
        public void TwoFigurePool_BIsAlwaysTheOtherFigure()
        {
            var weights = new List<ChordExpressionWeight>
            {
                new ChordExpressionWeight { figure = ChordExpressionType.Block, weight = 5f },
                new ChordExpressionWeight { figure = ChordExpressionType.Offbeat, weight = 1f },
            };
            for (int seed = 1; seed <= 30; seed++)
            {
                var figs = ByBar(Roller(seed, ArticulationSchedule.AlternateBars,
                                        weights: weights), 2);
                CollectionAssert.AreEquivalent(
                    new[] { ChordExpressionType.Block, ChordExpressionType.Offbeat }, figs,
                    $"seed={seed}");
            }
        }

        [Test]
        public void SingleFigurePool_PlanCollapsesToThatFigure()
        {
            var weights = new List<ChordExpressionWeight>
            {
                new ChordExpressionWeight { figure = ChordExpressionType.PerBeat, weight = 1f },
            };
            var figs = ByBar(Roller(Seed, ArticulationSchedule.HoldThenTurn,
                                    weights: weights), 8);
            Assert.That(figs, Is.All.EqualTo(ChordExpressionType.PerBeat),
                "B != A is impossible with one figure; the plan holds it (never throws).");
        }

        [Test]
        public void PhraseLongerThanPart_HasNoTurn()
        {
            // Anchored at bar 0, like the drum fills: an 8-bar phrase over a
            // 4-bar part never reaches its turn bar.
            var figs = ByBar(Roller(Seed, ArticulationSchedule.HoldThenTurn, phraseBars: 8), 4);
            Assert.That(figs, Is.All.EqualTo(figs[0]));
        }

        [Test]
        public void PhraseBarsBelowTwo_IsClampedToTwo()
        {
            var clamped = ByBar(Roller(Seed, ArticulationSchedule.HoldThenTurn, phraseBars: 1), 6);
            var two = ByBar(Roller(Seed, ArticulationSchedule.HoldThenTurn, phraseBars: 2), 6);
            Assert.That(clamped, Is.EqualTo(two));
        }

        [Test]
        public void BarIndexOf_CountsPartMeterBars()
        {
            Assert.That(ChordTrackComposer.BarIndexOf(0, 4), Is.EqualTo(0));
            Assert.That(ChordTrackComposer.BarIndexOf(3.75, 4), Is.EqualTo(0));
            Assert.That(ChordTrackComposer.BarIndexOf(4, 4), Is.EqualTo(1));
            Assert.That(ChordTrackComposer.BarIndexOf(6, 3), Is.EqualTo(2));
            Assert.That(ChordTrackComposer.BarIndexOf(14, 5), Is.EqualTo(2));
            Assert.That(ChordTrackComposer.BarIndexOf(15, 5), Is.EqualTo(3));
        }

        // ==================================================================
        // Composer — GRID path, emitted notes and DBG-1 readback
        // ==================================================================

        private static BackingCardConfigSO Card(
            ChordExpressionType expr,
            ArticulationSchedule schedule = ArticulationSchedule.PerEvent,
            int phraseBars = 4, int alternateEvery = 1, float chance = 0.25f)
        {
            var c = ScriptableObject.CreateInstance<BackingCardConfigSO>();
            c.name = $"Card_{expr}_{schedule}";
            c.chordExpression = expr;
            c.arpeggioRate = ArpeggioRate.Eighth;
            c.randomRerollChance = chance;
            c.articulationSchedule = schedule;
            c.articulationPhraseBars = phraseBars;
            c.articulationAlternateEvery = alternateEvery;
            return c;
        }

        private static readonly (ScaleDegree, ChordQuality)[] Degrees =
        {
            (ScaleDegree.Tonic, ChordQuality.Major),
            (ScaleDegree.Submediant, ChordQuality.Minor),
            (ScaleDegree.Subdominant, ChordQuality.Major),
            (ScaleDegree.Dominant, ChordQuality.Major),
        };

        /// <summary>Progression of <paramref name="measures"/> bars in
        /// <paramref name="ts"/>, 4 steps per beat, with one event per beat
        /// group listed in <paramref name="beatSplit"/> (e.g. {3,2} in 5/4 =
        /// two events per bar of 3 and 2 beats).</summary>
        private static ChordProgressionData Prog(
            TimeSignature ts, int measures, params int[] beatSplit)
        {
            const int spb = 4;
            var p = ScriptableObject.CreateInstance<ChordProgressionData>();
            p.name = $"SchedProg_{ts}_{measures}";
            p.DisplayName = p.name;
            p.TimeSignature = ts;
            p.Measures = measures;
            p.subdivisions = spb;
            p.events = new List<ChordProgressionData.ChordEvent>();

            int beatsPerBar = beatSplit.Sum();
            int k = 0;
            for (int m = 0; m < measures; m++)
            {
                int beat = 0;
                foreach (int len in beatSplit)
                {
                    var (deg, q) = Degrees[k++ % Degrees.Length];
                    p.events.Add(new ChordProgressionData.ChordEvent
                    {
                        degree = deg,
                        quality = q,
                        degreeAccidental = 0,
                        startStep = (m * beatsPerBar + beat) * spb,
                        lengthSteps = len * spb,
                        velocity = 96,
                    });
                    beat += len;
                }
            }
            return p;
        }

        private static (List<(long tick, int note, int vel, long len)> notes,
                        ResolvedTrackChoice readback)
            Render(BackingCardConfigSO card, ChordProgressionData prog,
                   TimeSignature ts, int partMeasures)
        {
            var settings = Dbg1Fixtures.Settings();
            var inst = Dbg1Fixtures.Instrument();
            var composer = new ChordTrackComposer(settings, voicer: null);

            var part = Dbg1Fixtures.Part(
                Dbg1Fixtures.Track(TrackRole.Backing, inst, pattern: prog, style: card));
            part.TimeSignature = ts;
            part.Measures = partMeasures;

            ResolvedTrackChoice readback = null;
            var ctx = new MidiGenerator.GenContext
            {
                Settings = settings,
                rng = new System.Random(Seed),
                trackSeed = Seed,
                ReportResolved = r => readback = r,
            };

            var file = composer.Compose(part, part.Tracks[0], Bpm, Channel, ctx);
            return (file.GetNotes()
                        .Select(n => ((long)n.Time, (int)n.NoteNumber,
                                      (int)n.Velocity, (long)n.Length))
                        .OrderBy(n => n.Item1).ThenBy(n => n.Item2)
                        .ToList(),
                    readback);
        }

        [Test]
        public void Off_DefaultCard_RendersIdenticallyToExplicitPerEvent()
        {
            var prog = Prog(TimeSignature.FourFour, 4, 2, 2);
            var dflt = ScriptableObject.CreateInstance<BackingCardConfigSO>();
            dflt.chordExpression = ChordExpressionType.Random;
            dflt.randomRerollChance = 0.25f;

            var a = Render(dflt, prog, TimeSignature.FourFour, 8);
            var b = Render(Card(ChordExpressionType.Random, ArticulationSchedule.PerEvent),
                           prog, TimeSignature.FourFour, 8);

            Assert.That(dflt.articulationSchedule, Is.EqualTo(ArticulationSchedule.PerEvent),
                "The new field must default to PerEvent (opt-in per card).");
            Assert.That(b.notes, Is.EqualTo(a.notes));
            Assert.That(b.readback.resolvedFigures, Is.EqualTo(a.readback.resolvedFigures));
        }

        [Test]
        public void HoldThenTurn_LandsOnBars_AcrossRepeats()
        {
            // 4-bar progression, two chords per bar, over an 8-bar part
            // (2 repeats): the bar index is absolute, so bars 3 and 7 turn.
            var r = Render(Card(ChordExpressionType.Random, ArticulationSchedule.HoldThenTurn, 4),
                           Prog(TimeSignature.FourFour, 4, 2, 2),
                           TimeSignature.FourFour, 8).readback;

            var figs = r.resolvedFigures;
            Assert.That(figs, Has.Count.EqualTo(16));
            var a = figs[0];
            var b = figs[6];
            Assert.That(b, Is.Not.EqualTo(a));
            for (int ev = 0; ev < 16; ev++)
            {
                int bar = ev / 2;
                Assert.That(figs[ev], Is.EqualTo(bar % 4 == 3 ? b : a), $"event {ev} (bar {bar})");
            }
        }

        [Test]
        public void HoldThenTurn_InIrregularMeters_CountsBarsByPartMeter(
            [Values(TimeSignature.ThreeFour, TimeSignature.FiveFour)] TimeSignature ts)
        {
            int[] split = ts == TimeSignature.ThreeFour ? new[] { 2, 1 } : new[] { 3, 2 };
            var r = Render(Card(ChordExpressionType.Random, ArticulationSchedule.HoldThenTurn, 4),
                           Prog(ts, 4, split), ts, 4).readback;

            var figs = r.resolvedFigures;
            Assert.That(figs, Has.Count.EqualTo(8));
            var a = figs[0];
            Assert.That(figs.Take(6), Is.All.EqualTo(a), "bars 0..2 hold A");
            Assert.That(figs[6], Is.Not.EqualTo(a), "bar 3 turns");
            Assert.That(figs[7], Is.EqualTo(figs[6]), "both events of bar 3 share B");
        }

        [Test]
        public void AlternateBars_EveryTwo_IsAABB()
        {
            var figs = Render(Card(ChordExpressionType.Random, ArticulationSchedule.AlternateBars,
                                   alternateEvery: 2),
                              Prog(TimeSignature.FourFour, 4, 4),
                              TimeSignature.FourFour, 8).readback.resolvedFigures;

            Assert.That(figs, Has.Count.EqualTo(8));
            var a = figs[0];
            var b = figs[2];
            Assert.That(b, Is.Not.EqualTo(a));
            Assert.That(figs, Is.EqualTo(new List<ChordExpressionType> { a, a, b, b, a, a, b, b }));
        }

        [Test]
        public void Plan_RenderIsDeterministicPerSeed()
        {
            var prog = Prog(TimeSignature.FourFour, 4, 2, 2);
            var card = Card(ChordExpressionType.Random, ArticulationSchedule.HoldThenTurn, 4);
            var x = Render(card, prog, TimeSignature.FourFour, 8).notes;
            var y = Render(card, prog, TimeSignature.FourFour, 8).notes;
            Assert.That(y, Is.EqualTo(x));
        }

        [Test]
        public void FixedFigure_IgnoresThePlan(
            [Values(ArticulationSchedule.HoldThenTurn, ArticulationSchedule.AlternateBars)]
            ArticulationSchedule schedule)
        {
            var prog = Prog(TimeSignature.FourFour, 4, 2, 2);
            var plain = Render(Card(ChordExpressionType.Offbeat), prog, TimeSignature.FourFour, 8);
            var planned = Render(Card(ChordExpressionType.Offbeat, schedule), prog,
                                 TimeSignature.FourFour, 8);

            Assert.That(planned.notes, Is.EqualTo(plain.notes));
            Assert.That(planned.readback.resolvedFigures, Is.Null,
                "A fixed figure builds no roller: nothing to plan.");
        }

        // ==================================================================
        // MGP-ARTIC-SCHED-2 — chords longer than a bar (F-SCHED-1)
        // ==================================================================

        /// <summary><paramref name="chords"/> events of
        /// <paramref name="barsPerChord"/> bars each, 4/4, 4 steps per beat
        /// (the shape of ALWTTT's Prog_Maj_AxisRot_8c: IV(2) I(2) V(2) vi(2)).</summary>
        private static ChordProgressionData LongChordsProg(int chords, int barsPerChord)
        {
            const int spb = 4;
            var p = ScriptableObject.CreateInstance<ChordProgressionData>();
            p.name = $"SchedLongProg_{chords}x{barsPerChord}";
            p.DisplayName = p.name;
            p.TimeSignature = TimeSignature.FourFour;
            p.Measures = chords * barsPerChord;
            p.subdivisions = spb;
            p.events = new List<ChordProgressionData.ChordEvent>();
            for (int k = 0; k < chords; k++)
            {
                var (deg, q) = Degrees[k % Degrees.Length];
                p.events.Add(new ChordProgressionData.ChordEvent
                {
                    degree = deg,
                    quality = q,
                    degreeAccidental = 0,
                    startStep = k * barsPerChord * 4 * spb,
                    lengthSteps = barsPerChord * 4 * spb,
                    velocity = 96,
                });
            }
            return p;
        }

        [Test]
        public void HoldThenTurn_TwoBarChords_SplitOnTheTurnBar()
        {
            // Chords start on bars 0, 2, 4, 6: the turn bars 3 and 7 have no
            // onset. Before SCHED-2 the turn never sounded (F-SCHED-1); now the
            // chord that crosses bar 3 / 7 is split there and plays B.
            var figs = Render(Card(ChordExpressionType.Random, ArticulationSchedule.HoldThenTurn, 4),
                              LongChordsProg(4, 2), TimeSignature.FourFour, 8)
                       .readback.resolvedFigures;

            Assert.That(figs, Has.Count.EqualTo(6), "4 events + 2 turn segments");
            var a = figs[0];
            var b = figs[2];
            Assert.That(b, Is.Not.EqualTo(a));
            Assert.That(figs, Is.EqualTo(new List<ChordExpressionType> { a, a, b, a, a, b }));
        }

        [Test]
        public void AlternateBars_TwoBarChords_SplitEveryBar()
        {
            var figs = Render(Card(ChordExpressionType.Random, ArticulationSchedule.AlternateBars,
                                   alternateEvery: 1),
                              LongChordsProg(4, 2), TimeSignature.FourFour, 8)
                       .readback.resolvedFigures;

            Assert.That(figs, Has.Count.EqualTo(8));
            var a = figs[0];
            var b = figs[1];
            Assert.That(b, Is.Not.EqualTo(a));
            Assert.That(figs, Is.EqualTo(new List<ChordExpressionType> { a, b, a, b, a, b, a, b }));
        }

        [Test]
        public void PerEvent_TwoBarChords_NeverSplits()
        {
            var figs = Render(Card(ChordExpressionType.Random, ArticulationSchedule.PerEvent),
                              LongChordsProg(4, 2), TimeSignature.FourFour, 8)
                       .readback.resolvedFigures;
            Assert.That(figs, Has.Count.EqualTo(4), "one figure per event, as in ARTIC-1");
        }

        [Test]
        public void SingleFigurePool_TwoBarChords_NoSplit_SameNotesAsPerEvent()
        {
            var weights = new List<ChordExpressionWeight>
            {
                new ChordExpressionWeight { figure = ChordExpressionType.Block, weight = 1f },
            };
            var held = Card(ChordExpressionType.Random, ArticulationSchedule.HoldThenTurn, 4);
            held.randomFigureWeights = weights;
            var plain = Card(ChordExpressionType.Random, ArticulationSchedule.PerEvent);
            plain.randomFigureWeights = weights;

            var prog = LongChordsProg(4, 2);
            var x = Render(held, prog, TimeSignature.FourFour, 8);
            var y = Render(plain, prog, TimeSignature.FourFour, 8);

            Assert.That(x.readback.resolvedFigures, Has.Count.EqualTo(4), "A == B: nothing to split");
            Assert.That(x.notes, Is.EqualTo(y.notes));
        }

        // ==================================================================
        // MGP-ARTIC-SCHED-3 — Random schedule sentinel + the bass reads it
        // ==================================================================

        [Test]
        public void ResolveSchedule_PassesThroughAndRandomDrawsBothValues()
        {
            foreach (var s in new[] { ArticulationSchedule.PerEvent,
                                      ArticulationSchedule.HoldThenTurn,
                                      ArticulationSchedule.AlternateBars })
                Assert.That(ChordTrackComposer.ResolveSchedule(s, 123), Is.EqualTo(s));

            var seen = new HashSet<ArticulationSchedule>();
            for (int seed = 0; seed < 64; seed++)
            {
                var r = ChordTrackComposer.ResolveSchedule(ArticulationSchedule.Random, seed);
                Assert.That(r, Is.EqualTo(ChordTrackComposer.ResolveSchedule(ArticulationSchedule.Random, seed)),
                    "deterministic per seed");
                Assert.That(r, Is.EqualTo(ArticulationSchedule.PerEvent).Or.EqualTo(ArticulationSchedule.HoldThenTurn));
                seen.Add(r);
            }
            Assert.That(seen, Has.Count.EqualTo(2), "both PerEvent and HoldThenTurn reachable");
        }

        [Test]
        public void RandomSchedule_RendersExactlyAsTheScheduleItResolvedTo()
        {
            var prog = LongChordsProg(4, 2);
            var rnd = Render(Card(ChordExpressionType.Random, ArticulationSchedule.Random, 4),
                             prog, TimeSignature.FourFour, 8);
            var resolved = rnd.readback.articulationSchedule;
            Assert.That(resolved, Is.Not.Null);
            Assert.That(resolved.Value, Is.Not.EqualTo(ArticulationSchedule.Random));
            Assert.That(rnd.readback.articulationScheduleFromRandom, Is.True);

            var same = Render(Card(ChordExpressionType.Random, resolved.Value, 4),
                              prog, TimeSignature.FourFour, 8);
            Assert.That(rnd.notes, Is.EqualTo(same.notes));
            Assert.That(rnd.readback.resolvedFigures, Is.EqualTo(same.readback.resolvedFigures));
            Assert.That(same.readback.articulationScheduleFromRandom, Is.False);
        }

        private static List<ChordExpressionType> RenderBassFigures(
            ArticulationSchedule schedule, ChordProgressionData prog, int partMeasures)
        {
            var bass = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
            bass.name = $"Bass_{schedule}";
            bass.chordExpression = ChordExpressionType.Random;
            bass.arpeggioRate = ArpeggioRate.Eighth;
            bass.randomRerollChance = 0.25f;
            bass.articulationSchedule = schedule;
            bass.articulationPhraseBars = 4;

            var settings = Dbg1Fixtures.Settings();
            var composer = new BassTrackComposer(settings);
            var part = Dbg1Fixtures.Part(
                Dbg1Fixtures.Track(TrackRole.Bassline, Dbg1Fixtures.Instrument(), pattern: prog, style: bass));
            part.TimeSignature = TimeSignature.FourFour;
            part.Measures = partMeasures;

            ResolvedTrackChoice readback = null;
            var ctx = new MidiGenerator.GenContext
            {
                Settings = settings,
                rng = new System.Random(Seed),
                trackSeed = Seed,
                ReportResolved = r => readback = r,
            };
            composer.Compose(part, part.Tracks[0], Bpm, Channel, ctx);
            Assert.That(readback, Is.Not.Null);
            return readback.resolvedFigures;
        }

        [Test]
        public void Bass_HoldThenTurn_TwoBarChords_TurnsOnTheSameBarsAsTheBacking()
        {
            var figs = RenderBassFigures(ArticulationSchedule.HoldThenTurn, LongChordsProg(4, 2), 8);
            Assert.That(figs, Has.Count.EqualTo(6), "4 events + 2 turn segments");
            var a = figs[0];
            var b = figs[2];
            Assert.That(b, Is.Not.EqualTo(a));
            Assert.That(figs, Is.EqualTo(new List<ChordExpressionType> { a, a, b, a, a, b }));
        }

        // MGP-ARTIC-SCHED-4 (D-SCHED-WALK=B, F-SCHED-2): an ImprovisedWalk
        // bass turns inside a 2-bar chord too. Pool {ArpeggioUp, Block}: the
        // Block bar has exactly one onset, the walked bar several.
        [Test]
        public void Bass_ImprovisedWalk_HoldThenTurn_TwoBarChords_WalkTurnsOnTheTurnBar()
        {
            var bass = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
            bass.name = "Bass_WalkTurn";
            bass.chordExpression = ChordExpressionType.Random;
            bass.arpeggioRate = ArpeggioRate.Eighth;
            bass.arpeggioToneMode = BasslineCardConfigSO.BassArpeggioToneMode.ImprovisedWalk;
            bass.articulationSchedule = ArticulationSchedule.HoldThenTurn;
            bass.articulationPhraseBars = 4;
            bass.randomFigureWeights = new List<ChordExpressionWeight>
            {
                new ChordExpressionWeight { figure = ChordExpressionType.ArpeggioUp, weight = 1f },
                new ChordExpressionWeight { figure = ChordExpressionType.Block, weight = 1f },
            };

            var settings = Dbg1Fixtures.Settings();
            var composer = new BassTrackComposer(settings);
            var part = Dbg1Fixtures.Part(
                Dbg1Fixtures.Track(TrackRole.Bassline, Dbg1Fixtures.Instrument(),
                                   pattern: LongChordsProg(4, 2), style: bass));
            part.TimeSignature = TimeSignature.FourFour;
            part.Measures = 8;

            ResolvedTrackChoice readback = null;
            var ctx = new MidiGenerator.GenContext
            {
                Settings = settings,
                rng = new System.Random(Seed),
                trackSeed = Seed,
                ReportResolved = r => readback = r,
            };
            var file = composer.Compose(part, part.Tracks[0], Bpm, Channel, ctx);
            var figs = readback.resolvedFigures;
            Assert.That(figs, Has.Count.EqualTo(6));
            var a = figs[0];
            var b = figs[2];
            Assume.That(b, Is.Not.EqualTo(a), "plan drew two different figures");

            long bar = 4L * ((TicksPerQuarterNoteTimeDivision)file.TimeDivision).TicksPerQuarterNote;
            var onsets = file.GetNotes().Select(n => (long)n.Time).Distinct().ToList();
            int InBar(int i) => onsets.Count(t => t >= i * bar && t < (i + 1) * bar);

            foreach (int held in new[] { 2, 6 })   // A bar inside the 2nd / 4th chord
                Assert.That(InBar(held), a == ChordExpressionType.Block ? Is.EqualTo(1) : Is.GreaterThan(1), $"bar {held} plays {a}");
            foreach (int turn in new[] { 3, 7 })   // the turn bar, mid-chord
                Assert.That(InBar(turn), b == ChordExpressionType.Block ? Is.EqualTo(1) : Is.GreaterThan(1), $"bar {turn} plays {b}");
        }

        [Test]
        public void Bass_PerEvent_OneFigurePerEvent()
        {
            var figs = RenderBassFigures(ArticulationSchedule.PerEvent, LongChordsProg(4, 2), 8);
            Assert.That(figs, Has.Count.EqualTo(4));
        }
    }
}
#endif
