#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using MidiGenPlay.Composition;
using UnityEngine;
using P = MidiGenPlay.Composition.MelodyFigurePlanner;

/// <summary>
/// MGP-MEL-FIGURE-1 (D-MELFIG-9=A) — the pure half of the Taller de melodías
/// importer. Turns a TM1 code (<c>TM1:</c> + base64 of the page state), the
/// «Copiar para la carta» JSON (<c>melodiaPropuesta</c>) or the raw melody JSON
/// into a normalized <see cref="Version"/>, diffs it against a melody card and
/// renders a degree preview with the page's own scale and progression. No asset
/// access: the window does the writing (normalize → preview → apply).
/// Voice, tonic, BPM, scale and progression are information only: in the game
/// the part owns them (D-MELFIG-3/4).
/// </summary>
public static class MelodyWorkshopImport
{
    // ---------- wire formats (field names = the page's) ----------

    /// <summary>The page's «Melodía nueva» state (MEL_DEF defaults, so missing fields default).</summary>
    [Serializable] public class Mel
    {
        public int tonica = 60, bpm = 100, compases = 8, frase = 4, semilla = 7, periodo = 8;
        public string escala = "Mayor (jónico)", progresion = "I–V–vi–IV", figura = "Zig-zag",
                      direccion = "sube", alTope = "rebota", ritmo = "celdas", pedal = "tonica";
        public float sube = 2, baja = 1, rango = 1.5f, densidad = 0.45f, sincopa = 0.3f, silencios = 0.1f,
                     swing = 0, variacion = 0.1f, repetir = 0.05f, crescendo = 0.5f;
        public bool postSalto = true, acordeFuerte = true, cadencia = true, firma = true;
    }

    [Serializable] class State { public int v; public Mel mel; public string modo; public bool melHoy, vozHoy; }
    [Serializable] class Card { public Mel melodiaPropuesta; }

    // ---------- the page's tables (preview only) ----------

    public static readonly Dictionary<string, int[]> Scales = new Dictionary<string, int[]>
    {
        { "Mayor (jónico)", new[] { 0, 2, 4, 5, 7, 9, 11 } }, { "Menor natural (eólico)", new[] { 0, 2, 3, 5, 7, 8, 10 } },
        { "Dórico", new[] { 0, 2, 3, 5, 7, 9, 10 } }, { "Frigio", new[] { 0, 1, 3, 5, 7, 8, 10 } },
        { "Lidio", new[] { 0, 2, 4, 6, 7, 9, 11 } }, { "Mixolidio", new[] { 0, 2, 4, 5, 7, 9, 10 } },
        { "Locrio", new[] { 0, 1, 3, 5, 6, 8, 10 } },
        { "Menor armónica", new[] { 0, 2, 3, 5, 7, 8, 11 } }, { "Menor melódica", new[] { 0, 2, 3, 5, 7, 9, 11 } },
        { "Frigio dominante", new[] { 0, 1, 4, 5, 7, 8, 10 } }, { "Húngara menor", new[] { 0, 2, 3, 6, 7, 8, 11 } },
        { "Pentatónica mayor", new[] { 0, 2, 4, 7, 9 } }, { "Pentatónica menor", new[] { 0, 3, 5, 7, 10 } },
        { "Blues", new[] { 0, 3, 5, 6, 7, 10 } }, { "Hirajoshi", new[] { 0, 2, 3, 7, 8 } },
        { "Tonos enteros", new[] { 0, 2, 4, 6, 8, 10 } },
    };

    static readonly string[] InGame =
        { "Mayor (jónico)", "Menor natural (eólico)", "Dórico", "Frigio", "Lidio", "Mixolidio", "Locrio" };

    public static readonly Dictionary<string, int[]> Progressions = new Dictionary<string, int[]>
    {
        { "I–V–vi–IV", new[] { 0, 4, 5, 3 } }, { "I–vi–IV–V", new[] { 0, 5, 3, 4 } }, { "I–IV–V–I", new[] { 0, 3, 4, 0 } },
        { "i–VI–III–VII", new[] { 0, 5, 2, 6 } }, { "ii–V–I–I", new[] { 1, 4, 0, 0 } }, { "Pedal (solo I)", new[] { 0, 0, 0, 0 } },
    };

    // ---------- the normalized version ----------

    public class Version
    {
        public string origin = "";
        public Mel mel = new Mel();
        public P.Settings settings = new P.Settings();
        public int seed = 7;
        public bool isRiseUp;
        public List<string> warnings = new List<string>();
    }

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Normalize: accepts "TM1:…", the «Copiar para la carta» JSON or the raw melody JSON.
    /// Throws FormatException with a readable message.</summary>
    public static Version Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new FormatException("Nada que importar: pega un código TM1 o el JSON de «Copiar para la carta».");
        string t = text.Trim(), origin;
        if (t.StartsWith("TM1:", StringComparison.Ordinal))
        {
            string b64 = t.Substring(4).Replace("\n", "").Replace("\r", "").Replace(" ", "");
            try { t = Encoding.UTF8.GetString(Convert.FromBase64String(b64)); }
            catch (Exception) { throw new FormatException("El código TM1 no es base64 válido."); }
            origin = "código TM1";
        }
        else origin = "JSON";
        t = t.Trim();
        if (!t.StartsWith("{")) throw new FormatException("No es un código TM1 ni un JSON del Taller de melodías.");

        Mel mel; bool melHoy = false;
        if (t.Contains("\"melodiaPropuesta\""))
        {
            mel = JsonUtility.FromJson<Card>(t)?.melodiaPropuesta;
            origin = "«Copiar para la carta»";
        }
        else if (System.Text.RegularExpressions.Regex.IsMatch(t, "\"mel\"\\s*:\\s*\\{"))
        {
            var st = JsonUtility.FromJson<State>(t);
            mel = st?.mel; melHoy = st != null && st.melHoy;
        }
        else if (t.Contains("\"figura\"")) mel = JsonUtility.FromJson<Mel>(t);
        else throw new FormatException("El JSON no trae una melodía del taller (falta «mel», «melodiaPropuesta» o «figura»).");
        if (mel == null) throw new FormatException("El JSON no trae una melodía del taller.");

        var v = new Version { origin = origin, mel = mel, seed = mel.semilla };
        v.isRiseUp = melHoy || mel.figura == "Rise Up (exacto)";
        if (v.isRiseUp)
            v.warnings.Add("La versión tiene seleccionado «Rise Up (exacto)»: es el patrón MelodyPattern_RiseUp que el juego ya toca. " +
                           "No hay nada que importar; en el taller elige «Melodía nueva» y copia de nuevo.");
        v.settings = ToSettings(mel, v.warnings);
        if (!Scales.ContainsKey(mel.escala))
            v.warnings.Add($"Escala «{mel.escala}» desconocida: la vista previa usa la mayor.");
        else if (Array.IndexOf(InGame, mel.escala) < 0)
            v.warnings.Add($"La escala «{mel.escala}» no existe en el juego: allí manda la tonalidad de la parte (ver ARRANQUE_tonalidades_nuevas.md).");
        return v;
    }

    public static P.Settings ToSettings(Mel m, List<string> warnings)
    {
        var s = new P.Settings
        {
            up = (int)Math.Round(m.sube), down = (int)Math.Round(m.baja), range = m.rango,
            direction = m.direccion switch
            {
                "baja" => P.Direction.Down, "arco" => P.Direction.Arch, "valle" => P.Direction.Valley, _ => P.Direction.Up,
            },
            atTop = m.alTope == "octava" ? P.AtTop.Octave : P.AtTop.Bounce,
            rhythm = m.ritmo == "riseup" ? P.RhythmMode.RiseUp : P.RhythmMode.Cells,
            density = m.densidad, syncopation = m.sincopa, rests = m.silencios, swing = m.swing,
            variation = m.variacion, repeat = m.repetir, crescendo = m.crescendo,
            postLeap = m.postSalto, chordOnStrong = m.acordeFuerte, cadence = m.cadencia, signature = m.firma,
            phraseBars = m.frase, period = m.periodo,
            pedal = m.pedal == "quinta" ? P.PedalAnchor.Fifth : P.PedalAnchor.Tonic,
        };
        // float → double: keep the page's decimal (0.45f widens to 0.449999…; the page has 0.45).
        s.range = Dec(m.rango); s.density = Dec(m.densidad); s.syncopation = Dec(m.sincopa); s.rests = Dec(m.silencios);
        s.swing = Dec(m.swing); s.variation = Dec(m.variacion); s.repeat = Dec(m.repetir); s.crescendo = Dec(m.crescendo);
        switch (m.figura)
        {
            case "Escalera": s.figure = P.Figure.Staircase; break;
            case "Zig-zag": s.figure = P.Figure.ZigZag; break;
            case "Saltos": s.figure = P.Figure.Leaps; break;
            case "Ola": s.figure = P.Figure.Wave; break;
            case "Pedal": s.figure = P.Figure.Pedal; break;
            case "Secuencia": s.figure = P.Figure.Sequence; break;
            case "Paseo": s.figure = P.Figure.Walk; break;
            case "Rise Up (exacto)": break;
            default: warnings?.Add($"Figura «{m.figura}» desconocida: se deja Zig-zag."); break;
        }
        return s;
    }

    static double Dec(float f) => double.Parse(f.ToString("R", Inv), Inv);

    // ---------- diff / apply ----------

    public struct Change
    {
        public string field, before, after;
        public bool Differs => before != after;
    }

    static string F(object o) => o is double d ? d.ToString("0.###", Inv) : o is bool b ? (b ? "sí" : "no") : o?.ToString() ?? "—";

    static IEnumerable<(string name, object val)> Fields(P.Settings s, int seed, MelodyCardConfigSO.MelodyMode mode)
    {
        yield return ("melodyMode", mode);
        yield return ("figureSeed", seed);
        yield return ("figure", s.figure); yield return ("up", s.up); yield return ("down", s.down);
        yield return ("range", s.range); yield return ("direction", s.direction); yield return ("atTop", s.atTop);
        yield return ("rhythm", s.rhythm); yield return ("density", s.density); yield return ("syncopation", s.syncopation);
        yield return ("rests", s.rests); yield return ("swing", s.swing); yield return ("variation", s.variation);
        yield return ("postLeap", s.postLeap); yield return ("chordOnStrong", s.chordOnStrong); yield return ("cadence", s.cadence);
        yield return ("repeat", s.repeat); yield return ("crescendo", s.crescendo); yield return ("signature", s.signature);
        yield return ("phraseBars", s.phraseBars); yield return ("period", s.period); yield return ("pedal", s.pedal);
    }

    public static List<Change> Diff(MelodyCardConfigSO card, Version v)
    {
        var before = Fields(card.figureSettings ?? new P.Settings(), card.figureSeed, card.melodyMode).ToList();
        var after = Fields(v.settings, v.seed, MelodyCardConfigSO.MelodyMode.Figure).ToList();
        return before.Zip(after, (b, a) => new Change { field = a.name, before = F(b.val), after = F(a.val) }).ToList();
    }

    public static void Apply(MelodyCardConfigSO card, Version v)
    {
        if (v.isRiseUp) throw new InvalidOperationException("Rise Up (exacto) no se importa.");
        card.melodyMode = MelodyCardConfigSO.MelodyMode.Figure;
        card.figureSettings = v.settings.Clone();
        card.figureSeed = v.seed;
    }

    /// <summary>What the game ignores (the part owns it).</summary>
    public static IEnumerable<Change> Info(Version v)
    {
        var m = v.mel;
        yield return new Change { field = "Tónica", after = $"{m.tonica} (en el juego: la de la parte)" };
        yield return new Change { field = "Escala", after = $"{m.escala} (en el juego: la tonalidad de la parte)" };
        yield return new Change { field = "Acordes", after = $"{m.progresion} (en el juego: la progresión compartida)" };
        yield return new Change { field = "BPM", after = $"{m.bpm} (en el juego: el de la canción)" };
        yield return new Change { field = "Compases", after = $"{m.compases} (en el juego: los de la parte)" };
        yield return new Change { field = "Voz y sílabas", after = "no se importan (son de ALWTTT, ARRANQUE_estilos_de_voz.md)" };
    }

    // ---------- preview ----------

    /// <summary>The melody as the page plans it (its scale, progression and bar count),
    /// one line per bar: degree (1 = tonic; ' and , = octave up / down) and duration in beats.</summary>
    public static List<string> Preview(Version v)
    {
        var scale = Scales.TryGetValue(v.mel.escala, out var sc) ? sc : Scales["Mayor (jónico)"];
        var prog = Progressions.TryGetValue(v.mel.progresion, out var pg) ? pg : Progressions["I–V–vi–IV"];
        var notes = P.Plan(v.settings.Clone(), v.seed, Math.Max(1, v.mel.compases), scale, (bar, beat) => prog[bar % prog.Length]);
        var lines = new List<string>();
        for (int bar = 0; bar < Math.Max(1, v.mel.compases); bar++)
        {
            var parts = notes.Where(n => n.bar == bar).Select(n => DegreeLabel(n.degree, scale.Length) + "·" + n.dur.ToString("0.##", Inv) + (n.signature ? "*" : ""));
            lines.Add($"c{bar + 1,-3} {string.Join("  ", parts)}");
        }
        lines.Add($"{notes.Count} notas · * = firma");
        return lines;
    }

    public static string DegreeLabel(int g, int L)
    {
        int oct = P.FloorDiv(g, L), k = ((g % L) + L) % L;
        return (k + 1) + (oct > 0 ? new string('\'', oct) : oct < 0 ? new string(',', -oct) : "");
    }
}
#endif
