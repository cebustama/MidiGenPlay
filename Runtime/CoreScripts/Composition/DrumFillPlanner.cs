using System.Collections.Generic;
using System.Linq;
using Melanchall.DryWetMidi.Standards;
using UnityEngine;

namespace MidiGenPlay.Composition
{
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
        }

        public const int ProceduralVariantCount = 4;
        public const int CrashVelocity = 110;
        public const int FillVelocityStart = 70;
        public const int FillVelocityEnd = 115;

        // ------------------------------------------------------------------
        // Settings
        // ------------------------------------------------------------------

        public static Settings FromCard(RhythmCardConfigSO card, int trackSeed)
        {
            if (card == null) return null;
            var s = new Settings
            {
                fillEveryNMeasures = Mathf.Max(0, card.fillEveryNMeasures),
                lastMeasuresAsFill = Mathf.Max(0, card.lastMeasuresAsFill),
                proceduralFillWeight = Mathf.Max(0f, card.proceduralFillWeight),
                crashAfterFill = card.crashAfterFill,
                accentContrast = Mathf.Clamp01(card.accentContrast),
                fillSeed = SongOrchestrator.ResolveFillSeed(trackSeed),
            };
            if (card.fillPalette != null && card.fillPalette.entries != null)
            {
                foreach (var e in card.fillPalette.entries)
                    if (e != null && e.pattern != null && e.weight > 0f)
                        s.library.Add((e.pattern, e.weight));
            }
            return s;
        }

        public static bool FillsEnabled(Settings s)
            => s != null && (s.fillEveryNMeasures > 0 || s.lastMeasuresAsFill > 0);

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
            if (FillsEnabled(s))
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
            if (s.crashAfterFill)
            {
                foreach (var c in choices)
                {
                    int next = c.measure + 1;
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

        private static bool IsTimeKeeper(GeneralMidiPercussion p)
            => p == GeneralMidiPercussion.ClosedHiHat || p == GeneralMidiPercussion.OpenHiHat
            || p == GeneralMidiPercussion.RideCymbal1 || p == GeneralMidiPercussion.RideCymbal2
            || p == GeneralMidiPercussion.RideBell;

        private static bool IsCrash(GeneralMidiPercussion p)
            => p == GeneralMidiPercussion.CrashCymbal1 || p == GeneralMidiPercussion.CrashCymbal2
            || p == GeneralMidiPercussion.ChineseCymbal || p == GeneralMidiPercussion.SplashCymbal;

        private static bool IsKick(GeneralMidiPercussion p)
            => p == GeneralMidiPercussion.AcousticBassDrum || p == GeneralMidiPercussion.BassDrum1;
    }
}
