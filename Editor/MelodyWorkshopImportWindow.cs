#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MidiGenPlay.Composition;
using UnityEditor;
using UnityEngine;

/// <summary>
/// MGP-MEL-FIGURE-1 (D-MELFIG-9=A) — "MidiGenPlay/Melody/Import Melody Workshop Version…".
/// Paste a version of the Taller de melodías (TM1 code, «Copiar para la carta» JSON or the
/// raw melody JSON), pick a melody card, then Normalize → Preview (field diff + the melody in
/// degrees as the page plans it) → Apply. Apply turns the card's figure mode on and writes the
/// figure settings and seed (undoable), or writes a NEW copy; nothing is written before the button.
/// </summary>
public class MelodyWorkshopImportWindow : EditorWindow
{
    [SerializeField] string _text = "";
    [SerializeField] MelodyCardConfigSO _card;
    [SerializeField] string _copyName = "";
    [SerializeField] bool _asCopy;

    MelodyWorkshopImport.Version _v;
    List<MelodyWorkshopImport.Change> _diff = new List<MelodyWorkshopImport.Change>();
    List<string> _preview = new List<string>();
    List<string> _users;
    string _status = "";
    Vector2 _scroll, _textScroll;

    [MenuItem("MidiGenPlay/Melody/Import Melody Workshop Version…")]
    public static void Open()
    {
        var w = GetWindow<MelodyWorkshopImportWindow>("Melody Workshop Import");
        w.minSize = new Vector2(540f, 560f);
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("1 · Pega la versión del Taller de melodías", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Código TM1 («Copiar código TM1»), JSON de «Copiar para la carta» o el JSON de la melodía.", MessageType.None);
        _textScroll = EditorGUILayout.BeginScrollView(_textScroll, GUILayout.Height(90));
        EditorGUI.BeginChangeCheck();
        _text = EditorGUILayout.TextArea(_text, GUILayout.ExpandHeight(true));
        if (EditorGUI.EndChangeCheck()) Invalidate();
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("2 · Carta de melodía", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        _card = (MelodyCardConfigSO)EditorGUILayout.ObjectField("Carta", _card, typeof(MelodyCardConfigSO), false);
        _asCopy = EditorGUILayout.ToggleLeft("Crear una copia nueva (si no, se escribe en la carta elegida)", _asCopy);
        if (_asCopy) _copyName = EditorGUILayout.TextField("Nombre de la copia", _copyName);
        if (EditorGUI.EndChangeCheck() && _v != null) BuildDiff();

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_text) || _card == null))
            if (GUILayout.Button("Normalize → Preview", GUILayout.Height(24))) Normalize();

        if (_v != null) DrawPreview();
        if (!string.IsNullOrEmpty(_status)) EditorGUILayout.HelpBox(_status, MessageType.Info);
    }

    void Invalidate() { _v = null; _diff.Clear(); _preview.Clear(); _status = ""; }

    void Normalize()
    {
        _status = "";
        try { _v = MelodyWorkshopImport.Parse(_text); }
        catch (System.FormatException e) { Invalidate(); _status = e.Message; return; }
        _users = UsersOf(_card);
        if (_users.Count == 0)
            _v.warnings.Add($"Ninguna carta usa «{_card.name}»: lo que apliques no se oirá en el juego. Usa la carta TEST de melodía.");
        if (_card.patternOverride != null)
            _v.warnings.Add($"La carta tiene patternOverride («{_card.patternOverride.name}»): gana sobre el modo figura. Quítalo para oír la figura.");
        if (string.IsNullOrEmpty(_copyName)) _copyName = $"{_card.name}_{_v.mel.figura}_{_v.seed}";
        _preview = _v.isRiseUp ? new List<string>() : MelodyWorkshopImport.Preview(_v);
        BuildDiff();
    }

    void BuildDiff() { _diff = _v != null && _card != null ? MelodyWorkshopImport.Diff(_card, _v) : new List<MelodyWorkshopImport.Change>(); }

    void DrawPreview()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField($"3 · Preview — {_v.mel.figura}, semilla {_v.seed}, desde {_v.origin}", EditorStyles.boldLabel);
        foreach (var w in _v.warnings) EditorGUILayout.HelpBox(w, MessageType.Warning);

        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        if (_users != null && _users.Count > 0)
            EditorGUILayout.LabelField("Usado por", string.Join(" · ", _users), EditorStyles.wordWrappedMiniLabel);
        foreach (var c in _diff)
            EditorGUILayout.LabelField(c.field, c.Differs ? $"{c.before}  →  {c.after}" : $"{c.after}  (igual)",
                c.Differs ? EditorStyles.boldLabel : EditorStyles.label);

        if (_preview.Count > 0)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("La melodía en grados, como la planifica el taller (su escala y sus acordes)", EditorStyles.miniBoldLabel);
            var mono = new GUIStyle(EditorStyles.label) { font = Font.CreateDynamicFontFromOSFont("Consolas", 11), wordWrap = false };
            foreach (var l in _preview) EditorGUILayout.LabelField(l, mono);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Solo informativo (en el juego lo decide la parte)", EditorStyles.miniBoldLabel);
        foreach (var c in MelodyWorkshopImport.Info(_v)) EditorGUILayout.LabelField(c.field, c.after, EditorStyles.wordWrappedLabel);
        EditorGUILayout.EndScrollView();

        int n = _diff.Count(c => c.Differs);
        using (new EditorGUI.DisabledScope(_v.isRiseUp || (n == 0 && !_asCopy)))
            if (GUILayout.Button(_asCopy ? "Apply: crear la copia" : $"Apply: escribir {n} cambio(s)", GUILayout.Height(26))) Apply();
    }

    void Apply()
    {
        var card = _card;
        if (_asCopy) card = CopyOf(card, _copyName);
        Undo.RecordObject(card, "Melody Workshop Import");
        MelodyWorkshopImport.Apply(card, _v);
        EditorUtility.SetDirty(card);
        AssetDatabase.SaveAssets();
        _status = "Aplicado a " + AssetDatabase.GetAssetPath(card) + ". Para oírlo: ALWTTT ▸ Banco de cartas, columna B.";
        Debug.Log($"[MelodyWorkshopImport] {_v.mel.figura} semilla {_v.seed} ({_v.origin}) → {AssetDatabase.GetAssetPath(card)}");
        if (_asCopy) { _card = card; _asCopy = false; _users = UsersOf(_card); }
        BuildDiff();
    }

    /// <summary>Which assets use this bundle, two levels up (payload ← card); same search as the bass importer.</summary>
    static List<string> UsersOf(Object target)
    {
        string path = AssetDatabase.GetAssetPath(target);
        if (string.IsNullOrEmpty(path)) return new List<string>();
        var all = AssetDatabase.FindAssets("t:ScriptableObject")
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".asset")).Distinct().ToArray();
        var deps = all.ToDictionary(a => a, a => AssetDatabase.GetDependencies(a, false));
        List<string> Referrers(string p) => all.Where(a => a != p && deps[a].Contains(p)).ToList();
        var result = new List<string>();
        foreach (var direct in Referrers(path))
        {
            var cards = Referrers(direct).Select(Path.GetFileNameWithoutExtension).ToList();
            string d = Path.GetFileNameWithoutExtension(direct);
            result.Add(cards.Count == 0 ? d : $"{d} ← {string.Join(", ", cards)}");
        }
        return result;
    }

    static T CopyOf<T>(T src, string name) where T : ScriptableObject
    {
        foreach (var ch in Path.GetInvalidFileNameChars()) name = name.Replace(ch, '_');
        name = name.Trim().Replace(' ', '_');
        string path = AssetDatabase.GetAssetPath(src);
        string dst = AssetDatabase.GenerateUniqueAssetPath(
            Path.Combine(Path.GetDirectoryName(path) ?? "Assets", name + ".asset").Replace('\\', '/'));
        AssetDatabase.CopyAsset(path, dst);
        return AssetDatabase.LoadAssetAtPath<T>(dst);
    }
}
#endif
