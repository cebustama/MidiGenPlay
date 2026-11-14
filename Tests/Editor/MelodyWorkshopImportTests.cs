#if UNITY_EDITOR
// MGP-MEL-FIGURE-1 (D-MELFIG-9) — the pure half of the Taller de melodías importer.
using System;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using MidiGenPlay.Composition;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;

namespace MidiGenPlay.Tests.Editor
{
    public class MelodyWorkshopImportTests
    {
        const string Mel = "{\"tonica\":62,\"escala\":\"Dórico\",\"progresion\":\"i–VI–III–VII\",\"bpm\":110,\"compases\":8,\"frase\":2," +
            "\"figura\":\"Ola\",\"sube\":3,\"baja\":2,\"rango\":1.25,\"direccion\":\"arco\",\"alTope\":\"octava\",\"ritmo\":\"celdas\"," +
            "\"densidad\":0.45,\"sincopa\":0.3,\"silencios\":0.15,\"swing\":0.35,\"variacion\":0.1,\"postSalto\":false," +
            "\"acordeFuerte\":true,\"cadencia\":true,\"repetir\":0.05,\"crescendo\":0.5,\"firma\":false,\"semilla\":4321,\"periodo\":6,\"pedal\":\"quinta\"}";

        // What the page's codigo() does: 'TM1:' + btoa(utf8(JSON.stringify(estado()))).
        static string Tm1(string json) => "TM1:" + Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        static string State(string mel, bool melHoy = false) =>
            "{\"v\":1,\"mel\":" + mel + ",\"modo\":\"Pop\",\"voz\":{\"looseness\":0.2},\"texto\":\"\",\"melHoy\":" + (melHoy ? "true" : "false") + ",\"vozHoy\":false}";

        static void AssertMel(MelodyWorkshopImport.Version v)
        {
            var s = v.settings;
            Assert.AreEqual(P.Figure.Wave, s.figure);
            Assert.AreEqual(3, s.up); Assert.AreEqual(2, s.down);
            Assert.AreEqual(1.25, s.range, 0); Assert.AreEqual(P.Direction.Arch, s.direction);
            Assert.AreEqual(P.AtTop.Octave, s.atTop); Assert.AreEqual(P.RhythmMode.Cells, s.rhythm);
            Assert.AreEqual(0.45, s.density, 0, "the page's decimal, not the float widening");
            Assert.AreEqual(0.15, s.rests, 0); Assert.AreEqual(0.35, s.swing, 0);
            Assert.IsFalse(s.postLeap); Assert.IsFalse(s.signature); Assert.IsTrue(s.cadence);
            Assert.AreEqual(2, s.phraseBars); Assert.AreEqual(6, s.period); Assert.AreEqual(P.PedalAnchor.Fifth, s.pedal);
            Assert.AreEqual(4321, v.seed);
            Assert.IsFalse(v.isRiseUp);
        }

        [Test] public void Parses_Tm1Code() { var v = MelodyWorkshopImport.Parse(Tm1(State(Mel))); AssertMel(v); Assert.AreEqual("código TM1", v.origin); }

        [Test] public void Parses_CardJson() => AssertMel(MelodyWorkshopImport.Parse(
            "{\"_nota\":\"x\",\"VoiceProfileSO\":{\"looseness\":0.1},\"melodiaPropuesta\":" + Mel + ",\"segundaVoz\":null}"));

        [Test] public void Parses_RawMelodyJson() => AssertMel(MelodyWorkshopImport.Parse(Mel));

        [Test]
        public void MissingFields_TakeThePageDefaults()
        {
            var v = MelodyWorkshopImport.Parse("{\"figura\":\"Escalera\"}");
            Assert.AreEqual(P.Figure.Staircase, v.settings.figure);
            Assert.AreEqual(7, v.seed); Assert.AreEqual(0.45, v.settings.density, 0); Assert.IsTrue(v.settings.signature);
        }

        [Test]
        public void RiseUp_IsFlagged_AndCannotBeApplied()
        {
            var v = MelodyWorkshopImport.Parse(Tm1(State(Mel, melHoy: true)));
            Assert.IsTrue(v.isRiseUp);
            Assert.IsTrue(v.warnings.Any(w => w.Contains("Rise Up")));
            var card = ScriptableObject.CreateInstance<MelodyCardConfigSO>();
            Assert.Throws<InvalidOperationException>(() => MelodyWorkshopImport.Apply(card, v));
        }

        [Test]
        public void ScaleNotInTheGame_IsWarned()
        {
            var v = MelodyWorkshopImport.Parse("{\"figura\":\"Paseo\",\"escala\":\"Blues\"}");
            Assert.IsTrue(v.warnings.Any(w => w.Contains("Blues")));
        }

        [Test]
        public void Garbage_ThrowsReadableFormatException()
        {
            Assert.Throws<FormatException>(() => MelodyWorkshopImport.Parse(""));
            Assert.Throws<FormatException>(() => MelodyWorkshopImport.Parse("TM1:%%%"));
            Assert.Throws<FormatException>(() => MelodyWorkshopImport.Parse("hola"));
            Assert.Throws<FormatException>(() => MelodyWorkshopImport.Parse("{\"bass\":{}}"));
        }

        [Test]
        public void Apply_TurnsFigureModeOn_AndDiffGoesQuiet()
        {
            var card = ScriptableObject.CreateInstance<MelodyCardConfigSO>();
            var v = MelodyWorkshopImport.Parse(Mel);
            Assert.IsTrue(MelodyWorkshopImport.Diff(card, v).Any(c => c.field == "melodyMode" && c.Differs));
            MelodyWorkshopImport.Apply(card, v);
            Assert.AreEqual(MelodyCardConfigSO.MelodyMode.Figure, card.melodyMode);
            Assert.AreEqual(4321, card.figureSeed);
            Assert.IsFalse(MelodyWorkshopImport.Diff(card, v).Any(c => c.Differs));
            Assert.AreNotSame(v.settings, card.figureSettings, "the card gets its own copy");
        }

        [Test]
        public void Preview_HasOneLinePerBar_PlusTotal()
        {
            var lines = MelodyWorkshopImport.Preview(MelodyWorkshopImport.Parse(Mel));
            Assert.AreEqual(9, lines.Count);
            StringAssert.StartsWith("c1", lines[0]);
        }

        [Test]
        public void DegreeLabel_MarksOctaves()
        {
            Assert.AreEqual("1", MelodyWorkshopImport.DegreeLabel(0, 7));
            Assert.AreEqual("2'", MelodyWorkshopImport.DegreeLabel(8, 7));
            Assert.AreEqual("7,", MelodyWorkshopImport.DegreeLabel(-1, 7));
        }
    }
}
#endif
