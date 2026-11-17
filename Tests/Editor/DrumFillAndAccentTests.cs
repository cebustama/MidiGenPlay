#if UNITY_EDITOR
// MGP-DRUM-FILL-1 + MGP-DRUM-ACCENT-1 — fills, accent contrast and published
// accents on the rhythm grid path.
//
// Pins: fill placement (fillEveryNMeasures / lastMeasuresAsFill), the
// replacement rule (a fill takes over from the beat of its first hit), the
// library-vs-procedural weighted pick and its filters (meter, triplet grid),
// crash after fill (replaces the time-keeper, stays inside the part),
// determinism by seed, the accent-contrast math, AccentDeriver, the role-keyed
// accent channel and — the BC gate — that a card with everything off renders
// byte-identically to no card at all.
//
// See runtime/SSoT_Composer_Rhythm_Track.md (fills and accents section).

using Melanchall.DryWetMidi.Standards;
using MidiGenPlay;
using MidiGenPlay.Composition;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TimeSignature = MidiGenPlay.MusicTheory.MusicTheory.TimeSignature;

namespace MidiGenPlay.Tests.Editor
{
    public class DrumFillAndAccentTests
    {
        // ------------------------------------------------------------------
        // Fixtures
        // ------------------------------------------------------------------

        /// <summary>4/4 groove, 1 measure: kick on 1 and 3, snare on 2 and 4
        /// (vel 110), closed hat on every 8th (vel 70). spb = subdivisions.</summary>
        private static DrumPatternData Groove(int subdivisions = 4)
        {
            var d = ScriptableObject.CreateInstance<DrumPatternData>();
            d.name = "Groove";
            d.TimeSignature = TimeSignature.FourFour;
            d.beatsPerMeasure = 4;
            d.subdivisions = subdivisions;
            d.Measures = 1;
            d.lanes = new List<DrumPatternData.Lane>();
            int total = 4 * subdivisions;

            DrumPatternData.Lane L(GeneralMidiPercussion inst, int vel, System.Func<int, bool> on)
            {
                var lane = new DrumPatternData.Lane
                {
                    instrument = inst, defaultVelocity = vel,
                    steps = new List<DrumPatternData.StepState>(),
                };
                for (int s = 0; s < total; s++)
                    lane.steps.Add(on(s) ? DrumPatternData.StepState.On() : DrumPatternData.StepState.Off);
                return lane;
            }

            int spb = subdivisions;
            d.lanes.Add(L(GeneralMidiPercussion.AcousticBassDrum, 110, s => s % (2 * spb) == 0));
            d.lanes.Add(L(GeneralMidiPercussion.AcousticSnare, 110, s => s % (2 * spb) == spb));
            d.lanes.Add(L(GeneralMidiPercussion.ClosedHiHat, 70,
                s => spb >= 2 ? s % (spb / 2 == 0 ? 1 : spb / 2) == 0 : true));
            return d;
        }

        /// <summary>A 1-measure 4/4 library fill whose first hit is on beat 3
        /// (step 8 at 4 steps/beat): floor tom on steps 8..15.</summary>
        private static DrumPatternData LibFill(string name = "LibFill", int beats = 4, int subdivisions = 4)
        {
            var d = ScriptableObject.CreateInstance<DrumPatternData>();
            d.name = name;
            d.beatsPerMeasure = beats;
            d.subdivisions = subdivisions;
            d.Measures = 1;
            int total = beats * subdivisions;
            var lane = new DrumPatternData.Lane
            {
                instrument = GeneralMidiPercussion.HighFloorTom, defaultVelocity = 100,
                steps = new List<DrumPatternData.StepState>(),
            };
            for (int s = 0; s < total; s++)
                lane.steps.Add(s >= total / 2 ? DrumPatternData.StepState.On() : DrumPatternData.StepState.Off);
            d.lanes = new List<DrumPatternData.Lane> { lane };
            return d;
        }

        private static DrumFillPlanner.Settings S(
            int everyN = 0, int last = 0, float procW = 1f, bool crash = true,
            float contrast = 0f, int seed = 1,
            params (DrumPatternData, float)[] lib)
        {
            var s = new DrumFillPlanner.Settings
            {
                fillEveryNMeasures = everyN, lastMeasuresAsFill = last,
                proceduralFillWeight = procW, crashAfterFill = crash,
                accentContrast = contrast, fillSeed = seed,
            };
            s.library.AddRange(lib);
            return s;
        }

        private static List<DrumFillPlanner.Hit> Build(
            DrumPatternData groove, int partMeasures, DrumFillPlanner.Settings s,
            out List<DrumFillPlanner.FillChoice> choices)
            => DrumFillPlanner.BuildSurface(groove, 4, 4, partMeasures, s, out choices);

        // ------------------------------------------------------------------
        // Placement
        // ------------------------------------------------------------------

        [Test]
        public void FillMeasures_EveryNAndLast()
        {
            Assert.That(DrumFillPlanner.FillMeasures(8, 4, 0), Is.EqualTo(new[] { 3, 7 }));
            Assert.That(DrumFillPlanner.FillMeasures(8, 0, 1), Is.EqualTo(new[] { 7 }));
            Assert.That(DrumFillPlanner.FillMeasures(8, 4, 1), Is.EqualTo(new[] { 3, 7 }));
            Assert.That(DrumFillPlanner.FillMeasures(8, 0, 3), Is.EqualTo(new[] { 7 }),
                "v1: lastMeasuresAsFill > 1 behaves as 1");
            Assert.That(DrumFillPlanner.FillMeasures(8, 0, 0), Is.Empty);
        }

        [Test]
        public void Inactive_WhenEverythingIsOff()
        {
            Assert.That(DrumFillPlanner.IsActive(S()), Is.False);
            Assert.That(DrumFillPlanner.IsActive(null), Is.False);
            Assert.That(DrumFillPlanner.IsActive(S(last: 1)), Is.True);
            Assert.That(DrumFillPlanner.IsActive(S(contrast: 0.5f)), Is.True);
        }

        // ------------------------------------------------------------------
        // Replacement rule
        // ------------------------------------------------------------------

        [Test]
        public void ProceduralFill_ReplacesTheGrooveFromItsStartBeat()
        {
            var hits = Build(Groove(), 2, S(last: 1, crash: false), out var choices);

            Assert.That(choices.Count, Is.EqualTo(1));
            var c = choices[0];
            Assert.That(c.measure, Is.EqualTo(1));
            Assert.That(c.procedural, Is.True);
            Assert.That(c.startBeat, Is.EqualTo(2), "4/4: the fill covers the last 2 beats");

            // No groove hat inside the fill region (beats 6..8 of the part).
            Assert.That(hits.Any(h => h.instrument == GeneralMidiPercussion.ClosedHiHat &&
                                      h.Beat >= 6.0 - 1e-9 && h.Beat < 8.0), Is.False);
            // Groove intact before it (hats at beat 4.0 and 5.5 survive).
            Assert.That(hits.Any(h => h.instrument == GeneralMidiPercussion.ClosedHiHat &&
                                      System.Math.Abs(h.Beat - 5.5) < 1e-9), Is.True);
            // The fill sounds there, starting with a kick.
            Assert.That(hits.Any(h => h.instrument == GeneralMidiPercussion.AcousticBassDrum &&
                                      System.Math.Abs(h.Beat - 6.0) < 1e-9), Is.True);
        }

        [Test]
        public void LibraryFill_TakesOverFromItsFirstHit()
        {
            var lib = LibFill();
            var hits = Build(Groove(), 1, S(last: 1, procW: 0f, crash: false, lib: (lib, 1f)), out var choices);

            Assert.That(choices.Single().procedural, Is.False);
            Assert.That(choices.Single().libraryName, Is.EqualTo("LibFill"));
            Assert.That(choices.Single().startBeat, Is.EqualTo(2));
            Assert.That(hits.Count(h => h.instrument == GeneralMidiPercussion.HighFloorTom), Is.EqualTo(8));
            Assert.That(hits.Any(h => h.instrument == GeneralMidiPercussion.AcousticSnare &&
                                      System.Math.Abs(h.Beat - 3.0) < 1e-9), Is.False,
                "the groove's beat-4 snare is replaced by the fill");
        }

        [Test]
        public void NoEligibleFill_AndProceduralWeightZero_MeansNoFill()
        {
            Build(Groove(), 2, S(last: 1, procW: 0f), out var choices);
            Assert.That(choices, Is.Empty);
        }

        [Test]
        public void LibraryFill_WrongMeterOrGridFamily_IsNotEligible()
        {
            var threeFour = LibFill("ThreeFour", beats: 3);
            var triplet = LibFill("Triplet", beats: 4, subdivisions: 3);
            for (int seed = 0; seed < 20; seed++)
            {
                Build(Groove(4), 4, S(everyN: 1, seed: seed, lib: new[] { (threeFour, 5f), (triplet, 5f) }),
                    out var choices);
                Assert.That(choices.All(c => c.procedural), Is.True);
            }
        }

        // ------------------------------------------------------------------
        // Crash after fill
        // ------------------------------------------------------------------

        [Test]
        public void CrashAfterFill_OnNextDownbeat_InsideThePartOnly()
        {
            var hits = Build(Groove(), 2, S(everyN: 1), out var choices);
            Assert.That(choices.Count, Is.EqualTo(2));

            var crashes = hits.Where(h => h.instrument == GeneralMidiPercussion.CrashCymbal1).ToList();
            Assert.That(crashes.Select(h => h.Beat), Is.EqualTo(new[] { 4.0 }),
                "crash after measure 1's fill; none after the last (next part's downbeat)");
            Assert.That(hits.Any(h => h.instrument == GeneralMidiPercussion.ClosedHiHat &&
                                      System.Math.Abs(h.Beat - 4.0) < 1e-9), Is.False,
                "the crash replaces the hat on that downbeat");
            Assert.That(hits.Count(h => h.instrument == GeneralMidiPercussion.AcousticBassDrum &&
                                        System.Math.Abs(h.Beat - 4.0) < 1e-9), Is.EqualTo(1),
                "the groove already has a kick there: not doubled");
        }

        // ------------------------------------------------------------------
        // Procedural rules
        // ------------------------------------------------------------------

        [Test]
        public void ProceduralFill_LengthAndResolution()
        {
            // 4/4, 16th groove → 2 beats of 16ths (variant 0: 8 snares).
            var h = DrumFillPlanner.ProceduralFill(0, 4, 4, 4, 0, out int sb);
            Assert.That(sb, Is.EqualTo(2));
            Assert.That(h.Count(x => x.instrument == GeneralMidiPercussion.AcousticSnare), Is.EqualTo(8));

            // 4/4, triplet groove → triplets.
            h = DrumFillPlanner.ProceduralFill(0, 4, 4, 3, 0, out _);
            Assert.That(h.All(x => x.stepsPerBeat == 3), Is.True);

            // 6/8 → last 3 eighths, in 16ths.
            h = DrumFillPlanner.ProceduralFill(0, 6, 8, 1, 0, out sb);
            Assert.That(sb, Is.EqualTo(3));
            Assert.That(h.Count(x => x.instrument == GeneralMidiPercussion.AcousticSnare), Is.EqualTo(6));

            // 3/4 → last beat.
            DrumFillPlanner.ProceduralFill(0, 3, 4, 4, 0, out sb);
            Assert.That(sb, Is.EqualTo(2));
        }

        [Test]
        public void ProceduralFill_Descent_OneDrumPerBeat()
        {
            var h = DrumFillPlanner.ProceduralFill(0, 4, 4, 4, 1, out _)
                .Where(x => x.instrument != GeneralMidiPercussion.AcousticBassDrum).ToList();
            Assert.That(h.Take(4).All(x => x.instrument == GeneralMidiPercussion.AcousticSnare), Is.True);
            Assert.That(h.Skip(4).All(x => x.instrument == GeneralMidiPercussion.HighFloorTom), Is.True);
        }

        [Test]
        public void ProceduralFill_Cut_IsOneAccentThenSilence()
        {
            var h = DrumFillPlanner.ProceduralFill(0, 4, 4, 4, 3, out _);
            Assert.That(h.Count, Is.EqualTo(2));
            Assert.That(h.All(x => System.Math.Abs(x.Beat - 2.0) < 1e-9 && x.velocity == 120), Is.True);
        }

        // ------------------------------------------------------------------
        // Determinism
        // ------------------------------------------------------------------

        [Test]
        public void SameSeed_SameSurface_DifferentSeeds_Vary()
        {
            string Key(List<DrumFillPlanner.FillChoice> cs) =>
                string.Join(",", cs.Select(c => c.procedural ? $"p{c.proceduralVariant}" : c.libraryName));

            var lib = LibFill();
            Build(Groove(), 8, S(everyN: 1, seed: 42, lib: (lib, 1f)), out var a);
            Build(Groove(), 8, S(everyN: 1, seed: 42, lib: (lib, 1f)), out var b);
            Assert.That(Key(a), Is.EqualTo(Key(b)));

            var keys = new HashSet<string>();
            for (int seed = 0; seed < 10; seed++)
            {
                Build(Groove(), 8, S(everyN: 1, seed: seed, lib: (lib, 1f)), out var c);
                keys.Add(Key(c));
            }
            Assert.That(keys.Count, Is.GreaterThan(1));
        }

        // ------------------------------------------------------------------
        // Accent contrast
        // ------------------------------------------------------------------

        [Test]
        public void ApplyContrast_WidensAroundThePivot()
        {
            Assert.That(DrumFillPlanner.ApplyContrast(100, 80, 0f), Is.EqualTo(100));
            Assert.That(DrumFillPlanner.ApplyContrast(100, 80, 1f), Is.EqualTo(120));
            Assert.That(DrumFillPlanner.ApplyContrast(60, 80, 1f), Is.EqualTo(40));
            Assert.That(DrumFillPlanner.ApplyContrast(120, 80, 1f), Is.EqualTo(127), "clamped");
            Assert.That(DrumFillPlanner.ApplyContrast(10, 80, 1f), Is.EqualTo(1), "clamped");
        }

        [Test]
        public void ContrastOnly_KeepsTimingAndWidensVelocities()
        {
            var hits = Build(Groove(), 1, S(contrast: 1f), out var choices);
            Assert.That(choices, Is.Empty);
            // groove velocities: 4×110 (kick/snare) and 8×70 (hats) → median 70.
            Assert.That(hits.Where(h => h.instrument == GeneralMidiPercussion.AcousticSnare)
                .All(h => h.velocity == 127), Is.True); // 70 + 40·2 = 150 → 127
            Assert.That(hits.Where(h => h.instrument == GeneralMidiPercussion.ClosedHiHat)
                .All(h => h.velocity == 70), Is.True);
        }

        // ------------------------------------------------------------------
        // AccentDeriver
        // ------------------------------------------------------------------

        [Test]
        public void Accents_MaxPerInstant_SquaredVelocity_Sorted()
        {
            var onsets = new List<MidiGenerator.RhythmOnset>
            {
                new MidiGenerator.RhythmOnset { instrument = GeneralMidiPercussion.ClosedHiHat, beat = 1.0, velocity = 127 },
                new MidiGenerator.RhythmOnset { instrument = GeneralMidiPercussion.ClosedHiHat, beat = 0.0, velocity = 127 },
                new MidiGenerator.RhythmOnset { instrument = GeneralMidiPercussion.AcousticBassDrum, beat = 0.0, velocity = 127 },
                new MidiGenerator.RhythmOnset { instrument = GeneralMidiPercussion.AcousticSnare, beat = 1.5, velocity = 50 },
            };
            var acc = AccentDeriver.FromOnsets(onsets);

            Assert.That(acc.Select(a => a.beat), Is.EqualTo(new[] { 0.0, 1.0, 1.5 }));
            Assert.That(acc[0].weight, Is.EqualTo(1.0f).Within(1e-5), "kick at full velocity wins the instant");
            Assert.That(acc[1].weight, Is.EqualTo(0.3f).Within(1e-5), "closed hat alone");
            Assert.That(acc[2].weight, Is.LessThan(acc[1].weight), "a ghost snare stays below a full closed hat");
        }

        [Test]
        public void AccentChannel_IsRoleKeyed_FirstPublisherWins()
        {
            var store = SongOrchestrator.NewAccentStore();
            var set = SongOrchestrator.CreateSetAccentsForPartMusician(store, settings: null);
            var get = SongOrchestrator.CreateGetAccentsForPart(store);
            var part = Dbg1Fixtures.Part();

            var a = new List<MidiGenerator.AccentPoint> { new MidiGenerator.AccentPoint { beat = 0, weight = 1 } };
            var b = new List<MidiGenerator.AccentPoint> { new MidiGenerator.AccentPoint { beat = 1, weight = 1 } };

            set(part, TrackRole.Rhythm, "d1", a);
            set(part, TrackRole.Rhythm, "d2", b);
            set(part, TrackRole.Bassline, "bass", new List<MidiGenerator.AccentPoint>());

            Assert.That(get(part, TrackRole.Rhythm), Is.SameAs(a));
            Assert.That(get(part, TrackRole.Bassline), Is.Null, "empty publication is ignored");
        }

        // ------------------------------------------------------------------
        // Library import (editor, pure part)
        // ------------------------------------------------------------------

        [Test]
        public void LibraryImporter_ParsesSectionsWeightsAndBuildsPatterns()
        {
            const string md =
"# Lib\n\n## 1. Fills\n\n" +
"### `FILL_A`\n\nPaleta: X. Peso 0.6.\n\n**Setup (configure in Grid mode):**\n\n" +
"- Time signature: FourFour\n- Measures: 1\n- Subdivisions: 4\n- Lanes (in this order):\n" +
"  1. BassDrum1 (GM 36) — default velocity 105\n  2. AcousticSnare (GM 38) — default velocity 95\n\n" +
"```\n........x.......\n........ooxxxxXX\n```\n\n" +
"### FILL_NoCode\n\nJust prose.\n\n" +
"## 2. Review\n\n### Not a payload\n\ntext\n";

            var entries = MidiGenPlay.Authoring.DrumPatternLibraryImporter.ParseLibrary(
                md, MidiGenPlay.Authoring.LaneAliasDictionary.TryResolve);

            Assert.That(entries.Count, Is.EqualTo(1));
            var e = entries[0];
            Assert.That(e.name, Is.EqualTo("FILL_A"));
            Assert.That(e.weight, Is.EqualTo(0.6f).Within(1e-5));
            Assert.That(e.Ok, Is.True, string.Join("; ", e.warnings));

            var p = MidiGenPlay.Authoring.DrumPatternLibraryImporter.BuildPattern(e);
            Assert.That(p.beatsPerMeasure, Is.EqualTo(4));
            Assert.That(p.subdivisions, Is.EqualTo(4));
            Assert.That(p.lanes.Count, Is.EqualTo(2));
            Assert.That(p.lanes[1].steps.Count(s => s.active), Is.EqualTo(8));
            Assert.That(p.lanes[1].steps[15].velocity, Is.EqualTo(120), "X = accent tier");
        }

        // ------------------------------------------------------------------
        // Compose level
        // ------------------------------------------------------------------

        private static (ulong hash, List<MidiGenerator.RhythmOnset> onsets, List<MidiGenerator.AccentPoint> accents)
            Compose(RhythmCardConfigSO card, int measures = 2, DrumSoloRequest solo = null)
        {
            var settings = Dbg1Fixtures.Settings();
            var composer = new RhythmTrackComposer(settings);
            var part = Dbg1Fixtures.Part();
            part.Measures = measures;

            List<MidiGenerator.RhythmOnset> onsets = null;
            List<MidiGenerator.AccentPoint> accents = null;
            var ctx = new MidiGenerator.GenContext
            {
                Settings = settings,
                rng = new System.Random(7),
                trackSeed = 1234,
                SetRhythmOnsetsForPartMusician = (p, m, o) => onsets = o,
                SetAccentsForPartMusician = (p, r, m, a) => { Assert.That(r, Is.EqualTo(TrackRole.Rhythm)); accents = a; },
            };
            var cfg = new SongConfig.PartConfig.TrackConfig
            {
                Role = TrackRole.Rhythm,
                MusicianId = "drummer",
                PercussionInstrument = Dbg1Fixtures.Kit(),
                Parameters = new TrackParameters { Pattern = Groove(), Style = card, DrumSolo = solo },
            };
            var file = composer.Compose(part, cfg, bpm: 120, channel: 9, ctx);
            return (Dbg1Fixtures.Fnv(file), onsets, accents);
        }

        [Test]
        public void Compose_EverythingOff_IsByteIdenticalToNoCard()
        {
            var card = ScriptableObject.CreateInstance<RhythmCardConfigSO>(); // defaults: off
            var withCard = Compose(card);
            var noCard = Compose(null);

            Assert.That(withCard.hash, Is.EqualTo(noCard.hash));
            Assert.That(withCard.onsets.Select(o => (o.beat, o.instrument, o.velocity)),
                Is.EqualTo(noCard.onsets.Select(o => (o.beat, o.instrument, o.velocity))));
        }

        [Test]
        public void Compose_WithFill_ChangesTheRender_AndPublishesIt()
        {
            var off = Compose(null);

            var card = ScriptableObject.CreateInstance<RhythmCardConfigSO>();
            card.lastMeasuresAsFill = 1;
            var on = Compose(card);

            Assert.That(on.hash, Is.Not.EqualTo(off.hash));
            Assert.That(on.onsets.Any(o => o.beat >= 6.0 - 1e-9 &&
                (o.instrument == GeneralMidiPercussion.AcousticSnare ||
                 o.instrument == GeneralMidiPercussion.HighTom ||
                 o.instrument == GeneralMidiPercussion.LowMidTom ||
                 o.instrument == GeneralMidiPercussion.HighFloorTom)), Is.True);
            Assert.That(on.accents, Is.Not.Null.And.Not.Empty);
            Assert.That(on.accents.Max(a => a.beat), Is.LessThan(8.0), "truncated to the part");

            // Same seed, same render.
            Assert.That(Compose(card).hash, Is.EqualTo(on.hash));
        }

        // ------------------------------------------------------------------
        // BATERÍA-SOLO-1 — drum solo
        // ------------------------------------------------------------------

        private static DrumFillPlanner.Settings Solo(DrumSoloShape shape, int seed = 1, int variant = -1)
        {
            var s = S(seed: seed);
            s.solo = new DrumSoloRequest { shape = shape, variant = variant };
            s.accentContrast = 0f; // isolate timing from velocity math
            return s;
        }

        private static bool IsHat(DrumFillPlanner.Hit h) => h.instrument == GeneralMidiPercussion.ClosedHiHat;

        [Test]
        public void Solo_FromCard_NullRequest_IsTheLegacySettings()
        {
            var card = ScriptableObject.CreateInstance<RhythmCardConfigSO>();
            card.fillEveryNMeasures = 2; card.accentContrast = 0.3f;
            var a = DrumFillPlanner.FromCard(card, 99);
            var b = DrumFillPlanner.FromCard(card, 99, null);
            Assert.That(b.solo, Is.Null);
            Assert.That((b.fillEveryNMeasures, b.accentContrast, b.fillSeed, b.crashAfterFill),
                Is.EqualTo((a.fillEveryNMeasures, a.accentContrast, a.fillSeed, a.crashAfterFill)));
            Assert.That(DrumFillPlanner.FromCard(null, 99, null), Is.Null);
        }

        [Test]
        public void Solo_FromCard_RaisesContrast_AndWorksWithoutCard()
        {
            var req = new DrumSoloRequest();
            var card = ScriptableObject.CreateInstance<RhythmCardConfigSO>(); // contrast 0, fills off
            var s = DrumFillPlanner.FromCard(card, 5, req);
            Assert.That(s.accentContrast, Is.EqualTo(0.6f).Within(1e-6));
            Assert.That(DrumFillPlanner.IsActive(s), Is.True);
            var noCard = DrumFillPlanner.FromCard(null, 5, req);
            Assert.That(noCard, Is.Not.Null);
            Assert.That(noCard.fillSeed, Is.EqualTo(s.fillSeed));
        }

        [Test]
        public void Solo_Chained_EveryMeasureIsSolo_LastIsTheCadence()
        {
            var hits = Build(Groove(), 4, Solo(DrumSoloShape.ChainedFills), out var choices);
            Assert.That(choices.Select(c => c.measure), Is.EqualTo(new[] { 0, 1, 2, 3 }));
            Assert.That(choices.All(c => c.solo && c.startBeat == 0), Is.True);
            Assert.That(choices.Last().cadence, Is.True);
            Assert.That(hits.Any(IsHat), Is.False, "no groove left");

            // Cadence: one hit with crash on the last beat, then silence.
            double last = 15.0;
            Assert.That(hits.Max(h => h.Beat), Is.EqualTo(last).Within(1e-9));
            var final = hits.Where(h => System.Math.Abs(h.Beat - last) < 1e-9).Select(h => h.instrument).ToList();
            Assert.That(final, Does.Contain(GeneralMidiPercussion.CrashCymbal1));
            Assert.That(final, Does.Contain(GeneralMidiPercussion.AcousticBassDrum));
            Assert.That(final, Does.Contain(GeneralMidiPercussion.AcousticSnare));
        }

        [Test]
        public void Solo_Trading_AlternatesGrooveAndFill()
        {
            var hits = Build(Groove(), 4, Solo(DrumSoloShape.Trading), out var choices);
            Assert.That(choices.Select(c => c.measure), Is.EqualTo(new[] { 1, 3 }));
            Assert.That(hits.Any(h => IsHat(h) && h.Beat < 4), Is.True, "m1 grooves");
            Assert.That(hits.Any(h => IsHat(h) && h.Beat >= 4 && h.Beat < 8), Is.False, "m2 trades");
            Assert.That(hits.Any(h => IsHat(h) && h.Beat >= 8 && h.Beat < 12), Is.True, "m3 grooves");
        }

        [Test]
        public void Solo_GrooveAndFills_LongFillsStartEarly()
        {
            var hits = Build(Groove(), 4, Solo(DrumSoloShape.GrooveAndFills), out var choices);
            Assert.That(choices.Select(c => c.measure), Is.EqualTo(new[] { 0, 1, 2, 3 }));
            foreach (var c in choices.Where(c => !c.cadence))
                Assert.That(c.startBeat, Is.EqualTo(1).Or.EqualTo(2));
            Assert.That(choices.Last().startBeat, Is.EqualTo(2));
            Assert.That(hits.Any(h => IsHat(h) && h.Beat >= 0.5 && h.Beat < 1), Is.True, "groove before the fill");
        }

        [Test]
        public void Solo_EntranceCrash_OnTheFirstDownbeat()
        {
            var hits = Build(Groove(), 2, Solo(DrumSoloShape.Trading), out _);
            Assert.That(hits.Any(h => h.instrument == GeneralMidiPercussion.CrashCymbal1 && h.Beat == 0), Is.True);
            Assert.That(hits.Any(h => IsHat(h) && h.Beat == 0), Is.False, "the crash replaces the time-keeper");
        }

        [Test]
        public void Solo_EveryVariant_StaysInsideThePart_WithValidVelocities()
        {
            for (int v = 0; v < DrumFillPlanner.SoloVariantCount; v++)
            foreach (int sub in new[] { 2, 3, 4 })
            {
                var hits = Build(Groove(sub), 4, Solo(DrumSoloShape.ChainedFills, variant: v), out var choices);
                Assert.That(choices.All(c => c.soloVariant == v), Is.True);
                Assert.That(hits.All(h => h.Beat >= 0 && h.Beat < 16 - 1e-9), Is.True, $"V{v} sub{sub}");
                Assert.That(hits.All(h => h.velocity >= 1 && h.velocity <= 127), Is.True);
                Assert.That(hits.Count(h => h.Beat >= 4 && h.Beat < 8), Is.GreaterThan(4), $"V{v} plays m2");
            }
        }

        [Test]
        public void Solo_SameSeedSameSolo_SeedsPickDifferentCharacters()
        {
            string Sig(int seed) => string.Join(",", Build(Groove(), 4, Solo(DrumSoloShape.ChainedFills, seed), out _)
                .Select(h => $"{(int)h.instrument}@{h.Beat:0.###}:{h.velocity}"));
            Assert.That(Sig(11), Is.EqualTo(Sig(11)));

            var seen = new HashSet<int>();
            for (int seed = 0; seed < 64; seed++)
                seen.Add(DrumFillPlanner.ResolveSoloVariant(new DrumSoloRequest(), seed));
            Assert.That(seen.Count, Is.EqualTo(DrumFillPlanner.SoloVariantCount));
        }

        // 2026-11-17 (Claudio): the shape can be picked by the seed too.
        [Test]
        public void Solo_ShapeFromSeed_SameSeedSameShape_SeedsPickAllThree()
        {
            var seen = new HashSet<DrumSoloShape>();
            for (int seed = 1; seed <= 60; seed++)
            {
                var req = new DrumSoloRequest { shapeFromSeed = true, shape = DrumSoloShape.Trading };
                var a = DrumFillPlanner.ResolveSoloShape(req, seed);
                Assert.That(DrumFillPlanner.ResolveSoloShape(req, seed), Is.EqualTo(a), $"seed {seed}");
                seen.Add(a);

                var s = Solo(DrumSoloShape.Trading, seed: seed);
                s.solo.shapeFromSeed = true;
                Build(Groove(), 4, s, out var choices);
                Assert.That(choices.All(c => c.soloShape == DrumFillPlanner.ResolveSoloShape(s.solo, s.fillSeed)), Is.True);
            }
            Assert.That(seen.Count, Is.EqualTo(3), "60 seeds reach the three shapes");

            var fixedReq = new DrumSoloRequest { shape = DrumSoloShape.Trading };
            Assert.That(DrumFillPlanner.ResolveSoloShape(fixedReq, 7), Is.EqualTo(DrumSoloShape.Trading));
        }

        // D-SOLO-BPM (2026-11-17): above the threshold the solo halves its grid.
        [Test]
        public void Solo_HalfTime_HalvesSixteenthsAndSextuplets_KeepsEighths()
        {
            Assert.That(DrumFillPlanner.HalfTimeResolution(4, true), Is.EqualTo(2));
            Assert.That(DrumFillPlanner.HalfTimeResolution(6, true), Is.EqualTo(3));
            Assert.That(DrumFillPlanner.HalfTimeResolution(3, true), Is.EqualTo(3));
            Assert.That(DrumFillPlanner.HalfTimeResolution(2, true), Is.EqualTo(2));
            Assert.That(DrumFillPlanner.HalfTimeResolution(4, false), Is.EqualTo(4));
        }

        [Test]
        public void Solo_HalfTime_EveryCharacter_PlaysAtMostEighthTriplets_SameEnding()
        {
            for (int v = 0; v < DrumFillPlanner.SoloVariantCount; v++)
            {
                var slow = Solo(DrumSoloShape.ChainedFills, seed: 3, variant: v);
                var fast = Solo(DrumSoloShape.ChainedFills, seed: 3, variant: v);
                fast.soloHalfTime = true;

                var a = Build(Groove(), 4, slow, out _);
                var b = Build(Groove(), 4, fast, out var choices);

                Assert.That(b.Max(h => h.stepsPerBeat), Is.LessThanOrEqualTo(4), $"V{v}: cadence grid at most 2×2");
                // Beat 0 also carries the entrance crash on the groove's grid; skip it.
                Assert.That(b.Where(h => h.Beat > 1e-9 && h.Beat < 12).Max(h => h.stepsPerBeat), Is.LessThanOrEqualTo(3),
                    $"V{v}: solo measures at most 8th triplets");
                Assert.That(b.Count, Is.LessThan(a.Count), $"V{v}: fewer hits than at full resolution");
                Assert.That(b.Max(h => h.Beat), Is.EqualTo(15.0).Within(1e-9), $"V{v}: same final hit");
                Assert.That(choices.Last().cadence, Is.True);
            }
        }

        [Test]
        public void Solo_HalfTime_OffByDefault_InTheSettings()
        {
            Assert.That(Solo(DrumSoloShape.ChainedFills).soloHalfTime, Is.False);
            Assert.That(new DrumSoloRequest().halfTimeAboveBpm, Is.EqualTo(150));
        }

        [Test]
        public void Solo_SixEight_EndsOnTheLastEighth()
        {
            var hits = DrumFillPlanner.BuildSurface(Groove(), 6, 8, 2, Solo(DrumSoloShape.ChainedFills), out var choices);
            Assert.That(choices.Last().cadence, Is.True);
            Assert.That(hits.Max(h => h.Beat), Is.EqualTo(11.0).Within(1e-9));
        }

        [Test]
        public void Compose_Solo_ChangesTheRender_SameSeedSameBytes()
        {
            var off = Compose(null, measures: 4);
            var req = new DrumSoloRequest { shape = DrumSoloShape.ChainedFills };
            var on = Compose(null, measures: 4, solo: req);
            Assert.That(on.hash, Is.Not.EqualTo(off.hash));
            Assert.That(Compose(null, measures: 4, solo: req).hash, Is.EqualTo(on.hash));
            Assert.That(on.accents.Any(a => a.isFill), Is.True);
        }
    }
}
#endif
