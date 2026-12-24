using UnityEngine;

using static MidiGenPlay.MusicTheory.MusicTheory;

namespace MidiGenPlay.Composition
{
    [CreateAssetMenu(menuName = "MidiGenPlay/TrackConfigs/RhythmCardConfig")]
    public class RhythmCardConfigSO : TrackStyleBundleSO
    {
        [Header("Pattern / Style Selection")]
        [Tooltip("Optional authored drum pattern (grid/piano roll). " +
             "If set, this pattern is used instead of procedural styles.")]
        public DrumPatternData patternOverride;

        [Tooltip("Optional palette of candidate drum patterns for this card. " +
             "If 'patternOverride' is null, one is picked at random from this " +
             "palette using its internal weights. This is what gives a card a " +
             "distinct musical identity (see Palette_Card_Identity_Design).")]
        public DrumPatternPaletteSO patternPalette;

        [Tooltip("High-level recipe for procedural styles: density, feel, fills...")]
        public RhythmRecipe recipeOverride;

        [Tooltip("Optional explicit style id to force (e.g. 'rock_backbeat_4_4'). " +
             "If empty, style is chosen by meter + recipe weights.")]
        public string styleIdOverride; // How would this work?

        [Header("Phrasing (MVP hooks)")]
        [Tooltip("MGP-DRUM-FILL-1: a fill closes every N-measure phrase " +
             "(measures N, 2N, ... of the part). 0 = never. Grid path only.")]
        public int fillEveryNMeasures = 0;
        [Tooltip("MGP-DRUM-FILL-1: if > 0, the LAST measure of the part gets a fill " +
             "(closes the loop). v1: values > 1 behave as 1. Grid path only.")]
        public int lastMeasuresAsFill = 0;

        [Header("Fills (MGP-DRUM-FILL-1)")]
        [Tooltip("Optional weighted library of 1-measure fills. A fill replaces the " +
             "groove from the beat of its first hit to the end of the measure. " +
             "Only entries whose beats-per-measure match the Part meter are eligible.")]
        public DrumPatternPaletteSO fillPalette;

        [Tooltip("Weight of the procedural fill as one more entry next to the library. " +
             "With no eligible library fill, the procedural fill is always used " +
             "(unless this is 0, which then means: no fill).")]
        [Min(0f)] public float proceduralFillWeight = 1f;

        [Tooltip("Add crash + kick on the downbeat after a fill (only when that " +
             "downbeat is inside the same part).")]
        public bool crashAfterFill = true;

        [Header("Accents (MGP-DRUM-ACCENT-1)")]
        [Tooltip("0 = as authored. Up to 1 = the distance of every hit's velocity " +
             "from the pattern's median velocity is doubled: strong hits get " +
             "stronger, soft ones softer (clamped 1..127). Grid path only.")]
        [Range(0f, 1f)] public float accentContrast = 0f;

        [Header("Harmonic rhythm (WH-1d)")]
        [Tooltip("WH-1d: how these drums mark the push of the harmonic-rhythm " +
             "plan set on the part's chord card (kick, crash, details, lead-in). " +
             "Only acts when that card has a plan; grid path only. Solo loops " +
             "ignore it.")]
        public HarmonicRhythmMarkSettings harmonicRhythmMark = new HarmonicRhythmMarkSettings();

        [Header("The voice's rule (MGP-DRUM-RULE-1, CUENTA-1)")]
        [Tooltip("When the part's melody sings by a rule (Figure.Rule). Count: the kick " +
                 "plays the count the voice sings. Count And Answer: also a burst in every " +
                 "breath of the voice, instead of this card's fills. Off, or no such melody: " +
                 "nothing changes. 4/4, grid path only; solo loops ignore it.")]
        public DrumRuleFollow followRule = DrumRuleFollow.Off;

        [Header("Meter (NORMALIZA-COMPAS-1)")]
        [Tooltip("How a pattern written in another meter is fitted to the Part. " +
             "KeepBeats (default): hits keep their place in real time; a longer bar " +
             "starts the pattern again, a shorter bar cuts it. Stretch: hits keep " +
             "their fraction of the bar (4 against 5, a polyrhythm). No effect when " +
             "the pattern already has the Part's beats per measure.")]
        public MeterFitMode meterFit = MeterFitMode.KeepBeats;

        // [MGP-REPRO-1 / D4=A] NOT WIRED: these three fields have no effect yet
        // (they only appear in a RhythmTrackComposer log). Hidden from the
        // Inspector so nobody tunes a dead knob; serialized values are kept.
        // Implementation is queued as V5 "densidad, ghosts y charles"
        // (Sesiones_MidiGenPlay.md; D5 = B of session 1).
        [HideInInspector][Range(0f, 1f)] public float kickDensity = 0.5f;
        [HideInInspector][Range(0f, 1f)] public float snareGhostNoteChance = 0.0f;
        [HideInInspector][Range(0f, 1f)] public float hatSubdivisionBias = 0.5f; // 0=quarters, 1=16ths, in-between = 8ths/shuffle

        /// <summary>
        /// Legacy picker (unchanged behavior). Mirrors
        /// <c>BackingCardConfigSO.PickProgressionOverride(System.Random)</c>.
        ///
        /// Priority:
        /// 1) patternOverride (always wins if not null).
        /// 2) patternPalette (weighted pick from palette asset).
        /// 3) null => no override; composer falls back to TrackParameters.Pattern
        ///    or procedural styles.
        ///
        /// Determinism: the palette pick is seeded from the supplied composer RNG
        /// (ctx.rng), so same seed => same pick (determinism invariant). Returns an
        /// instantiated CLONE so runtime mutation never affects the project asset;
        /// no TS-aware tiering here.
        /// </summary>
        public DrumPatternData PickPatternOverride(System.Random rng)
        {
            // 1) Single explicit override
            if (patternOverride != null)
                return ScriptableObject.Instantiate(patternOverride);

            // 2) Palette-based override (weighted pick, clone-on-pick)
            if (patternPalette != null)
            {
                var picked = patternPalette.PickRandomPattern(rng, cloneResult: true);
                if (picked != null)
                    return picked;
            }

            // 3) No override defined
            return null;
        }

        /// <summary>
        /// TS-aware drum pattern picker (CE-F1), the rhythm twin of
        /// <c>BackingCardConfigSO.PickProgressionOverride(rng, ts, settings, verbose)</c>:
        /// - patternOverride still wins if set.
        /// - Else picks from patternPalette using the shared, deterministic
        ///   <see cref="PatternFinder"/> (Tier A exact-TS → Tier B heuristic →
        ///   Tier C raw weights), keyed on each pattern's TimeSignature.
        /// - Always returns a CLONE.
        ///
        /// Determinism: seeded from the composer RNG, so same seed => same pick.
        /// This adds the TS-awareness the legacy <see cref="PickPatternOverride(System.Random)"/>
        /// overload lacks; that overload is retained for callers that have no TS.
        /// </summary>
        public DrumPatternData PickPatternOverride(
            System.Random rng,
            TimeSignature desiredTimeSignature,
            MidiGenPlayConfig settings,
            bool verbose = false)
        {
            // Delegates to the info-capturing overload; identical draws.
            return PickPatternOverride(
                rng, desiredTimeSignature, settings, out _, verbose);
        }

        /// <summary>
        /// MGP-ALWTTT-DBG-1 (D-DBG3=A): same TS-aware pick, additionally
        /// reporting the source identity (pre-clone asset name + palette name
        /// + override-vs-palette) so the composer's readback can name what was
        /// picked without relying on Unity clone-name suffixes. Filling
        /// <paramref name="pickInfo"/> changes no draw and no pick behavior.
        ///
        /// PATRON-BPM-1: <paramref name="partBpm"/> &gt; 0 narrows the palette to
        /// the patterns whose comfortable range holds it (see
        /// <see cref="PatternFinder.Pick(DrumPatternPaletteSO, TimeSignature, int, System.Random, int, out TempoFilterInfo, bool)"/>).
        /// 0 = no filter. The explicit patternOverride is never filtered (D5 = A).
        /// </summary>
        public DrumPatternData PickPatternOverride(
            System.Random rng,
            TimeSignature desiredTimeSignature,
            MidiGenPlayConfig settings,
            out PatternPickInfo pickInfo,
            bool verbose = false,
            int partBpm = 0)
        {
            pickInfo = default;
            rng ??= new System.Random();

            // 1) Single explicit override always wins.
            if (patternOverride != null)
            {
                pickInfo.fromPalette = false;
                pickInfo.sourceAssetName = patternOverride.name; // pre-clone
                return ScriptableObject.Instantiate(patternOverride);
            }

            // 2) TS-aware palette pick via the shared Finder (clone-on-pick).
            if (patternPalette != null)
            {
                int minHarmonicSubdivisions = settings != null ? settings.minHarmonicSubdivisions : 4;
                var picked = PatternFinder.Pick(
                    patternPalette, desiredTimeSignature, minHarmonicSubdivisions, rng,
                    partBpm, out var tempo, verbose);
                pickInfo.tempo = tempo;
                if (picked != null)
                {
                    pickInfo.fromPalette = true;
                    pickInfo.sourceAssetName = picked.name; // pre-clone
                    pickInfo.paletteName = patternPalette.name;
                    return ScriptableObject.Instantiate(picked);
                }
            }

            // 3) No override defined
            return null;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            appliesTo = TrackRole.Rhythm;
        }
#endif
    }
}