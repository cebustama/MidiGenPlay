#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Melanchall.DryWetMidi.Standards;
using MidiGenPlay;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;

namespace MidiGenPlay.Authoring
{
    /// <summary>
    /// MGP-DRUM-FILL-1 — bulk import of a markdown "pattern library": many
    /// "setup card + DSL block" payloads (the clipboard-Import shape of
    /// <see cref="DrumPatternEditorImporter"/>) in one file, one per
    /// <c>### NAME</c> section, each with an optional weight line
    /// (<c>Peso 0.8</c> or <c>Weight: 0.8</c>; default 1).
    ///
    /// Pure: parsing and in-memory <see cref="DrumPatternData"/> building only.
    /// Asset writes belong to <c>DrumPatternLibraryImportWindow</c> behind an
    /// explicit button (normalize → preview → apply). The same library format
    /// is the planned output of the MIDI drum harvester (queue item), so both
    /// feed the same door.
    /// </summary>
    public static class DrumPatternLibraryImporter
    {
        public sealed class Entry
        {
            public string name;
            public float weight = 1f;
            public DrumPatternEditorImporter.Result result;
            public readonly List<string> warnings = new List<string>();
            public bool Ok => result.mode == DrumPatternEditorImporter.ImportMode.Full;
        }

        private static readonly Regex Heading = new Regex(@"^###\s+(.+?)\s*$", RegexOptions.Multiline);
        private static readonly Regex WeightRx = new Regex(
            @"(?:Peso|Weight)\s*:?\s*([0-9]+(?:[.,][0-9]+)?)", RegexOptions.IgnoreCase);

        public static List<Entry> ParseLibrary(
            string markdown,
            Func<string, GeneralMidiPercussion?> aliasResolver)
        {
            var entries = new List<Entry>();
            if (string.IsNullOrEmpty(markdown)) return entries;

            var heads = Heading.Matches(markdown);
            for (int i = 0; i < heads.Count; i++)
            {
                int start = heads[i].Index + heads[i].Length;
                int end = i + 1 < heads.Count ? heads[i + 1].Index : markdown.Length;
                string body = markdown.Substring(start, end - start);

                // Only sections that carry a fenced block are payloads.
                if (body.IndexOf("```", StringComparison.Ordinal) < 0) continue;

                // A "## " heading inside the section ends it (next chapter).
                int chapter = Regex.Match(body, @"^##\s", RegexOptions.Multiline).Index;
                if (chapter > 0) body = body.Substring(0, chapter);

                var e = new Entry { name = Sanitize(heads[i].Groups[1].Value) };

                var wm = WeightRx.Match(body);
                if (wm.Success && float.TryParse(wm.Groups[1].Value.Replace(',', '.'),
                        NumberStyles.Float, CultureInfo.InvariantCulture, out float w))
                    e.weight = Mathf.Max(0f, w);

                e.result = DrumPatternEditorImporter.Parse(body, aliasResolver);
                foreach (var iw in e.result.warnings)
                    e.warnings.Add($"{iw.kind}: {iw.detail}");
                if (!e.Ok)
                    e.warnings.Add($"Not imported: mode {e.result.mode} (needs a complete setup card).");

                entries.Add(e);
            }
            return entries;
        }

        /// <summary>Builds an in-memory pattern from a Full result (no asset write).</summary>
        public static DrumPatternData BuildPattern(Entry e, List<string> warnings = null)
        {
            if (e == null || !e.Ok) return null;
            var r = e.result;

            var d = ScriptableObject.CreateInstance<DrumPatternData>();
            d.name = e.name;
            d.DisplayName = e.name;
            d.lanes = new List<DrumPatternData.Lane>();
            foreach (var li in r.lanes)
                d.lanes.Add(new DrumPatternData.Lane
                {
                    instrument = li.instrument,
                    defaultVelocity = Mathf.Clamp(li.defaultVelocity, 1, 127),
                    steps = new List<DrumPatternData.StepState>(),
                });

            int beats = TimeSignatureProperties[r.timeSignature].BeatsPerMeasure;
            d.SetSignature(beats, Mathf.Max(1, r.measures), Mathf.Max(1, r.subdivisions));
            d.TimeSignature = r.timeSignature;

            int total = d.TotalSteps;
            var tw = new List<DrumPatternTextWarning>();
            for (int i = 0; i < d.lanes.Count; i++)
            {
                string line = i < r.dslLines.Count ? r.dslLines[i] : string.Empty;
                d.lanes[i].steps = DrumPatternTextParser.Parse(
                    line, total, d.lanes[i].defaultVelocity, i, tw);
            }
            if (warnings != null)
                foreach (var w in tw) warnings.Add(w.ToString());
            return d;
        }

        private static string Sanitize(string raw)
        {
            string s = raw.Replace("`", "").Trim();
            foreach (char c in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s;
        }
    }
}
#endif
