#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MidiGenPlay;
using MidiGenPlay.Composition;
using UnityEditor;
using UnityEngine;

/// <summary>
/// MGP-BASS-PHRASE-1 (D15=A / D16=A) — "MidiGenPlay/Bass/Import Bass Workshop Version…".
/// Paste a version saved in the Taller de bajo (TB1 code, "Copiar para la carta"
/// JSON or the raw controls JSON), pick the bass card and optionally the rhythm
/// card, then Normalize → Preview (field-by-field diff) → Apply. Apply writes to
/// the chosen cards (undoable) or to NEW copies named after the version; nothing
/// is written before the button. Tempo, measures, progression and the rhythm
/// trackSeed are shown as information only: no card owns them.
/// </summary>
public class BassWorkshopImportWindow : EditorWindow
{
    const string PrefPalette = "MidiGenPlay.BassWorkshopImport.FillPalette";

    [SerializeField] string _text = "";
    [SerializeField] BasslineCardConfigSO _bass;
    [SerializeField] RhythmCardConfigSO _rhythm;
    [SerializeField] DrumPatternPaletteSO _palette;
    [SerializeField] bool _asCopy;

    BassWorkshopImport.Version _v;
    DrumPatternData _pattern;
    List<BassWorkshopImport.Change> _diff = new List<BassWorkshopImport.Change>();
    string _status = "";
    Vector2 _scroll, _textScroll;

    [MenuItem("MidiGenPlay/Bass/Import Bass Workshop Version…")]
    public static void Open()
    {
        var w = GetWindow<BassWorkshopImportWindow>("Bass Workshop Import");
        w.minSize = new Vector2(520f, 520f);
    }

    void OnEnable()
    {
        if (_palette == null)
        {
            var guid = EditorPrefs.GetString(PrefPalette, "");
            if (!string.IsNullOrEmpty(guid))
                _palette = AssetDatabase.LoadAssetAtPath<DrumPatternPaletteSO>(AssetDatabase.GUIDToAssetPath(guid));
        }
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("1 · Pega la versión del Taller de bajo", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Código TB1 («Copiar código»), enlace («Copiar enlace»), JSON de «Copiar para la carta» o el JSON de los controles.", MessageType.None);
        _textScroll = EditorGUILayout.BeginScrollView(_textScroll, GUILayout.Height(90));
        EditorGUI.BeginChangeCheck();
        _text = EditorGUILayout.TextArea(_text, GUILayout.ExpandHeight(true));
        if (EditorGUI.EndChangeCheck()) Invalidate();
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("2 · Cartas", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        _bass = (BasslineCardConfigSO)EditorGUILayout.ObjectField("Carta de bajo", _bass, typeof(BasslineCardConfigSO), false);
        _rhythm = (RhythmCardConfigSO)EditorGUILayout.ObjectField(new GUIContent("Carta de ritmo (opcional)"), _rhythm, typeof(RhythmCardConfigSO), false);
        _palette = (DrumPatternPaletteSO)EditorGUILayout.ObjectField(
            new GUIContent("Paleta de fills de Music Lab", "Se usa cuando la versión lleva los fills de Music Lab. Se recuerda."),
            _palette, typeof(DrumPatternPaletteSO), false);
        _asCopy = EditorGUILayout.ToggleLeft("Crear copias nuevas con el nombre de la versión (si no, se escribe en las cartas elegidas)", _asCopy);
        if (EditorGUI.EndChangeCheck())
        {
            if (_palette != null)
                EditorPrefs.SetString(PrefPalette, AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(_palette)));
            if (_v != null) BuildDiff();
        }

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_text) || _bass == null && _rhythm == null))
            if (GUILayout.Button("Normalize → Preview", GUILayout.Height(24))) Normalize();

        if (_v != null) DrawPreview();
        if (!string.IsNullOrEmpty(_status)) EditorGUILayout.HelpBox(_status, MessageType.Info);
    }

    void Invalidate() { _v = null; _diff.Clear(); _status = ""; }

    void Normalize()
    {
        _status = "";
        try { _v = BassWorkshopImport.Parse(_text); }
        catch (System.FormatException e) { _v = null; _diff.Clear(); _status = e.Message; return; }

        _pattern = null;
        if (!string.IsNullOrEmpty(_v.patternGuid))
        {
            var path = AssetDatabase.GUIDToAssetPath(_v.patternGuid);
            _pattern = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<DrumPatternData>(path);
            if (_pattern == null)
                _v.warnings.Add($"El patrón de batería «{_v.patternName}» (GUID {_v.patternGuid}) no está en este proyecto: patternOverride no se toca.");
        }
        if (_rhythm != null && _v.fills != BassWorkshopImport.FillSource.ProceduralOnly && _palette == null)
            _v.warnings.Add("La versión usa los fills de Music Lab y no hay paleta elegida: fillPalette quedaría vacía.");
        BuildDiff();
    }

    void BuildDiff()
    {
        _diff.Clear();
        if (_v == null) return;
        if (_bass != null) _diff.AddRange(BassWorkshopImport.DiffBass(_bass, _v));
        if (_rhythm != null) _diff.AddRange(BassWorkshopImport.DiffRhythm(_rhythm, _v, _pattern, _palette));
    }

    void DrawPreview()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField($"3 · Preview — «{(_v.name == "" ? "(sin nombre)" : _v.name)}», desde {_v.origin}", EditorStyles.boldLabel);
        foreach (var w in _v.warnings) EditorGUILayout.HelpBox(w, MessageType.Warning);

        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        foreach (var group in new[] { "bass", "rhythm" })
        {
            var rows = _diff.Where(c => c.card == group).ToList();
            if (rows.Count == 0) continue;
            EditorGUILayout.LabelField(group == "bass" ? $"Bajo · {_bass.name}" : $"Ritmo · {_rhythm.name}", EditorStyles.miniBoldLabel);
            foreach (var c in rows)
            {
                var style = c.Differs ? EditorStyles.boldLabel : EditorStyles.label;
                EditorGUILayout.LabelField(c.field, c.Differs ? $"{c.before}  →  {c.after}" : $"{c.after}  (igual)", style);
            }
        }
        EditorGUILayout.LabelField("Solo informativo (no es de ninguna carta)", EditorStyles.miniBoldLabel);
        foreach (var c in BassWorkshopImport.Info(_v)) EditorGUILayout.LabelField(c.field, c.after);
        EditorGUILayout.EndScrollView();

        int n = _diff.Count(c => c.Differs);
        using (new EditorGUI.DisabledScope(n == 0 && !_asCopy))
            if (GUILayout.Button(_asCopy ? "Apply: crear copias" : $"Apply: escribir {n} cambio(s)", GUILayout.Height(26))) Apply();
    }

    void Apply()
    {
        var bass = _bass; var rhythm = _rhythm;
        if (_asCopy)
        {
            string tag = Sanitize(string.IsNullOrEmpty(_v.name) ? "TB1" : _v.name);
            if (bass != null) bass = CopyOf(bass, tag);
            if (rhythm != null) rhythm = CopyOf(rhythm, tag);
        }
        if (bass != null)
        {
            Undo.RecordObject(bass, "Bass Workshop Import");
            BassWorkshopImport.ApplyBass(bass, _v);
            EditorUtility.SetDirty(bass);
        }
        if (rhythm != null)
        {
            Undo.RecordObject(rhythm, "Bass Workshop Import");
            BassWorkshopImport.ApplyRhythm(rhythm, _v, _pattern, _palette);
            EditorUtility.SetDirty(rhythm);
        }
        AssetDatabase.SaveAssets();
        _status = "Aplicado a " + string.Join(" y ", new[] { bass ? AssetDatabase.GetAssetPath(bass) : null, rhythm ? AssetDatabase.GetAssetPath(rhythm) : null }.Where(p => p != null)) + ".";
        Debug.Log($"[BassWorkshopImport] «{_v.name}» ({_v.origin}) → {_status}");
        if (_asCopy) { _bass = bass ? bass : _bass; _rhythm = rhythm ? rhythm : _rhythm; _asCopy = false; }
        BuildDiff();
    }

    static T CopyOf<T>(T src, string tag) where T : ScriptableObject
    {
        string path = AssetDatabase.GetAssetPath(src);
        string dst = AssetDatabase.GenerateUniqueAssetPath(
            Path.Combine(Path.GetDirectoryName(path) ?? "Assets", $"{src.name}_{tag}.asset").Replace('\\', '/'));
        AssetDatabase.CopyAsset(path, dst);
        return AssetDatabase.LoadAssetAtPath<T>(dst);
    }

    static string Sanitize(string s)
    {
        foreach (var ch in Path.GetInvalidFileNameChars()) s = s.Replace(ch, '_');
        return s.Trim().Replace(' ', '_');
    }
}
#endif
