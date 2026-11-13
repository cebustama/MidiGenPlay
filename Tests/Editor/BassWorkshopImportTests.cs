using System;
using System.Linq;
using System.Text;
using MidiGenPlay.Composition;
using NUnit.Framework;
using UnityEngine;
using static MidiGenPlay.Composition.BasslineCardConfigSO;

namespace MidiGenPlay.Tests.Editor
{
// MGP-BASS-PHRASE-1 (D15=A) — the pure half of the Taller de bajo importer:
// TB1 code, "Copiar para la carta" JSON and the raw controls normalize to the
// same version; the preview diff and the apply touch only card fields.
public class BassWorkshopImportTests
{
    // The page's controls for a C-mode (phrases) version, as snapshot() writes them.
    private const string Controls =
        "{\"M\":\"C\",\"pat\":\"abc123\",\"bpm\":\"112\",\"meas\":\"8\",\"every\":\"4\",\"src\":\"lib\"," +
        "\"seed\":\"7\",\"contrast\":\"0.35\",\"last\":true,\"crash\":true,\"drumsOn\":true,\"prog\":\"p1\"," +
        "\"fig\":\"p8\",\"mode\":\"attacks\",\"fillm\":\"follow\",\"thr\":\"0.5\",\"cap\":\"3\",\"boost\":\"16\"," +
        "\"cut\":\"8\",\"bvol\":\"80\",\"style\":\"funk\",\"bseed\":\"42\",\"snare\":true,\"dead\":true,\"antic\":false}";

    // What "Copiar para la carta" gives for the same controls (cardOf()).
    private const string Card =
        "{\"version\":\"Funk 42\",\"from\":\"Taller de bajo (TB1)\",\"tempoBpm\":112,\"measures\":8," +
        "\"rhythm\":{\"pattern\":\"Funk 1\",\"patternGuid\":\"abc123\",\"fillEveryNMeasures\":4,\"lastMeasuresAsFill\":1," +
        "\"crashAfterFill\":true,\"accentContrast\":0.35,\"proceduralFillWeight\":0,\"fillPalette\":\"los 13 fills de Music Lab\",\"trackSeed\":7}," +
        "\"bass\":{\"progression\":\"I–V–vi–IV\",\"chordExpression\":\"ArpeggioUp\",\"arpeggioRate\":\"Eighth\"," +
        "\"accentFollow\":\"Phrases\",\"accentThreshold\":0.5,\"accentMaxAttacksPerBar\":3,\"accentVelocityBoost\":16," +
        "\"accentOffVelocityCut\":8,\"accentFillMode\":\"Follow\",\"phraseStyle\":\"Funk\",\"phraseFollowSnare\":true," +
        "\"phraseDeadNotes\":\"Snare\",\"phraseAnticipation\":false,\"phraseSeed\":42}}";

    // What the page's «Copiar código» / «Copiar enlace» really encode: {name, s: controls}.
    private static string Wrapped(string controls) => "{\"name\":\"Funk 42\",\"s\":" + controls + "}";
    private static string Tb1(string json) => "TB1:" + Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
    private static string Link(string json) => "https://claudiobustamante.com/privado/taller-bajo/#tb1=" +
        Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static void AssertSameCardFields(BassWorkshopImport.Version a, BassWorkshopImport.Version b)
    {
        Assert.That(a.chordExpression, Is.EqualTo(b.chordExpression));
        Assert.That(a.arpeggioRate, Is.EqualTo(b.arpeggioRate));
        Assert.That(a.accentFollow, Is.EqualTo(b.accentFollow));
        Assert.That(a.accentThreshold, Is.EqualTo(b.accentThreshold).Within(1e-6));
        Assert.That(a.accentMaxAttacksPerBar, Is.EqualTo(b.accentMaxAttacksPerBar));
        Assert.That(a.accentFillMode, Is.EqualTo(b.accentFillMode));
        Assert.That(a.phraseStyle, Is.EqualTo(b.phraseStyle));
        Assert.That(a.phraseFollowSnare, Is.EqualTo(b.phraseFollowSnare));
        Assert.That(a.phraseDeadNotes, Is.EqualTo(b.phraseDeadNotes));
        Assert.That(a.phraseAnticipation, Is.EqualTo(b.phraseAnticipation));
        Assert.That(a.phraseSeed, Is.EqualTo(b.phraseSeed));
        Assert.That(a.patternGuid, Is.EqualTo(b.patternGuid));
        Assert.That(a.fillEveryNMeasures, Is.EqualTo(b.fillEveryNMeasures));
        Assert.That(a.lastMeasuresAsFill, Is.EqualTo(b.lastMeasuresAsFill));
        Assert.That(a.crashAfterFill, Is.EqualTo(b.crashAfterFill));
        Assert.That(a.accentContrast, Is.EqualTo(b.accentContrast).Within(1e-6));
        Assert.That(a.proceduralFillWeight, Is.EqualTo(b.proceduralFillWeight).Within(1e-6));
        Assert.That(a.fills, Is.EqualTo(b.fills));
    }

    [Test]
    public void Tb1_CardJson_AndRawControls_NormalizeToTheSameVersion()
    {
        var fromTb1 = BassWorkshopImport.Parse(Tb1(Wrapped(Controls)));
        var fromLink = BassWorkshopImport.Parse(Link(Wrapped(Controls)));
        var fromRaw = BassWorkshopImport.Parse(Controls);
        var fromCard = BassWorkshopImport.Parse(Card);
        AssertSameCardFields(fromTb1, fromCard);
        AssertSameCardFields(fromLink, fromCard);
        AssertSameCardFields(fromRaw, fromCard);
        Assert.That(fromTb1.name, Is.EqualTo("Funk 42"));
        Assert.That(fromTb1.tempoBpm, Is.EqualTo(112f));
        Assert.That(fromCard.accentFollow, Is.EqualTo(AccentFollowMode.Phrases));
        Assert.That(fromCard.phraseStyle, Is.EqualTo(PhraseStyle.Funk));
        Assert.That(fromCard.fills, Is.EqualTo(BassWorkshopImport.FillSource.LibraryOnly));
        Assert.That(fromCard.warnings, Is.Empty);
    }

    [Test]
    public void Parse_RejectsGarbage_WithAReadableMessage()
    {
        Assert.Throws<FormatException>(() => BassWorkshopImport.Parse(""));
        Assert.Throws<FormatException>(() => BassWorkshopImport.Parse("TB1:%%%"));
        Assert.Throws<FormatException>(() => BassWorkshopImport.Parse("{\"foo\":1}"));
    }

    [Test]
    public void UnknownEnumValue_Warns_AndFallsBack()
    {
        var v = BassWorkshopImport.Parse(Card.Replace("\"Funk\",\"phraseFollowSnare\"", "\"Disco\",\"phraseFollowSnare\""));
        Assert.That(v.phraseStyle, Is.EqualTo(PhraseStyle.Rock));
        Assert.That(v.warnings.Any(w => w.Contains("phraseStyle")), Is.True);
    }

    [Test]
    public void Diff_ThenApply_WritesOnlyCardFields()
    {
        var v = BassWorkshopImport.Parse(Card);
        var bass = ScriptableObject.CreateInstance<BasslineCardConfigSO>();
        var before = BassWorkshopImport.DiffBass(bass, v);
        Assert.That(before.Count(c => c.Differs), Is.GreaterThan(0));

        BassWorkshopImport.ApplyBass(bass, v);
        Assert.That(BassWorkshopImport.DiffBass(bass, v).Any(c => c.Differs), Is.False, "after apply nothing differs");
        Assert.That(bass.accentFollow, Is.EqualTo(AccentFollowMode.Phrases));
        Assert.That(bass.phraseSeed, Is.EqualTo(42));

        var rhythm = ScriptableObject.CreateInstance<RhythmCardConfigSO>();
        BassWorkshopImport.ApplyRhythm(rhythm, v, null, null);
        Assert.That(rhythm.fillEveryNMeasures, Is.EqualTo(4));
        Assert.That(rhythm.patternOverride, Is.Null, "an unresolved GUID leaves patternOverride as is");
        Assert.That(BassWorkshopImport.DiffRhythm(rhythm, v, null, null).Any(c => c.Differs), Is.False);
    }
}
}
