#if UNITY_EDITOR
// MGP-MEL-SCALE-1 (ESCALAS-1) — figure melodies that sing with five notes of the mode. Pure: needs no assets.
using System;
using System.Collections.Generic;
using System.Linq;
using MidiGenPlay.Composition;
using NUnit.Framework;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;

namespace MidiGenPlay.Tests.Editor
{
    public class MelodyPaletteTests
    {
        private static readonly int[] Ionian = { 0, 2, 4, 5, 7, 9, 11 }, Dorian = { 0, 2, 3, 5, 7, 9, 10 }, Phrygian = { 0, 1, 3, 5, 7, 8, 10 },
            Lydian = { 0, 2, 4, 6, 7, 9, 11 }, Mixolydian = { 0, 2, 4, 5, 7, 9, 10 }, Aeolian = { 0, 2, 3, 5, 7, 8, 10 }, Locrian = { 0, 1, 3, 5, 6, 8, 10 };

        private static int[] Notes(MelodyScale s, int[] mode) => MelodyPalette.For(s, mode)?.ToArray();
        private static int[] Triad(int[] mode, int d) => new[] { 0, 2, 4 }.Select(k => mode[(d + k) % 7]).ToArray();
        /// <summary>One chord per bar, by degree of the mode, with its diatonic triad.</summary>
        private static List<P.Note> Sing(P.Settings s, int seed, IReadOnlyList<int> scale, int[] mode, int[] prog, int bars = 8) =>
            P.Plan(s, seed, bars, scale, (bar, beat) => prog[bar % prog.Length], (bar, beat) => Triad(mode, prog[bar % prog.Length]));
        private static int Semis(IReadOnlyList<int> scale, P.Note n) => P.DegreeToMidi(scale, 0, n.degree) + n.alter;
        private static int Pc(int m) => ((m % 12) + 12) % 12;

        [Test]
        public void EachScale_LivesOnlyInItsModes()
        {
            Assert.That(Notes(MelodyScale.Bati, Ionian), Is.EqualTo(new[] { 0, 4, 5, 7, 11 }));
            foreach (var m in new[] { Dorian, Phrygian, Aeolian }) Assert.That(Notes(MelodyScale.Bati, m), Is.EqualTo(new[] { 0, 3, 5, 7, 10 }));
            foreach (var m in new[] { Lydian, Mixolydian, Locrian }) Assert.That(Notes(MelodyScale.Bati, m), Is.Null);
            foreach (var m in new[] { Ionian, Lydian, Mixolydian }) Assert.That(Notes(MelodyScale.Tizita, m), Is.EqualTo(new[] { 0, 2, 4, 7, 9 }));
            Assert.That(Notes(MelodyScale.Tizita, Aeolian), Is.EqualTo(new[] { 0, 2, 3, 7, 8 }));
            foreach (var m in new[] { Dorian, Phrygian, Locrian }) Assert.That(Notes(MelodyScale.Tizita, m), Is.Null);
            Assert.That(Notes(MelodyScale.Ambassel, Phrygian), Is.EqualTo(new[] { 0, 1, 5, 7, 8 }));
            Assert.That(Notes(MelodyScale.Ambassel, Aeolian), Is.Null);
            Assert.That(Notes(MelodyScale.PartMode, Ionian), Is.Null);
            Assert.That(new P.Settings().scale, Is.EqualTo(MelodyScale.PartMode), "off by default");
            Assert.That(new P.Settings().ruleSpin, Is.False, "off by default");
        }

        [Test]
        public void TheChords_KeepTheTonesThePaletteHas()
        {
            var bati = MelodyPalette.For(MelodyScale.Bati, Ionian);
            int[] Pcs(int modeDegree) => bati.ChordInDegrees(bati.DegreeOfRoot(modeDegree)).Select(d => Pc(P.DegreeToMidi(bati, 0, d))).OrderBy(x => x).ToArray();
            Assert.That(Pcs(0), Is.EqualTo(new[] { 0, 4, 7 }));
            Assert.That(Pcs(3), Is.EqualTo(new[] { 0, 5 }), "F without its A");
            Assert.That(Pcs(4), Is.EqualTo(new[] { 7, 11 }), "G without its D");
            Assert.That(bati[bati.Fifth], Is.EqualTo(7));
            Assert.That(bati[bati.Third], Is.EqualTo(4));
        }

        [Test]
        public void OverDiatonicChords_NoNoteLeavesThePalette_WhateverTheFigure()
        {
            foreach (var (scale, mode) in new[] { (MelodyScale.Bati, Ionian), (MelodyScale.Bati, Aeolian), (MelodyScale.Tizita, Ionian), (MelodyScale.Tizita, Aeolian), (MelodyScale.Ambassel, Phrygian) })
            {
                var five = MelodyPalette.For(scale, mode);
                foreach (P.Figure figure in Enum.GetValues(typeof(P.Figure)))
                {
                    if (figure == P.Figure.Riff) continue;   // a riff colours its pedal by semitones on purpose
                    foreach (P.Ending ending in Enum.GetValues(typeof(P.Ending)))
                        foreach (bool runs in new[] { false, true })
                            for (int seed = 1; seed <= 12; seed++)
                            {
                                var s = new P.Settings { figure = figure, ending = ending, runs = runs ? 1 : 0, runMix = runs, signature = true, form = seed % 2 == 0 ? P.Form.QuestionAnswer : P.Form.Free };
                                var line = Sing(s, seed, five, mode, new[] { 0, 3, 1, 4, 5, 3, 4, 0 });
                                string at = $"{scale} {figure} {ending} runs={runs} seed={seed}";
                                Assert.That(line, Is.Not.Empty, at);
                                Assert.That(line.All(n => five.Has(Semis(five, n))), Is.True, at);
                                for (int i = 0; i < line.Count; i++) Assert.That(line[i].dur, Is.GreaterThan(0), at);
                                if (ending == P.Ending.Home) Assert.That(Pc(Semis(five, line.Last(n => !n.signature))), Is.EqualTo(0), at);
                            }
                }
            }
        }

        [Test]
        public void ABorrowedChord_StillShowsItsColour()
        {
            var bati = MelodyPalette.For(MelodyScale.Bati, Ionian);   // C | Fm: the Ab is not of the mode
            int shown = 0;
            for (int seed = 1; seed <= 40; seed++)
                if (P.Plan(new P.Settings(), seed, 8, bati, (bar, b) => bar % 2 == 0 ? 0 : 3, (bar, b) => bar % 2 == 0 ? new[] { 0, 4, 7 } : new[] { 5, 8, 0 })
                     .Any(n => n.bar % 2 == 1 && Pc(Semis(bati, n)) == 8)) shown++;
            Assert.That(shown, Is.GreaterThan(20));
        }

        [Test]
        public void TheRuleInBati_IsThePagesOne_AndSpins()
        {
            var bati = MelodyPalette.For(MelodyScale.Bati, Ionian);
            int[] Bar(bool spin, int bar) => Sing(new P.Settings { figure = P.Figure.Rule, ruleStep = 2, ruleTurn = false, ruleSpin = spin }, 7, bati, Ionian, new[] { 0 })
                .Where(n => n.bar == bar).Select(n => Semis(bati, n)).ToArray();
            foreach (int bar in new[] { 0, 1, 2, 4, 5, 6 }) Assert.That(Bar(false, bar), Is.EqualTo(new[] { 0, 5, 11, 4, 7 }), "five notes, a count of five: every bar the same");
            Assert.That(Bar(true, 0), Is.EqualTo(new[] { 0, 5, 11, 4, 7 }));
            Assert.That(Bar(true, 1), Is.EqualTo(new[] { 4, 7, 0, 5, 11 }));
            Assert.That(Bar(true, 2), Is.EqualTo(new[] { 5, 11, 4, 7, 0 }));
            Assert.That(Bar(true, 4), Is.EqualTo(new[] { 5, 11, 4, 7, 0 }), "the second phrase starts two steps up");
            Assert.That(Bar(true, 7), Is.EqualTo(new[] { 0 }), "it still comes home");
            Assert.That(Bar(true, 3), Is.EqualTo(new[] { 7 }), "and asks on the 5th");
        }
    }
}
#endif
