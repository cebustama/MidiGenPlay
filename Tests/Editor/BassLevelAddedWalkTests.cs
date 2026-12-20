using MidiGenPlay.Composition;
using NUnit.Framework;
using DwmNoteName = Melanchall.DryWetMidi.MusicTheory.NoteName;

namespace MidiGenPlay.Tests.Editor
{
    /// <summary>
    /// BAJO-NIVELES-1 (2026-12-20): on a chord the harmonic level added, the bass's
    /// chord-tone walk keeps the root and the triad tones in the scale.
    /// </summary>
    public class BassLevelAddedWalkTests
    {
        static readonly DwmNoteName[] EMinor =
        {
            DwmNoteName.E, DwmNoteName.FSharp, DwmNoteName.G, DwmNoteName.A,
            DwmNoteName.B, DwmNoteName.C, DwmNoteName.D,
        };

        [Test]
        public void HalfDiminished_DropsTheFlatFifth()
        {
            // Em7♭5 = E G B♭ D
            var t = BassTrackComposer.InScaleWalkTones(
                new[] { DwmNoteName.E, DwmNoteName.G, DwmNoteName.ASharp, DwmNoteName.D }, EMinor);
            CollectionAssert.AreEqual(new[] { DwmNoteName.E, DwmNoteName.G }, t);
        }

        [Test]
        public void SecondaryDominant_DropsTheRaisedThird_NeverReachesTheSeventh()
        {
            // A7 = A C♯ E G: the 7th must not slide into the walk
            var t = BassTrackComposer.InScaleWalkTones(
                new[] { DwmNoteName.A, DwmNoteName.CSharp, DwmNoteName.E, DwmNoteName.G }, EMinor);
            CollectionAssert.AreEqual(new[] { DwmNoteName.A, DwmNoteName.E }, t);
        }

        [Test]
        public void ChromaticRoot_Stays()
        {
            // A♯°7 = A♯ C♯ E G: the passing root is the ornament
            var t = BassTrackComposer.InScaleWalkTones(
                new[] { DwmNoteName.ASharp, DwmNoteName.CSharp, DwmNoteName.E, DwmNoteName.G }, EMinor);
            CollectionAssert.AreEqual(new[] { DwmNoteName.ASharp, DwmNoteName.E }, t);
        }

        [Test]
        public void DiatonicTriad_Unchanged()
        {
            // G7 = G B D F: in E minor F is out, but it is the 7th, outside the walk anyway
            var t = BassTrackComposer.InScaleWalkTones(
                new[] { DwmNoteName.G, DwmNoteName.B, DwmNoteName.D, DwmNoteName.F }, EMinor);
            CollectionAssert.AreEqual(new[] { DwmNoteName.G, DwmNoteName.B, DwmNoteName.D }, t);
        }
    }
}
