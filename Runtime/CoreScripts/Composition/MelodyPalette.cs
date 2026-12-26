using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace MidiGenPlay.Composition
{
    /// <summary>MGP-MEL-SCALE-1 (ESCALAS-1): the notes a figure melody sings with.</summary>
    public enum MelodyScale
    {
        /// <summary>The seven notes of the part's mode (default): byte-identical.</summary>
        PartMode = 0,
        /// <summary>1 3 4 5 7 of the mode: C E F G B in Ionian; C Eb F G Bb (the minor pentatonic) in Dorian, Aeolian and Phrygian.</summary>
        Bati = 1,
        /// <summary>1 2 3 5 6 of the mode: C D E G A (the major pentatonic) in Ionian, Lydian and Mixolydian; C D Eb G Ab in Aeolian.</summary>
        Tizita = 2,
        /// <summary>1 2 4 5 6 of the mode: C Db F G Ab, in Phrygian.</summary>
        Ambassel = 3,
    }

    /// <summary>
    /// MGP-MEL-SCALE-1 — some of the seven notes of a mode, as a scale for <see cref="MelodyFigurePlanner"/>.
    /// The line moves by its steps, and the chords keep being read in the seven degrees of the mode: a tone
    /// the palette lacks is not a foreign note, it is just not sung. Tempered versions of the Ethiopian qeñet
    /// (research/2026-12-22-escalas-etiopes). Pure.
    /// </summary>
    public sealed class MelodyPalette : IReadOnlyList<int>
    {
        private readonly int[] _notes;      // semitones from the tonic
        private readonly int[] _degrees;    // the same notes, as degrees of the mode
        /// <summary>The seven notes of the mode it comes from.</summary>
        public IReadOnlyList<int> Mode { get; }

        private MelodyPalette(IReadOnlyList<int> mode, int[] degrees)
        {
            Mode = mode; _degrees = degrees; _notes = degrees.Select(d => mode[d]).ToArray();
        }

        public int Count => _notes.Length;
        public int this[int i] => _notes[i];
        public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)_notes).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>The palette in that mode, or null when the scale does not exist there (the melody then sings
        /// the seven notes): it never brings in a note from outside the mode.</summary>
        public static MelodyPalette For(MelodyScale scale, IReadOnlyList<int> mode)
        {
            if (mode == null || mode.Count != 7) return null;
            int[] degrees; int[][] shapes;
            switch (scale)
            {
                case MelodyScale.Bati: degrees = new[] { 0, 2, 3, 4, 6 }; shapes = new[] { new[] { 0, 4, 5, 7, 11 }, new[] { 0, 3, 5, 7, 10 } }; break;
                case MelodyScale.Tizita: degrees = new[] { 0, 1, 2, 4, 5 }; shapes = new[] { new[] { 0, 2, 4, 7, 9 }, new[] { 0, 2, 3, 7, 8 } }; break;
                case MelodyScale.Ambassel: degrees = new[] { 0, 1, 3, 4, 5 }; shapes = new[] { new[] { 0, 1, 5, 7, 8 } }; break;
                default: return null;
            }
            var palette = new MelodyPalette(mode, degrees);
            return shapes.Any(s => s.SequenceEqual(palette._notes)) ? palette : null;
        }

        /// <summary>Where the 5th of the key is. Every palette has it.</summary>
        public int Fifth => Array.IndexOf(_degrees, 4);
        /// <summary>Where the 3rd of the key is; without one (ambassel), the 4th.</summary>
        public int Third => Array.IndexOf(_degrees, _degrees.Contains(2) ? 2 : 3);

        public bool Has(int pc) => _notes.Contains(((pc % 12) + 12) % 12);

        /// <summary>The tones of a chord that the palette can sing; all of them when it can sing none.</summary>
        public int[] Singable(int[] pcs)
        {
            var own = pcs.Where(Has).ToArray();
            return own.Length > 0 ? own : pcs;
        }

        /// <summary>The palette's degree for a chord whose root is <paramref name="modeDegree"/>: its root, or its
        /// 3rd, or its 5th, the first one the palette has.</summary>
        public int DegreeOfRoot(int modeDegree)
        {
            foreach (int step in new[] { 0, 2, 4, 6 })
            {
                int i = Array.IndexOf(_degrees, (((modeDegree + step) % 7) + 7) % 7);
                if (i >= 0) return i;
            }
            return 0;
        }

        /// <summary>The triad of the mode on that note, without the tones the palette lacks.</summary>
        public int[] ChordInDegrees(int degree)
        {
            int k = ((degree % Count) + Count) % Count;
            var tones = new List<int>();
            foreach (int step in new[] { 0, 2, 4 })
            {
                int d = _degrees[k] + step, i = Array.IndexOf(_degrees, d % 7);
                if (i >= 0) tones.Add(degree - k + i + (d >= 7 ? Count : 0));
            }
            return tones.ToArray();
        }
    }
}
