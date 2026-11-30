using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Standards;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>BATERÍA-SOLO-1 (D2): the three solo forms, chosen by ear.</summary>
    public enum DrumSoloShape
    {
        /// <summary>A: groove, with a long fill closing every measure.</summary>
        GrooveAndFills = 0,
        /// <summary>B: chained full-measure fills, no groove (default).</summary>
        ChainedFills = 1,
        /// <summary>C: trading — groove measure, fill measure, alternating.</summary>
        Trading = 2,
    }

    /// <summary>
    /// BATERÍA-SOLO-1 (D1=A): render-scoped request to play a rhythm track as a
    /// drum solo. Lives on <see cref="TrackParameters.DrumSolo"/> (null = off,
    /// byte-identical). Grid path only. Same seed → same solo (pure hashes of
    /// the fill seed; ctx.rng untouched).
    /// </summary>
    public sealed class DrumSoloRequest
    {
        public DrumSoloShape shape = DrumSoloShape.ChainedFills;
        /// <summary>(2026-11-17, Claudio) true = the shape is picked by hash of the fill
        /// seed (same seed, same shape) and <see cref="shape"/> is ignored.</summary>
        public bool shapeFromSeed;
        /// <summary>-1 = picked by hash of the fill seed; else 0..SoloVariantCount-1.</summary>
        public int variant = -1;
        /// <summary>The solo's accent contrast is max(card, this).</summary>
        public float minAccentContrast = 0.6f;
        /// <summary>Crash + kick on the first downbeat of the part.</summary>
        public bool entranceCrash = true;
        /// <summary>The last measure is a crescendo ending in one hit with crash, then silence.</summary>
        public bool cadence = true;
        /// <summary>D-SOLO-BPM (2026-11-17): above this tempo the solo plays at half
        /// resolution (16ths → 8ths, sextuplets → 8th triplets, cadence roll too).
        /// 0 = never. The composer compares it with the part's BPM.</summary>
        public int halfTimeAboveBpm = 150;

        public override string ToString()
            => $"shape={(shapeFromSeed ? "hash" : shape.ToString())} variant={(variant < 0 ? "hash" : variant.ToString())} " +
               $"minContrast={minAccentContrast:0.##} entrance={entranceCrash} cadence={cadence} " +
               $"halfTimeAbove={halfTimeAboveBpm}";
    }

    /// <summary>
    /// MGP-DRUM-FILL-1 + MGP-DRUM-ACCENT-1 — the drum "variation surface".
    /// Pure, Unity-API-light (Mathf only), RNG-free: every choice is a pure hash
    /// of (fill seed, measure), so the same seed gives the same fills and no
    /// stream is consumed (ctx.rng untouched; D6).
    ///
    /// Given the TS-normalized groove, the Part meter and the card settings, it
    /// returns the full list of hits the grid path will emit, in emission order:
    ///   1. groove hits in ComposeFromGrid order (repeat, lane, step), minus the
    ///      ones inside a fill region;
    ///   2. fill hits, measure by measure;
    ///   3. crash (+ kick if the groove has none there) on the downbeat after
    ///      each fill, when that downbeat is inside the part;
    ///   4. accent contrast applied to every velocity.
    ///
    /// When <see cref="IsActive"/> is false the composer does NOT call this and
    /// keeps the legacy ComposeFromGrid path, so fills-off is byte-identical.
    /// </summary>
    public static class DrumFillPlanner
    {
        /// <summary>
        /// One emitted hit. Time is kept as an integer step over its own
        /// resolution so beats are computed exactly as ComposeFromGrid does
        /// (<c>(double)absStep / stepsPerBeat</c>), and the note length is one
        /// step of that resolution.
        /// </summary>
        public struct Hit
        {
            public GeneralMidiPercussion instrument;
            public int absStep;
            public int stepsPerBeat;
            public int velocity;
            public double Beat => (double)absStep / stepsPerBeat;
        }

        /// <summary>What was placed in a fill measure (logs and tests).</summary>
        public struct FillChoice
        {
            public int measure;          // 0-based, part coordinates
            public int startBeat;        // beat within the measure where the fill takes over
            public bool procedural;
            public int proceduralVariant; // -1 for library fills
            public string libraryName;   // null for procedural
            // BATERÍA-SOLO-1 (append-only)
            public bool solo;            // planned by the solo planner
            public bool cadence;         // the solo's closing measure
            public int soloVariant;      // meaningful only when solo
            public DrumSoloShape soloShape; // meaningful only when solo (resolved)
        }

        public sealed class Settings
        {
            public int fillEveryNMeasures;
            public int lastMeasuresAsFill;
            public List<(DrumPatternData pattern, float weight)> library =
                new List<(DrumPatternData, float)>();
            public float proceduralFillWeight = 1f;
            public bool crashAfterFill = true;
            public float accentContrast;
            public int fillSeed;
            /// <summary>BATERÍA-SOLO-1: null = normal fills.</summary>
            public DrumSoloRequest solo;
            /// <summary>D-SOLO-BPM: set by the composer when the part's BPM is above
            /// <see cref="DrumSoloRequest.halfTimeAboveBpm"/>.</summary>
            public bool soloHalfTime;
        }

        public const int ProceduralVariantCount = 4;
        public const int CrashVelocity = 110;
        public const int FillVelocityStart = 70;
        public const int FillVelocityEnd = 115;

        // ------------------------------------------------------------------
        // Settings
        // ------------------------------------------------------------------

        public static Settings FromCard(RhythmCardConfigSO card, int trackSeed)
            => FromCard(card, trackSeed, null);

        /// <summary>
        /// BATERÍA-SOLO-1: with a solo request the settings exist even without
        /// a card, and the accent contrast is at least the request's minimum.
        /// With <paramref name="solo"/> null this is exactly the legacy result.
        /// </summary>
        public static Settings FromCard(RhythmCardConfigSO card, int trackSeed, DrumSoloRequest solo)
        {
            if (card == null)
            {
                if (solo == null) return null;
                return new Settings
                {
                    crashAfterFill = true,
                    accentContrast = Mathf.Clamp01(solo.minAccentContrast),
                    fillSeed = SongOrchestrator.ResolveFillSeed(trackSeed),
                    solo = solo,
                };
            }
            var s = new Settings
            {
                fillEveryNMeasures = Mathf.Max(0, card.fillEveryNMeasures),
                lastMeasuresAsFill = Mathf.Max(0, card.lastMeasuresAsFill),
                proceduralFillWeight = Mathf.Max(0f, card.proceduralFillWeight),
                crashAfterFill = card.crashAfterFill,
                accentContrast = Mathf.Clamp01(card.accentContrast),
                fillSeed = SongOrchestrator.ResolveFillSeed(trackSeed),
            };
            if (solo != null)
            {
                s.solo = solo;
                s.crashAfterFill = true;
                s.accentContrast = Mathf.Max(s.accentContrast, Mathf.Clamp01(solo.minAccentContrast));
            }
            if (card.fillPalette != null && card.fillPalette.entries != null)
            {
                foreach (var e in card.fillPalette.entries)
                    if (e != null && e.pattern != null && e.weight > 0f)
                        s.library.Add((e.pattern, e.weight));
            }
            return s;
        }

        public static bool FillsEnabled(Settings s)
            => s != null && (s.solo != null || s.fillEveryNMeasures > 0 || s.lastMeasuresAsFill > 0);

        public static bool IsActive(Settings s)
            => s != null && (FillsEnabled(s) || s.accentContrast > 0f);

        /// <summary>0-based measures (ascending, unique) that close with a fill.</summary>
        public static List<int> FillMeasures(int partMeasures, int everyN, int lastAsFill)
        {
            var set = new SortedSet<int>();
            int pm = Mathf.Max(1, partMeasures);
            if (everyN > 0)
                for (int m = everyN - 1; m < pm; m += everyN) set.Add(m);
            if (lastAsFill > 0) set.Add(pm - 1); // v1: K > 1 behaves as 1
            return set.ToList();
        }

        // ------------------------------------------------------------------
        // Surface
        // ------------------------------------------------------------------

        public static List<Hit> BuildSurface(
            DrumPatternData groove,
            int beatsPerBar,
            int beatUnit,
            int partMeasures,
            Settings s,
            out List<FillChoice> choices)
        {
            choices = new List<FillChoice>();
            var hits = new List<Hit>();
            if (groove == null || s == null) return hits;

            int bpb = Mathf.Max(1, beatsPerBar);
            int spbG = Mathf.Max(1, groove.subdivisions);
            int stepsPerMeasureG = bpb * spbG;
            int pm = Mathf.Max(1, partMeasures);

            int patternMeasures = Mathf.Max(1, groove.Measures);
            int patternTotalSteps = patternMeasures * stepsPerMeasureG;
            int partTotalSteps = pm * stepsPerMeasureG;
            int repeats = Mathf.Max(1, Mathf.CeilToInt((float)partTotalSteps / patternTotalSteps));

            var lanes = groove.SnapshotAsStepVelocities();

            // --- 1. plan fills ---
            var fillHits = new List<Hit>();
            var fillStartBeat = new Dictionary<int, int>(); // measure -> beat
            if (s.solo != null)
            {
                PlanSolo(pm, bpb, beatUnit, spbG, s, choices, fillHits);
                foreach (var c in choices) fillStartBeat[c.measure] = c.startBeat;
            }
            else if (FillsEnabled(s))
            {
                foreach (int m in FillMeasures(pm, s.fillEveryNMeasures, s.lastMeasuresAsFill))
                {
                    if (!TryPlanFill(m, bpb, beatUnit, spbG, s, out var choice, out var mh))
                        continue;
                    choices.Add(choice);
                    fillStartBeat[m] = choice.startBeat;
                    fillHits.AddRange(mh);
                }
            }

            // --- 2. groove hits (ComposeFromGrid order), skipping fill regions ---
            for (int r = 0; r < repeats; r++)
            {
                int stepOffset = r * patternTotalSteps;
                foreach (var lane in lanes)
                {
                    foreach (var (stepIndex, velocity) in lane.steps)
                    {
                        int sAbs = stepOffset + stepIndex;
                        int mm = sAbs / stepsPerMeasureG;
                        if (fillStartBeat.TryGetValue(mm, out int sb) &&
                            sAbs - mm * stepsPerMeasureG >= sb * spbG)
                            continue;

                        hits.Add(new Hit
                        {
                            instrument = lane.instrument,
                            absStep = sAbs,
                            stepsPerBeat = spbG,
                            velocity = velocity,
                        });
                    }
                }
            }

            // --- 3. fill hits ---
            hits.AddRange(fillHits);

            // --- 4. crash (+ kick) after each fill ---
            // BATERÍA-SOLO-1: the solo also crashes on the part's first
            // downbeat (entrance). Without a solo the downbeat list is exactly
            // the legacy one, in the same order.
            if (s.crashAfterFill)
            {
                var crashMeasures = new List<int>();
                if (s.solo != null && s.solo.entranceCrash) crashMeasures.Add(0);
                foreach (var c in choices) crashMeasures.Add(c.measure + 1);

                foreach (int next in crashMeasures)
                {
                    if (next >= pm) continue; // next downbeat belongs to another part
                    int downbeat = next * bpb; // in beats, spb = 1

                    // Music Lab §2: the crash replaces the time-keeper on that
                    // step, and is not doubled if the groove already crashes.
                    hits.RemoveAll(h => IsTimeKeeper(h.instrument) &&
                        System.Math.Abs(h.Beat - downbeat) < 1e-9);
                    bool grooveCrash = hits.Any(h => IsCrash(h.instrument) &&
                        System.Math.Abs(h.Beat - downbeat) < 1e-9);
                    if (!grooveCrash)
                        hits.Add(new Hit
                        {
                            instrument = GeneralMidiPercussion.CrashCymbal1,
                            absStep = downbeat, stepsPerBeat = 1, velocity = CrashVelocity,
                        });

                    bool grooveKick = hits.Any(h => IsKick(h.instrument) &&
                        System.Math.Abs(h.Beat - downbeat) < 1e-9);
                    if (!grooveKick)
                        hits.Add(new Hit
                        {
                            instrument = GeneralMidiPercussion.AcousticBassDrum,
                            absStep = downbeat, stepsPerBeat = 1, velocity = CrashVelocity,
                        });
                }
            }

            // --- 5. accent contrast ---
            if (s.accentContrast > 0f)
            {
                double pivot = MedianVelocity(lanes);
                for (int i = 0; i < hits.Count; i++)
                {
                    var h = hits[i];
                    h.velocity = ApplyContrast(h.velocity, pivot, s.accentContrast);
                    hits[i] = h;
                }
            }

            return hits;
        }

        // ------------------------------------------------------------------
        // Fill choice
        // ------------------------------------------------------------------

        /// <summary>
        /// Uniform [0,1) from a pure hash (no stream). FNV-1a alone is nearly
        /// linear when keys differ only in their last character ("m=3" vs
        /// "m=4" gave 0.349 vs 0.353), so every measure of a part drew almost
        /// the same number; the MurmurHash3 fmix32 finalizer spreads it.
        /// </summary>
        public static double Unit(int seed, string key)
        {
            uint h = Fmix32(unchecked((uint)SongOrchestrator.StableHash32($"{seed}|{key}")));
            return h / 4294967296.0;
        }

        /// <summary>MurmurHash3 32-bit finalizer (avalanche).</summary>
        public static uint Fmix32(uint h)
        {
            unchecked
            {
                h ^= h >> 16;
                h *= 0x85ebca6b;
                h ^= h >> 13;
                h *= 0xc2b2ae35;
                h ^= h >> 16;
                return h;
            }
        }

        private static bool TryPlanFill(
            int m, int bpb, int beatUnit, int grooveSpb, Settings s,
            out FillChoice choice, out List<Hit> fill)
        {
            choice = default;
            fill = null;

            var eligible = new List<(DrumPatternData p, float w)>();
            foreach (var (p, w) in s.library)
                if (p != null && w > 0f && p.beatsPerMeasure == bpb && FirstActiveStep(p, bpb) >= 0
                    && IsTripletGrid(p.subdivisions) == IsTripletGrid(grooveSpb))
                    eligible.Add((p, w));

            float total = s.proceduralFillWeight;
            foreach (var e in eligible) total += e.w;
            if (total <= 0f) return false;

            double pick = Unit(s.fillSeed, $"m={m}") * total;
            foreach (var (p, w) in eligible)
            {
                if (pick < w)
                {
                    fill = LibraryFill(p, m, bpb, out int startBeat);
                    choice = new FillChoice
                    {
                        measure = m, startBeat = startBeat, procedural = false,
                        proceduralVariant = -1, libraryName = p.name,
                    };
                    return true;
                }
                pick -= w;
            }

            int variant = (int)(Unit(s.fillSeed, $"m={m}|v") * ProceduralVariantCount);
            variant = Mathf.Clamp(variant, 0, ProceduralVariantCount - 1);
            fill = ProceduralFill(m, bpb, beatUnit, grooveSpb, variant, out int pStart);
            choice = new FillChoice
            {
                measure = m, startBeat = pStart, procedural = true,
                proceduralVariant = variant, libraryName = null,
            };
            return true;
        }

        /// <summary>Music Lab 2026-11-12 §2: a swung (triplet) groove only takes
        /// triplet fills and a straight groove only straight ones.</summary>
        public static bool IsTripletGrid(int stepsPerBeat) => stepsPerBeat > 0 && stepsPerBeat % 3 == 0;

        private static int FirstActiveStep(DrumPatternData p, int bpb)
        {
            int limit = bpb * Mathf.Max(1, p.subdivisions);
            int first = -1;
            if (p.lanes == null) return -1;
            foreach (var l in p.lanes)
            {
                if (l?.steps == null) continue;
                int n = Mathf.Min(limit, l.steps.Count);
                for (int i = 0; i < n; i++)
                    if (l.steps[i].active) { if (first < 0 || i < first) first = i; break; }
            }
            return first;
        }

        /// <summary>
        /// A library fill: the FIRST measure of the asset. It takes over from
        /// the beat of its first hit (floored) to the end of the measure.
        /// </summary>
        public static List<Hit> LibraryFill(DrumPatternData p, int m, int bpb, out int startBeat)
        {
            int spb = Mathf.Max(1, p.subdivisions);
            int stepsPerMeasure = bpb * spb;
            int first = FirstActiveStep(p, bpb);
            startBeat = first < 0 ? bpb : first / spb;

            var hits = new List<Hit>();
            foreach (var lane in p.SnapshotAsStepVelocities())
                foreach (var (stepIndex, velocity) in lane.steps)
                {
                    if (stepIndex >= stepsPerMeasure) continue;
                    hits.Add(new Hit
                    {
                        instrument = lane.instrument,
                        absStep = m * stepsPerMeasure + stepIndex,
                        stepsPerBeat = spb,
                        velocity = velocity,
                    });
                }
            return hits;
        }

        /// <summary>
        /// The procedural fill (rules revised with Music Lab, research note
        /// 2026-11-12_biblioteca_fills_music_lab.md §2).
        /// Length: compound X/8 meters (bpb a multiple of 3, ≥6) → the last 3
        /// eighths; otherwise floor(bpb/2) beats (min 1). Resolution: X/4 →
        /// triplets on a triplet groove grid, else 16ths if the groove has ≥4
        /// steps per beat, else 8ths; X/8 → 16ths (2 per eighth).
        /// Velocity crescendo <see cref="FillVelocityStart"/>→<see cref="FillVelocityEnd"/>.
        /// Variants: 0 snare roll; 1 descent, ONE drum per beat (snare → high
        /// tom → mid tom → floor tom, spread over the fill's beats); 2 kick+snare
        /// on each beat with snare between; 3 "cut": one accented kick+snare on
        /// the fill's first step, then silence until the 1.
        /// Every variant has a kick on its first hit.
        /// </summary>
        public static List<Hit> ProceduralFill(
            int m, int bpb, int beatUnit, int grooveSpb, int variant, out int startBeat)
        {
            int L = (beatUnit == 8 && bpb % 3 == 0 && bpb >= 6) ? 3 : Mathf.Max(1, bpb / 2);
            int res = beatUnit == 8 ? 2
                : IsTripletGrid(grooveSpb) ? 3
                : (grooveSpb >= 4 ? 4 : 2);
            startBeat = bpb - L;
            int baseStep = m * bpb * res + startBeat * res;

            var hits = new List<Hit>();
            if (variant == 3)
            {
                hits.Add(new Hit { instrument = GeneralMidiPercussion.AcousticSnare, absStep = baseStep, stepsPerBeat = res, velocity = 120 });
                hits.Add(new Hit { instrument = GeneralMidiPercussion.AcousticBassDrum, absStep = baseStep, stepsPerBeat = res, velocity = 120 });
                return hits;
            }

            int n = L * res;
            for (int i = 0; i < n; i++)
            {
                int vel = n > 1
                    ? Mathf.RoundToInt(FillVelocityStart +
                        (FillVelocityEnd - FillVelocityStart) * (float)i / (n - 1))
                    : FillVelocityEnd;

                GeneralMidiPercussion voice = variant == 1
                    ? DescentVoice(i / res, L)
                    : GeneralMidiPercussion.AcousticSnare;

                hits.Add(new Hit { instrument = voice, absStep = baseStep + i, stepsPerBeat = res, velocity = vel });

                bool kick = i == 0 || (variant == 2 && i % res == 0);
                if (kick)
                    hits.Add(new Hit
                    {
                        instrument = GeneralMidiPercussion.AcousticBassDrum,
                        absStep = baseStep + i, stepsPerBeat = res, velocity = vel,
                    });
            }
            return hits;
        }

        private static readonly GeneralMidiPercussion[] Descent =
        {
            GeneralMidiPercussion.AcousticSnare, GeneralMidiPercussion.HighTom,
            GeneralMidiPercussion.LowMidTom, GeneralMidiPercussion.HighFloorTom,
        };

        /// <summary>Beat k of an L-beat fill → one drum, spread from snare to floor tom.</summary>
        public static GeneralMidiPercussion DescentVoice(int k, int L)
        {
            if (L <= 1) return Descent[0];
            int idx = Mathf.Clamp(k * (Descent.Length - 1) / (L - 1), 0, Descent.Length - 1);
            return Descent[idx];
        }

        // ------------------------------------------------------------------
        // BATERÍA-SOLO-1 — the drum solo
        // ------------------------------------------------------------------

        public const int SoloVariantCount = 5;

        /// <summary>
        /// Solo characters (the reference behind each, for the ear test):
        /// 0 tom triplets (Bonham, «Moby Dick»); 1 cascade of toms with crashes
        /// (Keith Moon, «Bargain»); 2 snare rudiments with shifting accents
        /// (Buddy Rich); 3 ritual toms on a 3+3+2 tresillo (Gabriel Parra, Los
        /// Jaivas); 4 machine (industrial, NIN): flat velocities, kick on every
        /// beat. The cadence is shared: a Whiplash-style crescendo roll that
        /// doubles its density on the last beat before one final hit.
        /// </summary>
        public static readonly string[] SoloVariantNames =
        {
            "tresillos de toms", "cascada", "rudimentos", "toms rituales", "maquina",
        };

        public const int CadenceVelocityStart = 60;
        public const int CadenceVelocityEnd = 124;
        public const int CadenceHitVelocity = 127;

        /// <summary>The solo's character for this seed (request wins when ≥ 0).</summary>
        public const int SoloShapeCount = 3;

        /// <summary>The request's shape, or one picked by hash when <c>shapeFromSeed</c>.</summary>
        public static DrumSoloShape ResolveSoloShape(DrumSoloRequest req, int fillSeed)
        {
            if (req == null) return DrumSoloShape.ChainedFills;
            if (!req.shapeFromSeed) return req.shape;
            int k = (int)(Unit(fillSeed, "solo|shape") * SoloShapeCount);
            return (DrumSoloShape)Mathf.Clamp(k, 0, SoloShapeCount - 1);
        }

        public static int ResolveSoloVariant(DrumSoloRequest req, int fillSeed)
        {
            if (req != null && req.variant >= 0)
                return Mathf.Clamp(req.variant, 0, SoloVariantCount - 1);
            int v = (int)(Unit(fillSeed, "solo|v") * SoloVariantCount);
            return Mathf.Clamp(v, 0, SoloVariantCount - 1);
        }

        /// <summary>
        /// Plans every measure of the solo (D2 shapes). One character per solo
        /// (identity), per-measure detail by hash. The last measure is the
        /// cadence when requested.
        /// </summary>
        private static void PlanSolo(
            int pm, int bpb, int beatUnit, int grooveSpb, Settings s,
            List<FillChoice> choices, List<Hit> fillHits)
        {
            var req = s.solo;
            int variant = ResolveSoloVariant(req, s.fillSeed);
            var shape = ResolveSoloShape(req, s.fillSeed);

            for (int m = 0; m < pm; m++)
            {
                bool last = m == pm - 1;
                if (last && req.cadence)
                {
                    int cStart = shape == DrumSoloShape.GrooveAndFills ? bpb / 2 : 0;
                    fillHits.AddRange(SoloCadence(m, bpb, beatUnit, grooveSpb, cStart, s.soloHalfTime));
                    choices.Add(new FillChoice
                    {
                        measure = m, startBeat = cStart, procedural = true,
                        proceduralVariant = -1, libraryName = null,
                        solo = true, cadence = true, soloVariant = variant, soloShape = shape,
                    });
                    continue;
                }

                int start;
                switch (shape)
                {
                    case DrumSoloShape.GrooveAndFills:
                    {
                        // Longer than a phrase fill and starting earlier: half
                        // the measure or all but its first beat.
                        int half = Mathf.Max(1, (bpb + 1) / 2);
                        int L = Unit(s.fillSeed, $"solo|m={m}|len") < 0.5 ? half : Mathf.Max(1, bpb - 1);
                        start = bpb - L;
                        break;
                    }
                    case DrumSoloShape.Trading:
                        if (m % 2 == 0) continue; // groove measure
                        start = 0;
                        break;
                    default: // ChainedFills
                        start = 0;
                        break;
                }

                fillHits.AddRange(SoloPhrase(variant, m, bpb, beatUnit, grooveSpb, start, s.fillSeed, s.soloHalfTime));
                choices.Add(new FillChoice
                {
                    measure = m, startBeat = start, procedural = true,
                    proceduralVariant = -1, libraryName = null,
                    solo = true, cadence = false, soloVariant = variant, soloShape = shape,
                });
            }
        }

        /// <summary>Base solo resolution: X/8 → 2 per eighth; triplet grid → 3; else 16ths.</summary>
        public static int SoloResolution(int beatUnit, int grooveSpb)
            => beatUnit == 8 ? 2 : IsTripletGrid(grooveSpb) ? 3 : 4;

        /// <summary>D-SOLO-BPM: half resolution for fast tempos. Only 4 (16ths) and
        /// 6 (sextuplets) halve; 8ths and 8th triplets are already playable.</summary>
        public static int HalfTimeResolution(int res, bool halfTime)
            => halfTime && res >= 4 && res % 2 == 0 ? res / 2 : res;

        private static int Ramp(int i, int n, int from, int to)
            => n > 1 ? Mathf.RoundToInt(from + (to - from) * (float)i / (n - 1)) : to;

        private static readonly GeneralMidiPercussion[] SoloToms =
        {
            GeneralMidiPercussion.AcousticSnare, GeneralMidiPercussion.HighTom,
            GeneralMidiPercussion.LowMidTom, GeneralMidiPercussion.HighFloorTom,
        };

        /// <summary>
        /// One solo measure from <paramref name="startBeat"/> to the end of the
        /// measure, in the given character. Pure: (variant, m, meter, seed).
        /// </summary>
        public static List<Hit> SoloPhrase(
            int variant, int m, int bpb, int beatUnit, int grooveSpb, int startBeat, int fillSeed,
            bool halfTime = false)
        {
            var hits = new List<Hit>();
            int beats = bpb - startBeat;
            if (beats <= 0) return hits;

            void Add(GeneralMidiPercussion inst, int step, int spb, int vel)
                => hits.Add(new Hit
                {
                    instrument = inst, absStep = step, stepsPerBeat = spb,
                    velocity = Mathf.Clamp(vel, 1, 127),
                });

            switch (variant)
            {
                case 0: // tom triplets (Bonham): hand, hand, foot
                {
                    int res = HalfTimeResolution(beatUnit == 8 ? 2 : 6, halfTime);
                    int n = beats * res;
                    int b0 = (m * bpb + startBeat) * res;
                    var pairs = new[]
                    {
                        (GeneralMidiPercussion.HighTom, GeneralMidiPercussion.LowMidTom),
                        (GeneralMidiPercussion.LowMidTom, GeneralMidiPercussion.HighFloorTom),
                        (GeneralMidiPercussion.AcousticSnare, GeneralMidiPercussion.HighFloorTom),
                    };
                    for (int i = 0; i < n; i++)
                    {
                        int grp = i / 3;
                        int pi = Mathf.Clamp((int)(Unit(fillSeed, $"solo|m={m}|g={grp}") * pairs.Length), 0, pairs.Length - 1);
                        var (a, b) = pairs[pi];
                        int vel = Ramp(i, n, 80, 116);
                        switch (i % 3)
                        {
                            case 0: Add(a, b0 + i, res, vel + 8); break;
                            case 1: Add(b, b0 + i, res, vel); break;
                            default: Add(GeneralMidiPercussion.AcousticBassDrum, b0 + i, res, vel); break;
                        }
                    }
                    break;
                }
                case 1: // cascade (Moon): each beat runs round the kit from a hashed drum
                {
                    int res = HalfTimeResolution(SoloResolution(beatUnit, grooveSpb), halfTime);
                    int n = beats * res;
                    int b0 = (m * bpb + startBeat) * res;
                    for (int k = 0; k < beats; k++)
                    {
                        int d0 = Mathf.Clamp((int)(Unit(fillSeed, $"solo|m={m}|k={k}|d") * SoloToms.Length), 0, SoloToms.Length - 1);
                        bool crash = k == 0 || Unit(fillSeed, $"solo|m={m}|k={k}|c") < 0.4;
                        for (int j = 0; j < res; j++)
                        {
                            int i = k * res + j;
                            int vel = Ramp(i, n, 96, 120);
                            Add(SoloToms[(d0 + j) % SoloToms.Length], b0 + i, res, vel);
                            if (j == 0 && crash)
                            {
                                Add(GeneralMidiPercussion.CrashCymbal1, b0 + i, res, 115);
                                Add(GeneralMidiPercussion.AcousticBassDrum, b0 + i, res, 115);
                            }
                        }
                    }
                    break;
                }
                case 2: // rudiments (Buddy Rich): snare singles, accents every 3 move round the kit
                {
                    int res = HalfTimeResolution(SoloResolution(beatUnit, grooveSpb), halfTime);
                    int n = beats * res;
                    int b0 = (m * bpb + startBeat) * res;
                    for (int i = 0; i < n; i++)
                    {
                        if (i % 3 == 0)
                        {
                            double u = Unit(fillSeed, $"solo|m={m}|a={i}");
                            var inst = u < 0.6 ? GeneralMidiPercussion.AcousticSnare
                                : u < 0.8 ? GeneralMidiPercussion.HighTom
                                : GeneralMidiPercussion.HighFloorTom;
                            Add(inst, b0 + i, res, Ramp(i, n, 112, 127));
                        }
                        else
                            Add(GeneralMidiPercussion.AcousticSnare, b0 + i, res, Ramp(i, n, 45, 80));
                        if (i == 0) Add(GeneralMidiPercussion.AcousticBassDrum, b0 + i, res, 112);
                    }
                    break;
                }
                case 3: // ritual toms (Parra): 3+3+2 tresillo on floor tom + kick
                {
                    int res = beatUnit == 8 ? 2 : (IsTripletGrid(grooveSpb) ? 3 : 2);
                    int n = beats * res;
                    int offset = startBeat * res; // position inside the measure
                    int b0 = (m * bpb + startBeat) * res;
                    for (int i = 0; i < n; i++)
                    {
                        int pos = (offset + i) % 8;
                        int vel = Ramp(i, n, 72, 104);
                        if (pos == 0 || pos == 3 || pos == 6)
                        {
                            Add(GeneralMidiPercussion.HighFloorTom, b0 + i, res, vel + 18);
                            Add(GeneralMidiPercussion.AcousticBassDrum, b0 + i, res, vel + 14);
                        }
                        else
                        {
                            var inst = Unit(fillSeed, $"solo|m={m}|r={i}") < 0.5
                                ? GeneralMidiPercussion.LowMidTom : GeneralMidiPercussion.HighTom;
                            Add(inst, b0 + i, res, vel - 6);
                        }
                    }
                    break;
                }
                default: // 4 machine (industrial): flat, kick on every beat, metal on the off-beat
                {
                    int res = HalfTimeResolution(SoloResolution(beatUnit, grooveSpb), halfTime);
                    int n = beats * res;
                    int b0 = (m * bpb + startBeat) * res;
                    for (int i = 0; i < n; i++)
                    {
                        int j = i % res;
                        if (j == 0)
                        {
                            Add(GeneralMidiPercussion.AcousticBassDrum, b0 + i, res, 120);
                            Add(GeneralMidiPercussion.HandClap, b0 + i, res, 112);
                        }
                        Add(GeneralMidiPercussion.AcousticSnare, b0 + i, res, j == 0 ? 112 : 96);
                        if (res % 2 == 0 && j == res / 2)
                            Add(GeneralMidiPercussion.RideBell, b0 + i, res, 110);
                    }
                    break;
                }
            }
            return hits;
        }

        /// <summary>
        /// The solo's closing measure (Whiplash): from <paramref name="startBeat"/>
        /// a snare roll with kick on each beat, crescendo
        /// <see cref="CadenceVelocityStart"/>→<see cref="CadenceVelocityEnd"/>,
        /// double density on the beat before the last; then ONE hit (snare +
        /// kick + crash) on the measure's last beat and silence to the end.
        /// </summary>
        public static List<Hit> SoloCadence(int m, int bpb, int beatUnit, int grooveSpb, int startBeat,
            bool halfTime = false)
        {
            var hits = new List<Hit>();
            int finalBeat = bpb - 1;
            int res = HalfTimeResolution(SoloResolution(beatUnit, grooveSpb), halfTime);

            // Roll steps over a doubled grid so the last beat can double up.
            int fine = res * 2;
            var steps = new List<int>(); // absolute steps at `fine`
            for (int beat = startBeat; beat < finalBeat; beat++)
            {
                int stride = beat == finalBeat - 1 ? 1 : 2;
                for (int j = 0; j < fine; j += stride)
                    steps.Add((m * bpb + beat) * fine + j);
            }
            for (int i = 0; i < steps.Count; i++)
            {
                int vel = Ramp(i, steps.Count, CadenceVelocityStart, CadenceVelocityEnd);
                hits.Add(new Hit { instrument = GeneralMidiPercussion.AcousticSnare, absStep = steps[i], stepsPerBeat = fine, velocity = vel });
                if (steps[i] % fine == 0)
                    hits.Add(new Hit { instrument = GeneralMidiPercussion.AcousticBassDrum, absStep = steps[i], stepsPerBeat = fine, velocity = vel });
            }

            int finalStep = m * bpb + finalBeat; // spb = 1
            foreach (var inst in new[] { GeneralMidiPercussion.AcousticSnare,
                         GeneralMidiPercussion.AcousticBassDrum, GeneralMidiPercussion.CrashCymbal1 })
                hits.Add(new Hit { instrument = inst, absStep = finalStep, stepsPerBeat = 1, velocity = CadenceHitVelocity });
            return hits;
        }

        /// <summary>One line for logs: "V2 rudimentos | m1@b1 m2@b1 m4@b1:cadencia".</summary>
        public static string DescribeSolo(IReadOnlyList<FillChoice> choices)
        {
            if (choices == null || choices.Count == 0) return "sin compases de solo";
            int v = choices[0].soloVariant;
            var parts = choices.Select(c => $"m{c.measure + 1}@b{c.startBeat + 1}" + (c.cadence ? ":cadencia" : ""));
            string name = v >= 0 && v < SoloVariantNames.Length ? SoloVariantNames[v] : "?";
            return $"V{v} {name} · forma {choices[0].soloShape} | {string.Join(" ", parts)}";
        }

        // ------------------------------------------------------------------
        // Accent contrast
        // ------------------------------------------------------------------

        public static double MedianVelocity(
            (GeneralMidiPercussion instrument, List<(int stepIndex, int velocity)> steps)[] lanes)
        {
            var v = new List<int>();
            foreach (var l in lanes)
                foreach (var (_, vel) in l.steps) v.Add(Mathf.Clamp(vel, 1, 127));
            if (v.Count == 0) return 64;
            v.Sort();
            int mid = v.Count / 2;
            return v.Count % 2 == 1 ? v[mid] : (v[mid - 1] + v[mid]) / 2.0;
        }

        /// <summary>v' = pivot + (v − pivot)·(1 + c), rounded, clamped 1..127.</summary>
        public static int ApplyContrast(int velocity, double pivot, float contrast)
        {
            double c = Mathf.Clamp01(contrast);
            double v = pivot + (velocity - pivot) * (1.0 + c);
            return Mathf.Clamp((int)System.Math.Round(v, System.MidpointRounding.AwayFromZero), 1, 127);
        }

        internal static bool IsTimeKeeper(GeneralMidiPercussion p)
            => p == GeneralMidiPercussion.ClosedHiHat || p == GeneralMidiPercussion.OpenHiHat
            || p == GeneralMidiPercussion.RideCymbal1 || p == GeneralMidiPercussion.RideCymbal2
            || p == GeneralMidiPercussion.RideBell;

        internal static bool IsCrash(GeneralMidiPercussion p)
            => p == GeneralMidiPercussion.CrashCymbal1 || p == GeneralMidiPercussion.CrashCymbal2
            || p == GeneralMidiPercussion.ChineseCymbal || p == GeneralMidiPercussion.SplashCymbal;

        internal static bool IsKick(GeneralMidiPercussion p)
            => p == GeneralMidiPercussion.AcousticBassDrum || p == GeneralMidiPercussion.BassDrum1;
    }
}
