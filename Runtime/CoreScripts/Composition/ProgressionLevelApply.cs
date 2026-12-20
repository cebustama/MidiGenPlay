using System.Collections.Generic;
using UnityEngine;

using static MidiGenPlay.MusicTheory.MusicTheory;
using A = MidiGenPlay.Composition.ProgressionLevelArranger;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-HARM-LEVEL-1 (V3): applies the part's harmonic level to the SHARED progression.
    /// The Unity side of <see cref="ProgressionLevelArranger"/> (which is pure).
    ///
    /// Runs on the runtime clone right AFTER <see cref="ChordProgressionRequality"/>, at
    /// the same two publication boundaries (ChordTrackComposer step 2c and
    /// SongOrchestrator.SeedDefaultCore), so backing, bass and melody read the same
    /// arranged chords. Pure and deterministic: zero rng draws (the level's own seed is a
    /// hash, never the song's rng stream).
    ///
    /// The result holds the laps written out one after another: its Measures are the
    /// progression's × the laps that fit in the part. It is marked
    /// (<c>harmonicLevelApplied</c>) so the second boundary never arranges it twice.
    /// </summary>
    public static class ProgressionLevelApply
    {
        /// <summary>
        /// Returns <paramref name="prog"/> itself (same reference) when there is nothing to
        /// do: no settings, intensity 0, already arranged, no events, or a meter the
        /// arranger cannot split (it needs 3 beats or an even number of beats per bar).
        /// Otherwise a fresh, name-preserving runtime clone. Never mutates the input.
        /// </summary>
        public static ChordProgressionData Apply(ChordProgressionData prog, SongConfig.PartConfig part)
        {
            var hl = part?.HarmonicLevel;
            if (prog == null || hl == null || !hl.IsActive || prog.harmonicLevelApplied) return prog;
            if (prog.events == null || prog.events.Count == 0) return prog;

            // The grid is the progression's own; the split unit (half a bar, or a whole bar in 3)
            // follows the PART's meter, because at the orchestrator's seeding site the progression
            // has not been reprojected to it yet (bars stay bars through that reprojection).
            int gridBeats = TimeSignatureProperties.TryGetValue(prog.TimeSignature, out var ts) ? ts.BeatsPerMeasure : 4;
            int beats = TimeSignatureProperties.TryGetValue(part.TimeSignature, out var pts) ? pts.BeatsPerMeasure : gridBeats;
            int stepsPerMeasure = Mathf.Max(1, gridBeats * Mathf.Max(1, prog.subdivisions));
            int measures = Mathf.Max(1, prog.Measures);
            int laps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(1, part.Measures) / (float)measures));

            var knobs = A.KnobsForIntensity(hl.intensity, hl.profile != null ? hl.profile.level2 : null,
                hl.profile != null ? hl.profile.level3 : null, out int level);

            var evs = new List<A.Ev>(prog.events.Count);
            foreach (var e in prog.events)
            {
                if (e == null) continue;
                if (e.hasAppliedTarget) return prog; // an unresolved SECDOM marker: leave the progression as written
                evs.Add(new A.Ev
                {
                    startStep = e.startStep, lengthSteps = e.lengthSteps, degree = (int)e.degree,
                    accidental = e.degreeAccidental, quality = (A.Q)(int)e.quality, velocity = e.velocity, isDiatonic = e.isDiatonic,
                });
            }

            var arranged = A.ArrangeEvents(evs, measures, stepsPerMeasure, beats, (A.Mode)(int)part.Tonality, level, laps,
                knobs, hl.useSeed ? hl.seed : (int?)null, out int outMeasures, hl.lapOffset, hl.turnaround);
            if (arranged == null) return prog;

            var clone = Object.Instantiate(prog);
            clone.name = prog.name; // keep readback identity (no "(Clone)")
            clone.Measures = outMeasures;
            clone.harmonicLevelApplied = true;
            clone.harmonicLevelSource = prog; // MGP-HARM-LEVEL-2: what the host carries to the next render
            clone.events = new List<ChordProgressionData.ChordEvent>(arranged.Count);
            foreach (var a in arranged)
                clone.events.Add(new ChordProgressionData.ChordEvent
                {
                    startStep = a.startStep, lengthSteps = a.lengthSteps, degree = (ScaleDegree)a.degree,
                    degreeAccidental = a.accidental, quality = (ChordQuality)(int)a.quality, velocity = a.velocity,
                    isDiatonic = a.isDiatonic, levelAdded = a.added, // BAJO-NIVELES-1
                });
            return clone;
        }
    }
}
