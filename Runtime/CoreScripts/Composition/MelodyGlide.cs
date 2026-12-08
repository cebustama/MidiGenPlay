using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-MEL-GLIDE-1 (opt-in): portamento for a melody rendered by figure —
    /// a note starts bent toward the pitch of the note before it and slides
    /// to its own pitch (the ribbon / glide of a monophonic synth lead).
    /// Every note keeps its note-on, so a synth that ignores pitch bend
    /// plays the melody exactly as written. Off (default) = byte-identical.
    /// </summary>
    [Serializable]
    public class MelodyGlideSettings
    {
        public enum GlideMode
        {
            Off = 0,
            /// <summary>Only notes the planner marked as slurred.</summary>
            Slurred = 1,
            /// <summary>Notes that start right where the previous one ends
            /// (gap &lt;= connectGapBeats).</summary>
            Connected = 2,
            /// <summary>Every note after the first, whatever the gap.</summary>
            All = 3,
        }

        [Tooltip("Off (default) = byte-identical. Slurred = only slurred notes. " +
                 "Connected = notes that start where the previous one ends. " +
                 "All = every note after the first.")]
        public GlideMode mode = GlideMode.Off;

        [Tooltip("How long the slide lasts, in beats.")]
        [Range(0.02f, 1f)] public float timeBeats = 0.15f;

        [Tooltip("The slide never takes more than this fraction of the note.")]
        [Range(0.1f, 1f)] public float maxNoteFraction = 0.5f;

        [Tooltip("Connected mode: largest silence (beats) between two notes " +
                 "that still counts as connected.")]
        [Range(0f, 1f)] public float connectGapBeats = 0.1f;

        [Tooltip("Leaps wider than this (semitones) do not glide. Leaps wider " +
                 "than the bend range (2 semitones) start from the edge of " +
                 "the range: a scoop into the note, not the whole leap.")]
        [Range(1, 24)] public int maxIntervalSemitones = 12;

        public bool IsActive => mode != GlideMode.Off;
    }

    /// <summary>MGP-MEL-GLIDE-1: pure planner. No rng, no state, beats in,
    /// beats out; the composer converts to ticks.</summary>
    public static class MelodyGlidePlanner
    {
        public readonly struct Glide
        {
            /// <summary>Index of the gliding note in the input list.</summary>
            public readonly int note;
            public readonly double startBeat, endBeat;
            /// <summary>Channel detune at the note's onset, in semitones from
            /// center (negative = starts below). Ends on center.</summary>
            public readonly double fromSemitones;

            public Glide(int note, double startBeat, double endBeat,
                double fromSemitones)
            {
                this.note = note;
                this.startBeat = startBeat;
                this.endBeat = endBeat;
                this.fromSemitones = fromSemitones;
            }
        }

        /// <param name="notes">(beat, dur, midi) as emitted; any order.</param>
        /// <param name="slur">Parallel to <paramref name="notes"/>; null =
        /// no note is slurred.</param>
        public static List<Glide> Plan(
            IReadOnlyList<(double beat, double dur, int midi)> notes,
            IReadOnlyList<bool> slur,
            MelodyGlideSettings s,
            int rangeSemitones = PitchBendWriter.DefaultRangeSemitones)
        {
            var glides = new List<Glide>();
            if (notes == null || notes.Count < 2 || s == null || !s.IsActive)
                return glides;

            int range = Math.Max(1, rangeSemitones);
            // Time order, stable (ties keep input order).
            var order = new int[notes.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, (a, b) =>
            {
                int c = notes[a].beat.CompareTo(notes[b].beat);
                return c != 0 ? c : a.CompareTo(b);
            });

            const double Eps = 1e-6;
            double lastGlideEnd = double.NegativeInfinity;
            for (int k = 1; k < order.Length; k++)
            {
                int i = order[k], p = order[k - 1];
                var cur = notes[i];
                var prev = notes[p];
                int interval = prev.midi - cur.midi;
                if (interval == 0) continue;
                if (Math.Abs(interval) > Math.Max(1, s.maxIntervalSemitones))
                    continue;

                double prevEnd = prev.beat + prev.dur;
                double gap = cur.beat - prevEnd;
                // Pitch bend is channel state: never bend while the previous
                // note still sounds (it would be detuned too).
                if (gap < -Eps) continue;
                // ...nor while the previous glide is still moving.
                if (cur.beat < lastGlideEnd - Eps) continue;

                bool eligible =
                    s.mode == MelodyGlideSettings.GlideMode.All ||
                    (s.mode == MelodyGlideSettings.GlideMode.Slurred &&
                        slur != null && i < slur.Count && slur[i]) ||
                    (s.mode == MelodyGlideSettings.GlideMode.Connected &&
                        gap <= s.connectGapBeats + Eps);
                if (!eligible) continue;

                double len = Math.Min(s.timeBeats,
                    cur.dur * Math.Min(1f, Math.Max(0f, s.maxNoteFraction)));
                if (len <= Eps) continue;

                double from = Math.Max(-range, Math.Min(range, interval));
                glides.Add(new Glide(i, cur.beat, cur.beat + len, from));
                lastGlideEnd = cur.beat + len;
            }
            return glides;
        }
    }
}
