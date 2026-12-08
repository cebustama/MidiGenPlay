#if UNITY_EDITOR
using System.Text.RegularExpressions;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using MidiGenPlay.Composition;
using ChordQuality = MidiGenPlay.MusicTheory.MusicTheory.ChordQuality;
using ScaleDegree = MidiGenPlay.MusicTheory.MusicTheory.ScaleDegree;

namespace MidiGenPlay.Tests.Editor
{
    /// <summary>
    /// EditMode tests for the v2 chord-quality additions to
    /// <see cref="RomanProgressionParser"/>: Tier A (Major6 / Minor6 /
    /// Dominant7sus4) and Tier B (Dominant9 / Major9 / Minor9). Verifies the new
    /// explicit suffixes parse to the right quality, that an explicit suffix
    /// outranks numeral case, and that the remaining forbidden extensions
    /// (11 / 13 / add9 / 6/9) keep warning-and-downgrading.
    ///
    /// Precondition: the v2 edits to RomanProgressionParser.TryParseQualitySuffix
    /// are applied.
    /// </summary>
    public class RomanProgressionParserTests
    {
        private static List<ParsedChord> Parse(string input, bool inferTriadFromCase = true)
        {
            var parser = new RomanProgressionParser();
            bool ok = parser.TryParse(input, 1f, inferTriadFromCase, out var chords, out var error);
            Assert.IsTrue(ok, $"Parse failed: {error}");
            return chords;
        }

        // -------------------------------------------------------------
        // Tier A — sixths + 7sus4
        // -------------------------------------------------------------

        [Test]
        public void Sixths_And_Sus4Seventh_ParseToExplicitQuality()
        {
            var chords = Parse("I6 – im6 – V7sus4");

            Assert.AreEqual(3, chords.Count);

            Assert.AreEqual(ScaleDegree.Tonic, chords[0].degree);
            Assert.AreEqual(ChordQuality.Major6, chords[0].explicitQuality);

            Assert.AreEqual(ScaleDegree.Tonic, chords[1].degree);
            Assert.AreEqual(ChordQuality.Minor6, chords[1].explicitQuality);

            Assert.AreEqual(ScaleDegree.Dominant, chords[2].degree);
            Assert.AreEqual(ChordQuality.Dominant7sus4, chords[2].explicitQuality);
        }

        [Test]
        public void Minor6_AltSpelling_min6_Parses()
        {
            var chords = Parse("Imin6");
            Assert.AreEqual(ChordQuality.Minor6, chords[0].explicitQuality);
        }

        [Test]
        public void ExplicitSixthSuffix_OutranksNumeralCase()
        {
            var major6 = Parse("vi6");
            Assert.AreEqual(ScaleDegree.Submediant, major6[0].degree);
            Assert.AreEqual(ChordQuality.Major6, major6[0].explicitQuality);

            var minor6 = Parse("vim6");
            Assert.AreEqual(ScaleDegree.Submediant, minor6[0].degree);
            Assert.AreEqual(ChordQuality.Minor6, minor6[0].explicitQuality);
        }

        // -------------------------------------------------------------
        // Tier B — ninths
        // -------------------------------------------------------------

        [Test]
        public void Ninths_ParseToExplicitQuality()
        {
            var chords = Parse("I9 – Imaj9 – iim9");

            Assert.AreEqual(3, chords.Count);
            Assert.AreEqual(ChordQuality.Dominant9, chords[0].explicitQuality);
            Assert.AreEqual(ChordQuality.Major9, chords[1].explicitQuality);

            Assert.AreEqual(ScaleDegree.Supertonic, chords[2].degree);
            Assert.AreEqual(ChordQuality.Minor9, chords[2].explicitQuality);
        }

        [Test]
        public void Ninth_AltSpellings_Parse()
        {
            Assert.AreEqual(ChordQuality.Dominant9, Parse("Idom9")[0].explicitQuality);
            Assert.AreEqual(ChordQuality.Major9, Parse("Ima9")[0].explicitQuality);
            Assert.AreEqual(ChordQuality.Minor9, Parse("Imin9")[0].explicitQuality);
        }

        [Test]
        public void ExplicitNinthSuffix_OutranksNumeralCase()
        {
            // 'vi9' = dominant-ninth on the submediant (suffix wins over the
            // lowercase); the minor-ninth needs the explicit 'm9'.
            var dom9 = Parse("vi9");
            Assert.AreEqual(ScaleDegree.Submediant, dom9[0].degree);
            Assert.AreEqual(ChordQuality.Dominant9, dom9[0].explicitQuality);

            var min9 = Parse("vim9");
            Assert.AreEqual(ChordQuality.Minor9, min9[0].explicitQuality);
        }

        // -------------------------------------------------------------
        // Limit — 11/13/add9/6-9 stay OUT (warn-and-downgrade)
        // -------------------------------------------------------------

        [Test]
        public void RemainingExtensions_StillRejected_WarnAndDowngrade()
        {
            var parser = new RomanProgressionParser();

            // case-inference OFF so an unrecognized suffix leaves quality null,
            // which is the clean signal that it was not in the alphabet.

            LogAssert.Expect(LogType.Warning,
                new Regex(@"Unrecognized chord quality suffix '11'"));
            Assert.IsTrue(parser.TryParse("I11", 1f, false, out var c11, out _));
            Assert.IsNull(c11[0].explicitQuality);

            LogAssert.Expect(LogType.Warning,
                new Regex(@"Unrecognized chord quality suffix '13'"));
            Assert.IsTrue(parser.TryParse("I13", 1f, false, out var c13, out _));
            Assert.IsNull(c13[0].explicitQuality);

            LogAssert.Expect(LogType.Warning,
                new Regex(@"Unrecognized chord quality suffix 'add9'"));
            Assert.IsTrue(parser.TryParse("Iadd9", 1f, false, out var cAdd9, out _));
            Assert.IsNull(cAdd9[0].explicitQuality);

            // bare 9 is now allowed, but 6/9 must remain forbidden.
            LogAssert.Expect(LogType.Warning,
                new Regex(@"Unrecognized chord quality suffix '6/9'"));
            Assert.IsTrue(parser.TryParse("I6/9", 1f, false, out var c69, out _));
            Assert.IsNull(c69[0].explicitQuality);
        }

        // -------------------------------------------------------------
        // PARSER-M7-1 — a capital "M" means major
        // -------------------------------------------------------------

        private static ChordQuality? SuffixQuality(string token)
        {
            var parser = new RomanProgressionParser();
            // case-inference OFF: an unrecognized suffix leaves the quality null.
            Assert.IsTrue(parser.TryParse(token, 1f, false, out var c, out var error), error);
            return c[0].explicitQuality;
        }

        [Test]
        public void CapitalM_IsMajor_LowercaseM_IsMinor()
        {
            Assert.AreEqual(ChordQuality.Major7, SuffixQuality("IM7"));
            Assert.AreEqual(ChordQuality.Major7, SuffixQuality("IVM7"));
            Assert.AreEqual(ChordQuality.Major7, SuffixQuality("ivM7"), "the suffix outranks the numeral's case");
            Assert.AreEqual(ChordQuality.Minor7, SuffixQuality("Im7"));
            Assert.AreEqual(ChordQuality.Minor7, SuffixQuality("iim7"));

            Assert.AreEqual(ChordQuality.Major9, SuffixQuality("IM9"));
            Assert.AreEqual(ChordQuality.Minor9, SuffixQuality("Im9"));
            Assert.AreEqual(ChordQuality.Major6, SuffixQuality("IM6"));
            Assert.AreEqual(ChordQuality.Minor6, SuffixQuality("Im6"));
            Assert.AreEqual(ChordQuality.Major, SuffixQuality("iiM"));
            Assert.AreEqual(ChordQuality.Minor, SuffixQuality("IIm"));
        }

        [Test]
        public void MajorSeventh_Words_StayCaseInsensitive()
        {
            foreach (var t in new[] { "Imaj7", "IMaj7", "IMAJ7", "Ima7", "IMa7", "IΔ7", "I∆7" })
                Assert.AreEqual(ChordQuality.Major7, SuffixQuality(t), t);
            foreach (var t in new[] { "Imin7", "IMin7", "IMIN7" })
                Assert.AreEqual(ChordQuality.Minor7, SuffixQuality(t), t);
        }

        [Test]
        public void MinorMajorSeventh_ReducesToMinorTriad_WithWarning()
        {
            foreach (var t in new[] { "imM7", "immaj7", "imMaj7", "imm7", "iminmaj7", "ImM7" })
            {
                LogAssert.Expect(LogType.Warning, new Regex("minor-major seventh"));
                Assert.AreEqual(ChordQuality.Minor, SuffixQuality(t), t);
            }
        }

        [Test]
        public void CapitalM_BeforeAnUnsupportedExtension_IsRejected_NotReadAsMinor()
        {
            // Before PARSER-M7-1, "IM11" was lowered to "m11" and read as Minor11.
            LogAssert.Expect(LogType.Warning,
                new Regex(@"Unrecognized chord quality suffix 'M11'"));
            Assert.IsNull(SuffixQuality("IM11"));
            Assert.AreEqual(ChordQuality.Minor11, SuffixQuality("im11"));
        }

        [Test]
        public void EveryOtherSuffix_ReadsAsBefore()
        {
            var expected = new (string suffix, ChordQuality q)[]
            {
                ("maj", ChordQuality.Major), ("ma", ChordQuality.Major),
                ("m", ChordQuality.Minor), ("min", ChordQuality.Minor), ("mi", ChordQuality.Minor),
                ("dim", ChordQuality.Diminished), ("o", ChordQuality.Diminished), ("°", ChordQuality.Diminished),
                ("aug", ChordQuality.Augmented), ("+", ChordQuality.Augmented),
                ("7", ChordQuality.Dominant7), ("dom7", ChordQuality.Dominant7),
                ("maj7", ChordQuality.Major7), ("ma7", ChordQuality.Major7), ("m7+", ChordQuality.Major7),
                ("m7", ChordQuality.Minor7), ("min7", ChordQuality.Minor7),
                ("ø", ChordQuality.HalfDiminished7), ("ø7", ChordQuality.HalfDiminished7),
                ("m7b5", ChordQuality.HalfDiminished7),
                ("dim7", ChordQuality.Diminished7), ("o7", ChordQuality.Diminished7), ("°7", ChordQuality.Diminished7),
                ("sus2", ChordQuality.Sus2), ("sus4", ChordQuality.Sus4), ("sus", ChordQuality.Sus4),
                ("6", ChordQuality.Major6), ("m6", ChordQuality.Minor6), ("min6", ChordQuality.Minor6),
                ("7sus4", ChordQuality.Dominant7sus4),
                ("9", ChordQuality.Dominant9), ("dom9", ChordQuality.Dominant9),
                ("maj9", ChordQuality.Major9), ("ma9", ChordQuality.Major9),
                ("m9", ChordQuality.Minor9), ("min9", ChordQuality.Minor9),
                ("m11", ChordQuality.Minor11), ("min11", ChordQuality.Minor11),
            };
            foreach (var (suffix, q) in expected)
                Assert.AreEqual(q, SuffixQuality("I" + suffix), suffix);
        }

        // -------------------------------------------------------------
        // EDITOR-CASE-1 — caseHint capture
        // -------------------------------------------------------------

        [Test]
        public void CaseHint_CapturedForEveryToken_RegardlessOfMode()
        {
            // inferTriadFromCase = false (auto-diatonic path): the case is
            // no longer converted to an explicit quality, but the hint must
            // travel on ParsedChord so the resolver can honor it.
            var chords = Parse("I – v – Iv", inferTriadFromCase: false);

            Assert.AreEqual(RomanCaseHint.Upper, chords[0].caseHint);
            Assert.AreEqual(RomanCaseHint.Lower, chords[1].caseHint);
            Assert.AreEqual(RomanCaseHint.Mixed, chords[2].caseHint);

            Assert.IsNull(chords[0].explicitQuality,
                "Auto path: case must NOT become an explicit quality.");
            Assert.IsNull(chords[1].explicitQuality);
            Assert.IsNull(chords[2].explicitQuality);
        }

        [Test]
        public void CaseHint_NoneMode_LegacyBehaviorUnchanged()
        {
            // inferTriadFromCase = true (AutoDiatonicMode.None): case is
            // still promoted to an explicit triad, exactly as before —
            // AND the hint is populated on top.
            var chords = Parse("ii – V", inferTriadFromCase: true);

            Assert.AreEqual(ChordQuality.Minor, chords[0].explicitQuality);
            Assert.AreEqual(RomanCaseHint.Lower, chords[0].caseHint);
            Assert.AreEqual(ChordQuality.Major, chords[1].explicitQuality);
            Assert.AreEqual(RomanCaseHint.Upper, chords[1].caseHint);
        }

        [Test]
        public void CaseHint_SuffixStillWins_HintStaysInformational()
        {
            // "iv7" carries both a lower case and an explicit suffix. The
            // suffix alphabet is CASE-BLIND and authoritative: bare "7" is
            // Dominant7 regardless of the numeral's case ("ivm7" is the m7
            // spelling). The hint is captured but stays informational.
            var chords = Parse("iv7", inferTriadFromCase: false);

            Assert.AreEqual(ChordQuality.Dominant7, chords[0].explicitQuality);
            Assert.AreEqual(RomanCaseHint.Lower, chords[0].caseHint);
        }

        [Test]
        public void CaseHint_Rests_AreNone()
        {
            var chords = Parse("I – R", inferTriadFromCase: false);
            Assert.IsTrue(chords[1].isRest);
            Assert.AreEqual(RomanCaseHint.None, chords[1].caseHint);
        }
    }
}
#endif