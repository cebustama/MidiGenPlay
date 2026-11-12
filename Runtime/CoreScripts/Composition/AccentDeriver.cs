using System.Collections.Generic;
using Melanchall.DryWetMidi.Standards;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-DRUM-ACCENT-1 (D1=A) — derives accents from a published onset
    /// surface. Pure and RNG-free.
    ///
    /// Rule: group onsets by instant; the instant's weight is the MAX over its
    /// hits of <c>InstrumentWeight(instrument) × (velocity / 127)²</c>, clamped to
    /// 0..1. The square (Music Lab §3, perceived-loudness curve, unverified)
    /// keeps a ghost snare below a normal closed hat. MAX, not sum: a sum would
    /// reward dense instants and flatten syncopation. Suggested consumer
    /// threshold: <see cref="StrongThreshold"/>. Metric position is deliberately NOT a term (see
    /// <see cref="MidiGenerator.AccentPoint"/>). Output is sorted by beat.
    ///
    /// The instrument weights are the "who speaks loudest in a kit" table
    /// (kick/snare/crash high, hats low); reviewed by Music Lab in
    /// Documentation~/research/2026-11-12_biblioteca_fills_music_lab.md.
    /// </summary>
    public static class AccentDeriver
    {
        /// <summary>Instants closer than this (in beats) are the same instant.</summary>
        public const double SameInstantEpsilon = 1e-6;

        /// <summary>Suggested "this is an accent" threshold for consumers (Music Lab §3).</summary>
        public const float StrongThreshold = 0.6f;

        public static List<MidiGenerator.AccentPoint> FromOnsets(
            IReadOnlyList<MidiGenerator.RhythmOnset> onsets)
        {
            var result = new List<MidiGenerator.AccentPoint>();
            if (onsets == null || onsets.Count == 0) return result;

            // Defensive sort copy: published onsets are already beat-sorted,
            // but this seam must not depend on it.
            var sorted = new List<MidiGenerator.RhythmOnset>(onsets);
            sorted.Sort((a, b) => a.beat.CompareTo(b.beat));

            double curBeat = sorted[0].beat;
            float curW = 0f;
            bool open = false;

            foreach (var o in sorted)
            {
                float v = Mathf.Clamp(o.velocity, 0, 127) / 127f;
                float w = Mathf.Clamp01(InstrumentWeight(o.instrument) * v * v);

                if (open && System.Math.Abs(o.beat - curBeat) <= SameInstantEpsilon)
                {
                    if (w > curW) curW = w;
                    continue;
                }

                if (open)
                    result.Add(new MidiGenerator.AccentPoint { beat = curBeat, weight = curW });

                curBeat = o.beat;
                curW = w;
                open = true;
            }

            if (open)
                result.Add(new MidiGenerator.AccentPoint { beat = curBeat, weight = curW });

            return result;
        }

        /// <summary>
        /// MGP-BASS-ACCENT-1 (D4=B): marks, in place, the accents that lie
        /// inside a fill window [measure·bpb + startBeat, (measure+1)·bpb).
        /// Pure; a null or empty choice list is a no-op.
        /// </summary>
        public static void MarkFills(
            List<MidiGenerator.AccentPoint> accents,
            IReadOnlyList<DrumFillPlanner.FillChoice> fills,
            int beatsPerBar)
        {
            if (accents == null || fills == null || fills.Count == 0) return;
            int bpb = Mathf.Max(1, beatsPerBar);
            for (int i = 0; i < accents.Count; i++)
            {
                var a = accents[i];
                foreach (var f in fills)
                {
                    double from = f.measure * (double)bpb + f.startBeat;
                    double to = (f.measure + 1) * (double)bpb;
                    if (a.beat >= from - SameInstantEpsilon && a.beat < to - SameInstantEpsilon)
                    {
                        a.isFill = true;
                        accents[i] = a;
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// How much an instrument "speaks" in the kit, independent of velocity.
        /// Kick/snare/crash carry the groove's emphasis; hats and shakers are
        /// the time-keeping carpet.
        /// </summary>
        public static float InstrumentWeight(GeneralMidiPercussion p)
        {
            switch (p)
            {
                case GeneralMidiPercussion.AcousticBassDrum:
                case GeneralMidiPercussion.BassDrum1:
                case GeneralMidiPercussion.AcousticSnare:
                case GeneralMidiPercussion.ElectricSnare:
                case GeneralMidiPercussion.CrashCymbal1:
                case GeneralMidiPercussion.CrashCymbal2:
                case GeneralMidiPercussion.HandClap:
                    return 1.0f;

                case GeneralMidiPercussion.ChineseCymbal:
                    return 0.9f;

                case GeneralMidiPercussion.LowFloorTom:
                case GeneralMidiPercussion.HighFloorTom:
                    return 0.85f;

                case GeneralMidiPercussion.LowTom:
                case GeneralMidiPercussion.LowMidTom:
                case GeneralMidiPercussion.HiMidTom:
                    return 0.75f;

                case GeneralMidiPercussion.HighTom:
                    return 0.7f;

                case GeneralMidiPercussion.SplashCymbal:
                case GeneralMidiPercussion.SideStick:
                case GeneralMidiPercussion.RideBell:
                case GeneralMidiPercussion.HiBongo:
                case GeneralMidiPercussion.LowBongo:
                case GeneralMidiPercussion.MuteHiConga:
                case GeneralMidiPercussion.OpenHiConga:
                case GeneralMidiPercussion.LowConga:
                case GeneralMidiPercussion.HighTimbale:
                case GeneralMidiPercussion.LowTimbale:
                case GeneralMidiPercussion.Cowbell:
                case GeneralMidiPercussion.Claves:
                case GeneralMidiPercussion.HighAgogo:
                case GeneralMidiPercussion.LowAgogo:
                case GeneralMidiPercussion.HiWoodBlock:
                case GeneralMidiPercussion.LowWoodBlock:
                    return 0.6f;

                case GeneralMidiPercussion.RideCymbal1:
                case GeneralMidiPercussion.RideCymbal2:
                case GeneralMidiPercussion.OpenHiHat:
                    return 0.5f;

                case GeneralMidiPercussion.ClosedHiHat:
                case GeneralMidiPercussion.PedalHiHat:
                    return 0.3f;

                case GeneralMidiPercussion.Tambourine:
                case GeneralMidiPercussion.Cabasa:
                case GeneralMidiPercussion.Maracas:
                    return 0.25f;

                default:
                    return 0.5f;
            }
        }
    }
}
