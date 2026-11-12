#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using MidiGenPlay;
using MidiGenPlay.Authoring;
using MidiGenPlay.Composition;
using UnityEditor;
using UnityEngine;

/// <summary>
/// MGP-DRUM-FILL-1 — "MidiGenPlay/Rhythm/Import Pattern Library…".
/// Load a markdown library (one "setup card + DSL" payload per ### section),
/// preview every entry with its warnings, then — only on the explicit button —
/// write one DrumPatternData asset per valid entry and, optionally, a
/// DrumPatternPaletteSO with their weights (e.g. a card's fillPalette).
/// Existing assets with the same path are never overwritten.
/// </summary>
public class DrumPatternLibraryImportWindow : EditorWindow
{
    private string _sourcePath = "";
    private string _targetFolder = "Assets/MidiGenPlayFills";
    private string _paletteName = "FillLibrary";
    private bool _makePalette = true;
    private List<DrumPatternLibraryImporter.Entry> _entries = new List<DrumPatternLibraryImporter.Entry>();
    private Vector2 _scroll;
    private string _status = "";

    [MenuItem("MidiGenPlay/Rhythm/Import Pattern Library…")]
    public static void Open() => GetWindow<DrumPatternLibraryImportWindow>("Pattern Library Import");

    private void OnGUI()
    {
        EditorGUILayout.LabelField("1. Source (.md)", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.SelectableLabel(string.IsNullOrEmpty(_sourcePath) ? "(none)" : _sourcePath,
                GUILayout.Height(EditorGUIUtility.singleLineHeight));
            if (GUILayout.Button("Browse…", GUILayout.Width(80)))
            {
                string p = EditorUtility.OpenFilePanel("Pattern library", "", "md");
                if (!string.IsNullOrEmpty(p)) { _sourcePath = p; Preview(); }
            }
            if (GUILayout.Button("Reload", GUILayout.Width(70)) && File.Exists(_sourcePath)) Preview();
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("2. Preview", EditorStyles.boldLabel);
        _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));
        foreach (var e in _entries)
        {
            var r = e.result;
            string head = e.Ok
                ? $"{(e.warnings.Count == 0 ? "✓" : "~")} {e.name}   {r.timeSignature} · {r.measures} m · subdiv {r.subdivisions} · {r.lanes.Count} lanes · weight {e.weight:0.##}"
                : $"✗ {e.name}";
            EditorGUILayout.LabelField(head);
            foreach (var w in e.warnings)
                EditorGUILayout.LabelField("     " + w, EditorStyles.miniLabel);
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("3. Create assets", EditorStyles.boldLabel);
        _targetFolder = EditorGUILayout.TextField("Target folder", _targetFolder);
        _makePalette = EditorGUILayout.Toggle("Also create a palette", _makePalette);
        using (new EditorGUI.DisabledScope(!_makePalette))
            _paletteName = EditorGUILayout.TextField("Palette name", _paletteName);

        int valid = _entries.FindAll(x => x.Ok).Count;
        using (new EditorGUI.DisabledScope(valid == 0))
        {
            if (GUILayout.Button($"Create {valid} pattern asset(s)"))
                CreateAssets();
        }
        if (!string.IsNullOrEmpty(_status))
            EditorGUILayout.HelpBox(_status, MessageType.Info);
    }

    private void Preview()
    {
        _status = "";
        _entries = DrumPatternLibraryImporter.ParseLibrary(
            File.ReadAllText(_sourcePath), LaneAliasDictionary.TryResolve);
        // Dry-build to surface DSL warnings in the preview (nothing is written).
        foreach (var e in _entries)
        {
            if (!e.Ok) continue;
            var tmp = DrumPatternLibraryImporter.BuildPattern(e, e.warnings);
            if (tmp != null) DestroyImmediate(tmp);
        }
    }

    private void CreateAssets()
    {
        if (!_targetFolder.StartsWith("Assets"))
        {
            _status = "Target folder must be inside Assets/.";
            return;
        }
        EnsureFolder(_targetFolder);

        var created = new List<(DrumPatternData p, float w)>();
        int skipped = 0;
        foreach (var e in _entries)
        {
            if (!e.Ok) continue;
            string path = $"{_targetFolder}/{e.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<DrumPatternData>(path);
            if (existing != null) { skipped++; created.Add((existing, e.weight)); continue; }

            var d = DrumPatternLibraryImporter.BuildPattern(e);
            AssetDatabase.CreateAsset(d, path);
            created.Add((d, e.weight));
        }

        string paletteMsg = "";
        if (_makePalette && created.Count > 0)
        {
            string ppath = $"{_targetFolder}/{_paletteName}.asset";
            if (AssetDatabase.LoadAssetAtPath<DrumPatternPaletteSO>(ppath) != null)
            {
                paletteMsg = $" Palette '{ppath}' already exists: not touched.";
            }
            else
            {
                var pal = CreateInstance<DrumPatternPaletteSO>();
                pal.paletteDisplayName = _paletteName;
                pal.paletteNotes = $"Imported from {Path.GetFileName(_sourcePath)}";
                foreach (var (p, w) in created)
                    pal.entries.Add(new DrumPatternPaletteSO.WeightedEntry { pattern = p, weight = w });
                AssetDatabase.CreateAsset(pal, ppath);
                paletteMsg = $" Palette: {ppath}.";
            }
        }

        AssetDatabase.SaveAssets();
        _status = $"Created {created.Count - skipped}, kept {skipped} existing (not overwritten).{paletteMsg}";
    }

    private static void EnsureFolder(string folder)
    {
        string[] parts = folder.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{cur}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
#endif
