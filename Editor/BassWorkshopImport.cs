#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using MidiGenPlay;
using MidiGenPlay.Composition;
using UnityEngine;
using static MidiGenPlay.Composition.BasslineCardConfigSO;

/// <summary>
/// MGP-BASS-PHRASE-1 — the pure half of the Taller de bajo importer (D15=A).
/// Turns a saved workshop version — the "Copiar para la carta" JSON, a TB1 code
/// (<c>TB1:</c> + base64 of the controls JSON) or the raw controls JSON — into
/// one normalized <see cref="Version"/>, and diffs it against a bass card and,
/// optionally, a rhythm card. No asset access here: the window resolves the
/// pattern GUID and the fill palette and does the writing (normalize → preview
/// → apply). The TB1 → card mapping is a port of the page's cardOf().
/// </summary>
public static class BassWorkshopImport
{
    // ---------- wire formats ----------

    [Serializable] public class CardJson
    {
        public string version, from;
        public float tempoBpm;
        public int measures;
        public RhythmJson rhythm;
        public BassJson bass;
    }

    [Serializable] public class RhythmJson
    {
        public string pattern, patternGuid, fillPalette;
        public int fillEveryNMeasures, lastMeasuresAsFill, trackSeed;
        public bool crashAfterFill;
        public float accentContrast, proceduralFillWeight;
    }

    [Serializable] public class BassJson
    {
        public string progression, chordExpression, arpeggioRate, accentFollow, accentFillMode, phraseStyle, phraseDeadNotes;
        public float accentThreshold;
        public int accentMaxAttacksPerBar, accentVelocityBoost, accentOffVelocityCut, phraseSeed;
        public bool phraseFollowSnare, phraseAnticipation;
    }

    /// <summary>The page's controls (TB1 payload). Selects and numbers are strings, checkboxes bools.</summary>
    [Serializable] public class Snapshot
    {
        public string M, pat, bpm, meas, every, src, seed, contrast, prog, fig, mode, fillm, thr, cap, boost, cut, style, bseed;
        public bool last, crash, snare, dead, antic;
    }

    /// <summary>What «Copiar código» and «Copiar enlace» actually encode: {name, s: controls}.</summary>
    [Serializable] public class Wrapped
    {
        public string name;
        public Snapshot s;
    }

    // ---------- the normalized version ----------

    public enum FillSource { Both, LibraryOnly, ProceduralOnly }

    public class Version
    {
        public string name = "", origin = "";
        public float tempoBpm; public int measures; public string progression = "";
        // rhythm
        public string patternName = "", patternGuid = "";
        public int fillEveryNMeasures, lastMeasuresAsFill, rhythmTrackSeed;
        public bool crashAfterFill;
        public float accentContrast, proceduralFillWeight;
        public FillSource fills;
        // bass
        public ChordExpressionType chordExpression = ChordExpressionType.Block;
        public ArpeggioRate arpeggioRate = ArpeggioRate.Eighth;
        public AccentFollowMode accentFollow;
        public float accentThreshold = .6f;
        public int accentMaxAttacksPerBar = 4, accentVelocityBoost = 16, accentOffVelocityCut = 8;
        public AccentFillMode accentFillMode;
        public PhraseStyle phraseStyle;
        public bool phraseFollowSnare, phraseAnticipation = true;
        public PhraseDeadNotes phraseDeadNotes;
        public int phraseSeed;
        public List<string> warnings = new List<string>();
    }

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Normalize: accepts "TB1:…", the card JSON or the controls JSON.
    /// Throws FormatException with a readable message.</summary>
    public static Version Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new FormatException("Nada que importar: pega un código TB1 o el JSON de «Copiar para la carta».");
        string t = text.Trim();
        var link = System.Text.RegularExpressions.Regex.Match(t, @"[#&]tb1=([A-Za-z0-9_-]+)");
        if (link.Success)
        {
            // «Copiar enlace»: https://…#tb1=<base64url of {name, s}>
            string b64 = link.Groups[1].Value.Replace('-', '+').Replace('_', '/');
            b64 = b64.PadRight(b64.Length + (4 - b64.Length % 4) % 4, '=');
            try { t = Encoding.UTF8.GetString(Convert.FromBase64String(b64)); }
            catch (Exception) { throw new FormatException("El enlace del taller no trae un código válido."); }
        }
        else if (t.StartsWith("TB1:", StringComparison.Ordinal))
        {
            string b64 = t.Substring(4).Replace("\n", "").Replace("\r", "").Replace(" ", "");
            try { t = Encoding.UTF8.GetString(Convert.FromBase64String(b64)); }
            catch (Exception) { throw new FormatException("El código TB1 no es base64 válido."); }
        }
        t = t.Trim();
        if (!t.StartsWith("{")) throw new FormatException("No es un código TB1, un enlace del taller ni un JSON.");
        if (t.Contains("\"rhythm\"") || t.Contains("\"bass\""))
            return FromCard(JsonUtility.FromJson<CardJson>(t));
        if (System.Text.RegularExpressions.Regex.IsMatch(t, "\"s\"\\s*:\\s*\\{"))
        {
            // The page's TB1 code and link carry {name, s: controls}.
            var w = JsonUtility.FromJson<Wrapped>(t);
            if (w?.s == null || string.IsNullOrEmpty(w.s.M) && string.IsNullOrEmpty(w.s.pat))
                throw new FormatException("El código no trae los controles del taller.");
            var v = FromSnapshot(w.s);
            v.name = w.name ?? "";
            return v;
        }
        if (t.Contains("\"pat\""))
            return FromSnapshot(JsonUtility.FromJson<Snapshot>(t));
        throw new FormatException("El JSON no tiene ni «rhythm»/«bass» (Copiar para la carta) ni los controles del taller (TB1).");
    }

    public static Version FromCard(CardJson c)
    {
        var v = new Version { name = c.version ?? "", origin = "JSON «Copiar para la carta»", tempoBpm = c.tempoBpm, measures = c.measures };
        if (c.rhythm != null)
        {
            var r = c.rhythm;
            v.patternName = r.pattern ?? ""; v.patternGuid = r.patternGuid ?? "";
            v.fillEveryNMeasures = r.fillEveryNMeasures; v.lastMeasuresAsFill = r.lastMeasuresAsFill;
            v.crashAfterFill = r.crashAfterFill; v.accentContrast = r.accentContrast;
            v.proceduralFillWeight = r.proceduralFillWeight; v.rhythmTrackSeed = r.trackSeed;
            bool noPalette = (r.fillPalette ?? "").Contains("ninguna");
            v.fills = noPalette ? FillSource.ProceduralOnly : r.proceduralFillWeight <= 0 ? FillSource.LibraryOnly : FillSource.Both;
        }
        if (c.bass != null)
        {
            var b = c.bass;
            v.progression = b.progression ?? "";
            v.chordExpression = Enum<ChordExpressionType>(b.chordExpression, ChordExpressionType.Block, v, "chordExpression");
            v.arpeggioRate = Enum<ArpeggioRate>(b.arpeggioRate, ArpeggioRate.Eighth, v, "arpeggioRate");
            v.accentFollow = Enum<AccentFollowMode>(b.accentFollow, AccentFollowMode.Off, v, "accentFollow");
            v.accentFillMode = Enum<AccentFillMode>(b.accentFillMode, AccentFillMode.Gap, v, "accentFillMode");
            v.phraseStyle = Enum<PhraseStyle>(b.phraseStyle, PhraseStyle.Rock, v, "phraseStyle");
            v.phraseDeadNotes = Enum<PhraseDeadNotes>(b.phraseDeadNotes, PhraseDeadNotes.Off, v, "phraseDeadNotes");
            v.accentThreshold = b.accentThreshold; v.accentMaxAttacksPerBar = b.accentMaxAttacksPerBar;
            v.accentVelocityBoost = b.accentVelocityBoost; v.accentOffVelocityCut = b.accentOffVelocityCut;
            v.phraseFollowSnare = b.phraseFollowSnare; v.phraseAnticipation = b.phraseAnticipation; v.phraseSeed = b.phraseSeed;
        }
        if (c.rhythm == null) v.warnings.Add("El JSON no trae «rhythm»: la carta de ritmo no se toca.");
        if (c.bass == null) v.warnings.Add("El JSON no trae «bass»: la carta de bajo no se toca.");
        return Clamp(v);
    }

    /// <summary>Port of the page's cardOf(): controls → card fields.</summary>
    public static Version FromSnapshot(Snapshot s)
    {
        var v = new Version { origin = "código TB1 (controles del taller)" };
        v.tempoBpm = F(s.bpm); v.measures = I(s.meas);
        v.patternGuid = s.pat ?? ""; v.patternName = s.pat ?? "";
        v.progression = s.prog ?? "";
        v.fillEveryNMeasures = I(s.every); v.lastMeasuresAsFill = s.last ? 1 : 0; v.crashAfterFill = s.crash;
        v.accentContrast = F(s.contrast); v.rhythmTrackSeed = I(s.seed);
        v.fills = s.src == "lib" ? FillSource.LibraryOnly : s.src == "proc" ? FillSource.ProceduralOnly : FillSource.Both;
        v.proceduralFillWeight = s.src == "lib" ? 0 : 1;
        switch (s.fig)
        {
            case "p8": v.chordExpression = ChordExpressionType.ArpeggioUp; v.arpeggioRate = ArpeggioRate.Eighth; break;
            case "p16": v.chordExpression = ChordExpressionType.ArpeggioUp; v.arpeggioRate = ArpeggioRate.Sixteenth; break;
            case "p4": v.chordExpression = ChordExpressionType.ArpeggioUp; v.arpeggioRate = ArpeggioRate.PerBeat; break;
            default: v.chordExpression = ChordExpressionType.Block; v.arpeggioRate = ArpeggioRate.Eighth; break;
        }
        v.accentFollow = s.M == "A" ? AccentFollowMode.Off : s.M == "C" ? AccentFollowMode.Phrases
            : s.mode == "reinforce" ? AccentFollowMode.Reinforce : AccentFollowMode.Attacks;
        v.accentThreshold = F(s.thr, .6f); v.accentMaxAttacksPerBar = I(s.cap, 4);
        v.accentVelocityBoost = I(s.boost, 16); v.accentOffVelocityCut = I(s.cut, 8);
        v.accentFillMode = s.fillm == "follow" ? AccentFillMode.Follow : AccentFillMode.Gap;
        v.phraseStyle = s.style == "pop" ? PhraseStyle.Pop : s.style == "funk" ? PhraseStyle.Funk
            : s.style == "ballad" ? PhraseStyle.Ballad : PhraseStyle.Rock;
        v.phraseFollowSnare = s.snare; v.phraseDeadNotes = s.dead ? PhraseDeadNotes.Snare : PhraseDeadNotes.Off;
        v.phraseAnticipation = s.antic; v.phraseSeed = I(s.bseed);
        return Clamp(v);
    }

    static Version Clamp(Version v)
    {
        float t = Mathf.Clamp(v.accentThreshold, .05f, 1f);
        if (!Mathf.Approximately(t, v.accentThreshold)) v.warnings.Add($"accentThreshold {v.accentThreshold} fuera de 0,05–1: queda en {t}.");
        v.accentThreshold = t;
        v.accentMaxAttacksPerBar = Mathf.Clamp(v.accentMaxAttacksPerBar, 0, 16);
        v.accentVelocityBoost = Mathf.Clamp(v.accentVelocityBoost, 0, 64);
        v.accentOffVelocityCut = Mathf.Clamp(v.accentOffVelocityCut, 0, 64);
        v.accentContrast = Mathf.Clamp01(v.accentContrast);
        v.proceduralFillWeight = Mathf.Max(0, v.proceduralFillWeight);
        v.fillEveryNMeasures = Mathf.Max(0, v.fillEveryNMeasures);
        v.lastMeasuresAsFill = Mathf.Max(0, v.lastMeasuresAsFill);
        return v;
    }

    static T Enum<T>(string s, T fallback, Version v, string field) where T : struct
    {
        if (string.IsNullOrEmpty(s)) return fallback;
        if (System.Enum.TryParse<T>(s, out var r)) return r;
        v.warnings.Add($"{field} = «{s}» no existe en esta versión de MidiGenPlay: queda {fallback}.");
        return fallback;
    }

    static float F(string s, float d = 0) => float.TryParse(s, NumberStyles.Float, Inv, out var x) ? x : d;
    static int I(string s, int d = 0) =>
        int.TryParse(s, NumberStyles.Integer, Inv, out var x) ? x
        : double.TryParse(s, NumberStyles.Float, Inv, out var y) ? (int)y : d;

    // ---------- preview (diff) and apply ----------

    public struct Change
    {
        public string card;    // "bass" / "rhythm" / "info"
        public string field;
        public string before, after;
        public bool Differs => before != after;
    }

    static string S(object o) => o == null ? "(nada)" : o is float f ? f.ToString("0.###", Inv) : o.ToString();

    public static List<Change> DiffBass(BasslineCardConfigSO c, Version v)
    {
        var l = new List<Change>();
        void Add(string f, object a, object b) => l.Add(new Change { card = "bass", field = f, before = S(a), after = S(b) });
        Add("chordExpression", c.chordExpression, v.chordExpression);
        Add("arpeggioRate", c.arpeggioRate, v.arpeggioRate);
        Add("accentFollow", c.accentFollow, v.accentFollow);
        Add("accentThreshold", c.accentThreshold, v.accentThreshold);
        Add("accentMaxAttacksPerBar", c.accentMaxAttacksPerBar, v.accentMaxAttacksPerBar);
        Add("accentVelocityBoost", c.accentVelocityBoost, v.accentVelocityBoost);
        Add("accentOffVelocityCut", c.accentOffVelocityCut, v.accentOffVelocityCut);
        Add("accentFillMode", c.accentFillMode, v.accentFillMode);
        Add("phraseStyle", c.phraseStyle, v.phraseStyle);
        Add("phraseFollowSnare", c.phraseFollowSnare, v.phraseFollowSnare);
        Add("phraseDeadNotes", c.phraseDeadNotes, v.phraseDeadNotes);
        Add("phraseAnticipation", c.phraseAnticipation, v.phraseAnticipation);
        Add("phraseSeed", c.phraseSeed, v.phraseSeed);
        return l;
    }

    public static void ApplyBass(BasslineCardConfigSO c, Version v)
    {
        c.chordExpression = v.chordExpression; c.arpeggioRate = v.arpeggioRate;
        c.accentFollow = v.accentFollow; c.accentThreshold = v.accentThreshold;
        c.accentMaxAttacksPerBar = v.accentMaxAttacksPerBar; c.accentVelocityBoost = v.accentVelocityBoost;
        c.accentOffVelocityCut = v.accentOffVelocityCut; c.accentFillMode = v.accentFillMode;
        c.phraseStyle = v.phraseStyle; c.phraseFollowSnare = v.phraseFollowSnare;
        c.phraseDeadNotes = v.phraseDeadNotes; c.phraseAnticipation = v.phraseAnticipation; c.phraseSeed = v.phraseSeed;
    }

    /// <summary><paramref name="pattern"/> = the asset the GUID resolved to (null = leave
    /// patternOverride as is); <paramref name="palette"/> = the fill palette to use
    /// when the version uses Music Lab fills (null with ProceduralOnly = clear it).</summary>
    public static List<Change> DiffRhythm(RhythmCardConfigSO c, Version v, DrumPatternData pattern, DrumPatternPaletteSO palette)
    {
        var l = new List<Change>();
        void Add(string f, object a, object b) => l.Add(new Change { card = "rhythm", field = f, before = S(a), after = S(b) });
        if (pattern != null) Add("patternOverride", c.patternOverride ? c.patternOverride.name : null, pattern.name);
        Add("fillEveryNMeasures", c.fillEveryNMeasures, v.fillEveryNMeasures);
        Add("lastMeasuresAsFill", c.lastMeasuresAsFill, v.lastMeasuresAsFill);
        Add("crashAfterFill", c.crashAfterFill, v.crashAfterFill);
        Add("accentContrast", c.accentContrast, v.accentContrast);
        Add("proceduralFillWeight", c.proceduralFillWeight, v.proceduralFillWeight);
        var newPal = PaletteFor(v, palette);
        Add("fillPalette", c.fillPalette ? c.fillPalette.name : null, newPal ? newPal.name : null);
        return l;
    }

    public static DrumPatternPaletteSO PaletteFor(Version v, DrumPatternPaletteSO chosen) =>
        v.fills == FillSource.ProceduralOnly ? null : chosen;

    public static void ApplyRhythm(RhythmCardConfigSO c, Version v, DrumPatternData pattern, DrumPatternPaletteSO palette)
    {
        if (pattern != null) c.patternOverride = pattern;
        c.fillEveryNMeasures = v.fillEveryNMeasures; c.lastMeasuresAsFill = v.lastMeasuresAsFill;
        c.crashAfterFill = v.crashAfterFill; c.accentContrast = v.accentContrast;
        c.proceduralFillWeight = v.proceduralFillWeight; c.fillPalette = PaletteFor(v, palette);
    }

    /// <summary>What the version carries that no card owns (shown, never applied).</summary>
    public static List<Change> Info(Version v) => new List<Change>
    {
        new Change { card = "info", field = "tempo", after = v.tempoBpm > 0 ? v.tempoBpm.ToString("0.#", Inv) + " bpm" : "—" },
        new Change { card = "info", field = "compases", after = v.measures > 0 ? v.measures.ToString(Inv) : "—" },
        new Change { card = "info", field = "progresión", after = string.IsNullOrEmpty(v.progression) ? "—" : v.progression },
        new Change { card = "info", field = "trackSeed del ritmo", after = v.rhythmTrackSeed.ToString(Inv) },
    };
}
#endif
