using System;
using System.Collections.Generic;
using Melanchall.DryWetMidi.MusicTheory;
using UnityEngine;
using NoteTheory = Melanchall.DryWetMidi.MusicTheory.Note;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-BASS-JAZZ-1 (ALWTTT MUSICA-1c, Claudio 2026-11-22): the jazz
    /// walking-bass vocabulary, opt-in per card (<see cref="JazzWalkSettings.enabled"/>).
    /// The plain ImprovisedWalk (BuildWalkLine) already does the Music Lab rule:
    /// root on 1, chord tones in the middle, chromatic approach on 4. This adds
    /// what makes it read as jazz:
    /// <list type="bullet">
    /// <item>J3 passing tones: weak beats (2 and 4) may take a scale step;
    ///   strong beats (1 and 3) keep chord tones.</item>
    /// <item>J4 approaches: chromatic or whole step (as before), the 5th of the
    ///   next chord (dominant approach), or a chromatic enclosure (above, then
    ///   below the target) on the last two hits.</item>
    /// <item>J5 skips: a ghosted triplet pickup before a beat (the swing rake).</item>
    /// <item>J6 dynamics: even, legato ("feathered") quarters with the lift on
    ///   2 and 4 instead of the engine's 1-and-3 curve.</item>
    /// <item>J7 contour: a direction per chord, so the line climbs or falls
    ///   across the bar instead of hugging the nearest tone; the band edges
    ///   turn it around.</item>
    /// <item>J8 turn fill: on the last bar of each phrase (the drummer's fill
    ///   bar, phrases of articulationPhraseBars anchored at bar 0) the last two
    ///   beats become eighths or triplets that run up into the next root.</item>
    /// <item>J9 two-feel: the first N bars of the part in half notes (root,
    ///   then fifth or approach), four-feel after.</item>
    /// </list>
    /// Pure and deterministic: all variation comes from
    /// <see cref="BassTrackComposer.WalkMix01"/> keyed on (walkSeed, eventIndex,
    /// slot, salt), the WALK-2 idiom. No rng stream, no draws.
    /// </summary>
    public static class JazzWalkPlanner
    {
        public readonly struct PlannedNote
        {
            public readonly double Start, Dur;
            public readonly int Pitch, Velocity;
            public readonly bool Ghost;
            public PlannedNote(double start, double dur, int pitch, int velocity, bool ghost = false)
            { Start = start; Dur = dur; Pitch = pitch; Velocity = velocity; Ghost = ghost; }
        }

        // salts for WalkMix01 (one per decision, so decisions are independent)
        const uint SContour = 101, SDir = 102, SPass = 103, SPick = 104, SApp = 105,
                   SEncl = 106, SSkip = 107, SVel = 108, SFillDir = 109;

        const double Eps = 1e-6;

        sealed class Slot
        {
            public double start, dur;
            public int vel, pitch;
            public double beatInBar;
            public int bar;
            public bool fill;     // produced by the turn fill
        }

        public static List<PlannedNote> Plan(
            JazzWalkSettings s,
            IReadOnlyList<ChordArticulator.Hit> grid,
            NoteName[] chordPcs,
            NoteName nextRootPc,
            NoteName[] scalePcs,
            int rootOct, int ceiling, int floor, int bandLow, int bandHigh,
            int beatsPerBar, int phraseBars,
            int walkSeed, int eventIndex,
            bool approachesNext)
        {
            var result = new List<PlannedNote>();
            if (s == null || grid == null || grid.Count == 0 || chordPcs == null || chordPcs.Length == 0)
                return result;
            if (beatsPerBar <= 0) beatsPerBar = 4;
            phraseBars = Math.Max(2, phraseBars);

            double R(int k, uint salt) => BassTrackComposer.WalkMix01(walkSeed, eventIndex, k, salt);

            var chordSet = PcSet(chordPcs);
            var scaleSet = scalePcs != null && scalePcs.Length > 0 ? PcSet(scalePcs) : chordSet;

            // ---- 1. slots: the engine's grid, thinned to half notes in two-feel bars
            var slots = new List<Slot>();
            double segEnd = grid[grid.Count - 1].StartBeats + grid[grid.Count - 1].DurBeats;
            foreach (var h in grid)
            {
                int bar = (int)Math.Floor(h.StartBeats / beatsPerBar + Eps);
                double bib = h.StartBeats - bar * beatsPerBar;
                bool twoFeel = s.twoFeelBars > 0 && bar < s.twoFeelBars;
                bool onHalf = Math.Abs(bib) < Eps || (beatsPerBar >= 4 && Math.Abs(bib - 2.0) < Eps);
                if (twoFeel && !onHalf && slots.Count > 0)
                {   // swallowed: the previous half note sustains through it
                    var p = slots[slots.Count - 1];
                    p.dur = h.StartBeats + h.DurBeats - p.start;
                    continue;
                }
                slots.Add(new Slot { start = h.StartBeats, dur = h.DurBeats, vel = h.Velocity, beatInBar = bib, bar = bar });
            }
            int n = slots.Count;

            // ---- 2. turn fill (J8): the last two beats of the phrase's last bar
            int fillFrom = n;          // index of the first fill slot (n = none)
            if (s.turnFill != JazzWalkSettings.TurnFill.Off && approachesNext && n >= 2)
            {
                var last = slots[n - 1];
                bool turnBar = last.bar % phraseBars == phraseBars - 1;
                bool endsBar = Math.Abs(last.start + last.dur - (last.bar + 1) * beatsPerBar) < 1e-3;
                if (turnBar && endsBar && !(s.twoFeelBars > 0 && last.bar < s.twoFeelBars))
                {
                    double fillStart = (last.bar + 1) * beatsPerBar - 2.0;
                    int first = slots.FindIndex(x => x.bar == last.bar && x.start >= fillStart - Eps);
                    if (first > 0) fillFrom = first;   // keep at least one walking slot before it
                }
            }

            // ---- 3. pitches for the walking slots
            int root = Fold(NoteTheory.Get(chordPcs[0], rootOct).NoteNumber, ceiling, floor);
            int walkEnd = fillFrom;                     // slots [0, walkEnd) walk

            // contour (J7): one direction for this chord, home pulls it back
            int dir = R(0, SDir) < 0.5 ? +1 : -1;
            bool contour = R(0, SContour) < s.contour;

            // enclosure (J4) on the last two walking slots
            bool enclose = approachesNext && fillFrom == n && walkEnd >= 3 &&
                           R(0, SEncl) < s.enclosures;

            int prev = root;
            for (int i = 0; i < walkEnd; i++)
            {
                var sl = slots[i];
                int p;
                if (i == 0) p = root;
                else if (approachesNext && i == walkEnd - 1 && fillFrom == n)
                {   // last hit: the approach into the next root
                    int t = BassTrackComposer.NearestPitch(nextRootPc, prev);
                    if (enclose) p = t - 1;                                 // below, after the above
                    else
                    {
                        double r = R(i, SApp);
                        if (r < s.fifthApproach)
                        {   // the 5th of the next chord, nearest to prev
                            int fifthPc = (((int)nextRootPc) + 7) % 12;
                            p = NearestPc(fifthPc, prev);
                            if (p == prev) p = prev + 12 <= ceiling ? prev + 12 : prev - 12;  // leap, keep the 5th
                        }
                        else
                        {
                            double r2 = R(i, SPick);
                            int off = r2 < 0.4 ? -1 : r2 < 0.8 ? +1 : r2 < 0.9 ? -2 : +2;
                            p = t + off;
                        }
                    }
                    if (p == prev) p = t + (p > t ? -1 : +1);
                }
                else if (enclose && approachesNext && i == walkEnd - 2)
                {
                    int t = BassTrackComposer.NearestPitch(nextRootPc, prev);
                    p = Step(t, +1, scaleSet);                              // the scale tone above first
                    if (p == prev) p = t + 1;
                }
                else
                {
                    // home pull: near the band edges, turn around
                    if (prev > bandHigh - 4) dir = -1;
                    else if (prev < bandLow + 4) dir = +1;
                    else if (!contour && R(i, SDir) < 0.5) dir = -dir;

                    bool strong = IsStrong(sl.beatInBar, beatsPerBar);
                    bool passing = !strong && R(i, SPass) < s.passingTones;
                    p = passing ? Step(prev, dir, scaleSet) : ToneToward(prev, dir, chordSet);
                    if (p == prev) p = ToneToward(prev, -dir, chordSet);
                }
                p = Fold(p, ceiling, floor);
                sl.pitch = p;
                prev = p;
            }

            // ---- 4. the fill: eighths or triplets running up to the next root
            if (fillFrom < n)
            {
                int per = s.turnFill == JazzWalkSettings.TurnFill.Triplets ? 3 : 2;
                double fillStart = slots[fillFrom].start;
                double fillEnd = slots[n - 1].start + slots[n - 1].dur;
                int count = (int)Math.Round((fillEnd - fillStart) * per);
                slots.RemoveRange(fillFrom, n - fillFrom);
                if (count >= 2)
                {
                    // destination: the next root ABOVE the line when it fits, else below
                    int up = prev + (((int)nextRootPc - prev) % 12 + 12) % 12;
                    if (up == prev) up += 12;
                    bool goUp = up <= ceiling && R(0, SFillDir) < 0.85;
                    int dest = goUp ? up : up - 12;
                    int d = goUp ? +1 : -1;
                    var run = new int[count];
                    run[count - 1] = dest - d;                      // chromatic leading note
                    for (int k = count - 2; k >= 0; k--) run[k] = Step(run[k + 1], -d, scaleSet);
                    if (Fold(run[0], ceiling, floor) == prev)          // never re-strike into the run
                        run[0] = ToneToward(prev, -d, chordSet);
                    double step = 1.0 / per;
                    int baseVel = slots[0].vel;                         // the run at the walk's level
                    for (int k = 0; k < count; k++)
                    {
                        slots.Add(new Slot
                        {
                            start = fillStart + k * step,
                            dur = step,
                            vel = Mathf.Clamp(baseVel - 4 + (int)Math.Round(10.0 * k / Math.Max(1, count - 1)), 1, 127),
                            pitch = Fold(run[k], ceiling, floor),
                            beatInBar = -1, fill = true,
                        });
                    }
                }
                n = slots.Count;
            }

            // ---- 5. dynamics (J6) and skips (J5)
            for (int i = 0; i < n; i++)
            {
                var sl = slots[i];
                int vel = sl.vel;
                double dur = sl.dur;
                if (s.jazzDynamics && !sl.fill)
                {
                    bool weak = !IsStrong(sl.beatInBar, beatsPerBar);
                    int baseVel = slots[0].vel;
                    vel = baseVel + (weak ? 6 : -3) + (int)Math.Round((R(i, SVel) - 0.5) * 6.0);
                    dur = sl.dur * 0.95;   // legato, a hair before the next attack
                }
                vel = Mathf.Clamp(vel, 1, 127);

                bool skip = !sl.fill && i >= 1 && i < n && s.skips > 0f &&
                            !(s.twoFeelBars > 0 && sl.bar < s.twoFeelBars) &&
                            R(i, SSkip) < s.skips;
                if (skip)
                {
                    double gStart = sl.start - 1.0 / 3.0;
                    var pv = result.Count > 0 ? result[result.Count - 1] : default;
                    if (result.Count > 0 && gStart > pv.Start + 0.25)
                    {
                        // the previous note stops for the ghosted pickup (same pitch: the rake)
                        result[result.Count - 1] = new PlannedNote(pv.Start, gStart - pv.Start, pv.Pitch, pv.Velocity);
                        result.Add(new PlannedNote(gStart, 1.0 / 3.0 * 0.8, pv.Pitch,
                            Mathf.Clamp((int)Math.Round(vel * 0.5), 1, 127), ghost: true));
                    }
                }
                result.Add(new PlannedNote(sl.start, dur, sl.pitch, vel));
            }
            return result;
        }

        // ---- helpers -------------------------------------------------------

        static bool IsStrong(double beatInBar, int beatsPerBar)
        {
            if (beatInBar < 0) return false;
            if (Math.Abs(beatInBar) < Eps) return true;
            return beatsPerBar >= 4 && Math.Abs(beatInBar - 2.0) < Eps;
        }

        static bool[] PcSet(NoteName[] pcs)
        {
            var set = new bool[12];
            foreach (var pc in pcs) set[(int)pc] = true;
            return set;
        }

        /// <summary>Next pitch strictly in <paramref name="dir"/> whose class is in the set.</summary>
        static int ToneToward(int from, int dir, bool[] set)
        {
            for (int i = 1; i <= 12; i++)
            {
                int m = from + dir * i;
                if (set[((m % 12) + 12) % 12]) return m;
            }
            return from + dir;
        }

        /// <summary>A scale step (1–3 semitones) in <paramref name="dir"/>; chromatic if none.</summary>
        static int Step(int from, int dir, bool[] scale)
        {
            for (int i = 1; i <= 3; i++)
            {
                int m = from + dir * i;
                if (scale[((m % 12) + 12) % 12]) return m;
            }
            return from + dir;
        }

        static int NearestPc(int pc, int reference)
        {
            int rel = ((reference - pc) % 12 + 12) % 12;
            int below = reference - rel;
            int above = below + 12;
            return (reference - below) <= (above - reference) ? below : above;
        }

        static int Fold(int note, int ceiling, int floor)
        {
            while (note > ceiling && note - 12 >= 0) note -= 12;
            while (note < floor && note + 12 <= 127 && note + 12 <= ceiling) note += 12;
            return Mathf.Clamp(note, 0, 127);
        }
    }
}
