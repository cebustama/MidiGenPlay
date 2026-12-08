// NORMALIZA-COMPAS-1 — how a grid drum pattern written in one meter is fitted
// to a Part in another meter. Pure (no Unity types), so it is unit-tested and
// can be compiled outside Unity.
//
//   KeepBeats (default): every hit keeps its position in REAL TIME, counted
//     from the bar line. A quarter stays a quarter (two eighths in x/8).
//       - Part bar longer than the pattern bar: the pattern starts again from
//         step 0 (N1). 4/4 on 5/4 = beats 1 2 3 4 1.
//       - Part bar shorter: the pattern is cut at the bar line (N2).
//       - Different beat unit (N3): 4/4 on 6/8 plays its first three quarters.
//     Nothing is stretched or sped up.
//   Stretch (opt-in, N4): the pre-NORMALIZA behaviour, kept verbatim: each
//     active step is placed by its fraction of the bar (4 against 5).
//
// See runtime/SSoT_Composer_Rhythm_Track.md.

using System;

namespace MidiGenPlay.Composition
{
    /// <summary>How a drum pattern is fitted to a Part in another meter.</summary>
    public enum MeterFitMode
    {
        /// <summary>Hits keep their real-time position; repeat from step 0 or cut. Default.</summary>
        KeepBeats = 0,
        /// <summary>Hits keep their fraction of the bar (polyrhythm, e.g. 4 against 5).</summary>
        Stretch = 1,
    }

    public static class DrumMeterFit
    {
        /// <summary>
        /// Steps per Part beat of the fitted pattern. Stretch keeps the source
        /// value. KeepBeats picks the coarsest grid on which every source step
        /// lands exactly (same beat unit =&gt; the source value).
        /// </summary>
        public static int DestinationSubdivisions(
            int srcSubdivisions, int srcBeatUnit, int dstBeatUnit, MeterFitMode mode)
        {
            int sub = Math.Max(1, srcSubdivisions);
            if (mode == MeterFitMode.Stretch) return sub;
            int srcPerWhole = sub * Math.Max(1, srcBeatUnit);
            return srcPerWhole / Gcd(srcPerWhole, Math.Max(1, dstBeatUnit));
        }

        /// <summary>
        /// For every destination step (measure by measure, <paramref name="measures"/>
        /// measures), the absolute source step that sounds there, or -1 for silence.
        /// Source measure m always feeds destination measure m.
        /// </summary>
        /// <param name="srcActive">Whether an absolute source step holds a hit
        /// (must return false out of range). Only Stretch needs it to resolve
        /// collisions exactly like the old code: the last active step wins.</param>
        public static int[] BuildMap(
            int measures,
            int srcBeats, int srcSubdivisions, int srcBeatUnit,
            int dstBeats, int dstBeatUnit,
            MeterFitMode mode,
            Func<int, bool> srcActive,
            out int dstSubdivisions)
        {
            measures = Math.Max(1, measures);
            srcBeats = Math.Max(1, srcBeats);
            dstBeats = Math.Max(1, dstBeats);
            int srcSub = Math.Max(1, srcSubdivisions);
            srcBeatUnit = Math.Max(1, srcBeatUnit);
            dstBeatUnit = Math.Max(1, dstBeatUnit);

            dstSubdivisions = DestinationSubdivisions(srcSub, srcBeatUnit, dstBeatUnit, mode);

            int srcPerMeasure = srcBeats * srcSub;
            int dstPerMeasure = dstBeats * dstSubdivisions;

            var map = new int[measures * dstPerMeasure];
            for (int i = 0; i < map.Length; i++) map[i] = -1;

            if (mode == MeterFitMode.Stretch)
            {
                // Verbatim port of the pre-NORMALIZA mapping (float rounding included).
                int srcTotal = measures * srcPerMeasure;
                for (int sAbs = 0; sAbs < srcTotal; sAbs++)
                {
                    if (srcActive == null || !srcActive(sAbs)) continue;
                    int m = sAbs / srcPerMeasure;
                    int sIn = sAbs - m * srcPerMeasure;
                    double frac = (double)sIn / srcPerMeasure;
                    int dstIn = (int)Math.Round((double)(float)(frac * dstPerMeasure));
                    if (dstIn < 0) dstIn = 0;
                    if (dstIn > dstPerMeasure - 1) dstIn = dstPerMeasure - 1;
                    map[m * dstPerMeasure + dstIn] = sAbs;
                }
                return map;
            }

            // KeepBeats: one source step lasts `ratio` destination steps (an
            // exact integer by construction of dstSubdivisions).
            int ratio = (dstSubdivisions * dstBeatUnit) / (srcSub * srcBeatUnit);
            if (ratio < 1) ratio = 1;

            for (int m = 0; m < measures; m++)
                for (int d = 0; d < dstPerMeasure; d++)
                {
                    if (d % ratio != 0) continue;
                    int sIn = (d / ratio) % srcPerMeasure; // N1: back to step 0
                    map[m * dstPerMeasure + d] = m * srcPerMeasure + sIn;
                }
            return map;
        }

        private static int Gcd(int a, int b)
        {
            while (b != 0) { int t = a % b; a = b; b = t; }
            return Math.Max(1, a);
        }
    }
}
