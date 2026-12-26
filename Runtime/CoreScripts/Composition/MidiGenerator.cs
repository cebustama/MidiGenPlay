using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.MusicTheory;
using Melanchall.DryWetMidi.Standards;
using MidiGenPlay.Composition;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using static MidiGenPlay.MusicTheory.MusicTheory;
using DryWetMidiNote = Melanchall.DryWetMidi.MusicTheory.Note;

namespace MidiGenPlay
{
    public class MidiGenerator
    {
        private const string DebugTag = "<color=green>[MidiGenerator]</color>";

        public const int MetronomeChannel = 15;

        private MidiGenPlayConfig settings;
        private readonly ISongOrchestrator _orchestrator;
        private readonly Dictionary<TrackRole, ITrackComposerFactory> _factories = new();
        private readonly IChordVoicer _voicer;

        public ISongOrchestrator Orchestrator => _orchestrator;

        public MidiGenerator(MidiGenPlayConfig config, IChordVoicer voicer = null)
        {
            settings = config;
            _voicer = voicer;

            // Pull global configs from MidiGenPlayConfig
            // (TODO: swap these out based on Cards/Musicians)
            var melodyCfg = settings.melodicLeading;
            var harmonyCfg = settings.harmonicLeading;

            // Pick which strategies are "default" for THIS generation run.
            // (TODO: swap these out based on Cards/Musicians)
            var melodyStrategy = new ScaleFlowMelodyStrategy(); // or NearestChordToneMelodyStrategy()
            var harmonyStrategy = new NearestDifferentChordToneHarmonyStrategy();


            // Register factories per role
            _factories[TrackRole.Melody] =
                new MelodyTrackComposerFactory(settings, melodyCfg, melodyStrategy);

            // Lead reuses same melodic behavior for now
            _factories[TrackRole.Lead] =
                _factories[TrackRole.Melody];

            _factories[TrackRole.Harmony] =
                new HarmonyTrackComposerFactory(settings, harmonyCfg, harmonyStrategy);

            _factories[TrackRole.Backing] =
                new ChordTrackComposerFactory(settings, _voicer);

            _factories[TrackRole.Rhythm] =
                new RhythmTrackComposerFactory(settings);

            _factories[TrackRole.Bassline] =
                new BassTrackComposerFactory(settings, randomChordTone: false);

            _orchestrator = new SongOrchestrator(settings, _factories, _voicer);

            // MGP-TONALITY-1 D-TON9: the audit master switch lives on the
            // config asset; synced once per generator construction. Null
            // settings (test fixtures) keep the default (enabled).
            Composition.Diagnostics.TonalityAudit.Enabled =
                settings == null || settings.enableTonalityAudit;

            if (settings != null && settings.logGenerator)
            {
                var roles = string.Join(", ", _factories.Keys.Select(r => r.ToString()));
                Debug.Log($"{DebugTag} ComposerFactory registry: [{roles}]  " +
                    $"| Voicer={(voicer != null ? voicer.GetType().Name : "null")}");
            }
        }

        public class GenContext
        {
            public MidiGenPlayConfig Settings;
            public System.Random rng;
            // MGP-ALWTTT-ARTIC-1: the per-track seed int behind rng, swap/
            // restored by SongOrchestrator.GenerateOne exactly like rng. Lets
            // composers derive dedicated deterministic substreams (e.g.
            // SongOrchestrator.ResolveArticulationSeed) WITHOUT consuming the
            // shared rng stream. 0 when a composer runs outside GenerateOne
            // (direct test/tooling calls) — still deterministic.
            public int trackSeed;
            // MGP-BASS-PALETTE-1 (D-BASS-DRAW): the render's base seed (the
            // song seed ALWTTT passes as seedOverride), set by SongOrchestrator
            // on both paths. 0 outside it (direct test / tooling calls).
            public int songSeed;
            // MGP-ALWTTT-DBG-1 (Ask A, D-DBG2=A): per-track readback sink.
            // Installed/collected by SongOrchestrator.GenerateOne with the
            // SAME swap/restore discipline as rng and trackSeed. Composers
            // invoke it AT MOST ONCE per Compose with what they actually
            // resolved (ResolvedTrackChoice); null outside GenerateOne or in
            // GenerateSong (no PartRender to collect into) — composers must
            // null-check (ctx?.ReportResolved?.Invoke(...)). ITrackComposer
            // is unchanged by design.
            public Action<ResolvedTrackChoice> ReportResolved;
            // MGP-ALWTTT-DBG-3 (Ask C, D-DBG4=A): per-render pattern/
            // progression override — precedence STEP 0 (wins over card
            // override/palette, TrackParameters.Pattern, recipes and
            // procedural). Stateless per call: swap/restored by
            // SongOrchestrator.GenerateOne exactly like rng/trackSeed, so it
            // can never leak across tracks. Composers clone-on-apply and
            // treat a type mismatch as warn + ignore (fall through to the
            // normal precedence chain). Bassline ignores it in v1 (the bass
            // renders the shared progression; override Backing instead).
            public PatternDataSO patternOverride;
            // WH-1b (D1=B): the harmonic-rhythm options the first Backing
            // track of the part published (ChordTrackComposer, which composes
            // first). The bass recomputes the SAME plan from them
            // (HarmonicRhythmPlanner is pure). Null = no plan. The context is
            // per part, so it never leaks into another part.
            public HarmonicRhythmPlanner.Options? harmonicRhythm;
            // WH-1d (D1 = A′): the WHOLE plan, computed by SongOrchestrator
            // before PASS 0 from the first Backing track whose card has one
            // (ChordTrackComposer.PrepassHarmonicRhythm, no side effects), so
            // the drums — which compose first — can mark it. The chords and the
            // bass still compute their own (same function, same inputs; a test
            // pins equality). Null = no plan (card off, or procedural harmony).
            public List<HarmonicRhythmPlanner.Entry> harmonicRhythmPlan;
            // JAZZ-ESTILOS-1: the push is the pianist's comping (a triplet step
            // template for the whole render), not the band's: the drums do not mark
            // it and the bass stays on the beat. The melody still reads the plan.
            public bool harmonicRhythmChordsOnly;
            // V7x (MGP-BASS-ANSWER-1, D1 = A): the turns a melody of the part
            // leaves (MelodyListenSettings.turnsWithBass), published by
            // SongOrchestrator before PASS 0 because the bass composes BEFORE
            // the melody that listens (PASS 1b vs 1c). Null = nobody leaves
            // turns: the bass is byte-identical.
            public BassAnswerPlanner.Turns? melodyTurns;
            // MGP-BAND-CONNECTION-1: the part's connection level (PartConfig.Connection),
            // copied by SongOrchestrator next to melodyTurns. ByCards = the cards rule.
            public BandConnection connection;
            // MGP-BAND-CONNECTION-3: the part's table (PartConfig.ConnectionTable);
            // null = BandConnectionTable.Default.
            public BandConnectionTable connectionTable;
            // V7x (echo): what the melody that leaves turns actually sang, in
            // beats, published by MelodyTrackComposer in PASS 1c for a bass
            // whose answer is Echo (it composes in PASS 1d). Null until then.
            public List<BassAnswerPlanner.BNote> melodyCall;
            // MGP-BASS-RULE-1: what a melody that sings by a rule sang, in beats, and
            // the jump of its rule (in scale steps). Published by MelodyTrackComposer
            // for a bass that follows it (PASS 1d). Null until then.
            public List<BassAnswerPlanner.BNote> ruleSung;
            public int ruleStep;
            // MGP-MEL-SCALE-1: the notes that rule walks, in semitones from the tonic, when they are
            // not the seven of the mode. Null = the mode's.
            public int[] ruleScale;
            // MGP-BAND-CONNECTION-4 (R4-2): the beats where the bass's answer
            // strikes, published by BassTrackComposer for the orchestrator's
            // turn-fill post-pass (the drums composed first). Null = no answer.
            public List<double> bassAnswerOnsets;
            public IChordVoicer ChordVoicer;
            public VoiceLeadingConfig chordVoicingPreset;
            public MIDIInstrumentSO DefaultMelodicInstrument;

            public Func<SongConfig.PartConfig, TrackRole, MidiFile>
                GetTrackForRole;
            public Func<MidiFile, List<Melanchall.DryWetMidi.Interaction.Note>>
                ExtractMonophonicNotes;
            public Func<ChordProgressionData, TempoMap, MusicTheory.MusicTheory.TimeSignature, long, ChordProgressionData.ChordEvent>
                FindChordEventAt;
            // Progression
            public Func<SongConfig.PartConfig, ChordProgressionData>
                GetProgressionForPart;
            public Action<SongConfig.PartConfig, ChordProgressionData> SetProgressionForPart;
            // Tonalities
            public Func<SongConfig.PartConfig, TonalityProfileSO>
                GetTonalityProfileForPart;
            // Melodies
            public Func<SongConfig.PartConfig, string, List<GuideNote>>
                GetMelodyForPartMusician;
            public Action<SongConfig.PartConfig, string, List<GuideNote>>
                SetMelodyForPartMusician;
            public Func<SongConfig.PartConfig, string>
                GetFirstMelodyMusicianIdForPart;
            // MGP-ALWTTT-BASS-POCKET-1 (D-PKT-SRC=B): per-part rhythm onset
            // channel. The rhythm composer PUBLISHES the onsets of its resolved
            // grid pattern (post-normalization, post-repeat, truncated to the
            // part end, RESOLVED lanes only — what actually sounds on the kit);
            // downstream composers (bass SlapPocket) CONSUME them. Same
            // per-part cache molde as the progression/melody delegates above;
            // orchestration-owned state, never a session bridge. Multi-drummer:
            // publication is keyed by musicianId and the getter returns the
            // FIRST non-empty publication in composition (track-list) order —
            // deterministic by construction (list-backed, not dictionary
            // enumeration). Procedural and legacy rhythm paths publish nothing
            // in v1, so consumers must treat null/empty as "no source" and
            // degrade. Null outside the orchestrator entry points (direct
            // test/tooling calls) — consumers must null-check the delegates.
            public Func<SongConfig.PartConfig, List<RhythmOnset>>
                GetRhythmOnsetsForPart;
            public Action<SongConfig.PartConfig, string, List<RhythmOnset>>
                SetRhythmOnsetsForPartMusician;
            // MGP-DRUM-ACCENT-1 (D1=A): per-part ACCENT channel. Role-keyed and
            // instrument-free on purpose: today only the Rhythm role publishes
            // (derived from its onsets, post-fill), but the same shape is what
            // a bass (or any role) will publish when the entry order decides
            // who leads (queue session 3). Same list-backed first-publisher
            // semantics as the onset channel, per (part, role). Null outside
            // the orchestrator entry points — consumers must null-check.
            public Func<SongConfig.PartConfig, TrackRole, List<AccentPoint>>
                GetAccentsForPart;
            public Action<SongConfig.PartConfig, TrackRole, string, List<AccentPoint>>
                SetAccentsForPartMusician;
        }

        /// <summary>
        /// MGP-DRUM-ACCENT-1 (D1=A): one accented instant of a published
        /// track surface. <see cref="beat"/> is part-relative in Part beatSpan
        /// units (same frame as <see cref="RhythmOnset.beat"/>);
        /// <see cref="weight"/> is 0..1 and carries NO metric-position term
        /// (consumers know the meter; folding it in would erase syncopation).
        /// Every sounding instant is listed, weak ones included: consumers
        /// pick their own threshold. See <see cref="AccentDeriver"/>.
        /// </summary>
        public struct AccentPoint
        {
            public double beat;
            public float weight;
            /// <summary>MGP-BASS-ACCENT-1 (D4=B), append-only: true when the
            /// instant lies inside a drum FILL window (from the fill's start
            /// beat to the end of its measure). The crash that lands after a
            /// fill is NOT a fill accent. Default false.</summary>
            public bool isFill;
        }

        /// <summary>
        /// MGP-ALWTTT-BASS-POCKET-1 (D-PKT-SRC=B): one audible drum hit of the
        /// resolved rhythm pattern, in SEMANTIC lane terms (the authored
        /// <see cref="GeneralMidiPercussion"/>, PRE kit resolution — consumers
        /// classify kick/snare on the semantic lane, immune to PERC-FALLBACK-1
        /// substitutions). <see cref="beat"/> is part-relative in Part beatSpan
        /// units (commensurable with the chord-event windows every composer
        /// derives from the Part TS); <see cref="velocity"/> is the resolved,
        /// clamped 1..127 step velocity (StepState sentinel already applied).
        /// </summary>
        public struct RhythmOnset
        {
            public GeneralMidiPercussion instrument;
            public double beat;
            public int velocity;
        }

        #region Melody
        public static class MelodyStrategyFactory
        {
            public static IMelodyStrategy Create(MelodyStrategyId id)
            {
                switch (id)
                {
                    case MelodyStrategyId.NearestChordTone:
                        return new NearestChordToneMelodyStrategy();
                    case MelodyStrategyId.ScaleFlow:
                        return new ScaleFlowMelodyStrategy();
                    case MelodyStrategyId.AscendingClimb:
                        return new AscendingClimbMelodyStrategy();
                    // extend as new melody strategies implemented
                    default:
                        return new ScaleFlowMelodyStrategy();
                }
            }
        }

        public struct GuideNote
        {
            public double startBeats;
            public double durBeats;
            public DryWetMidiNote note; // absolute pitch
        }
        #endregion

        #region Harmony 

        public static class HarmonyStrategyFactory
        {
            public static IHarmonyStrategy Create(HarmonyStrategyId id)
            {
                switch (id)
                {
                    case HarmonyStrategyId.NearestChordTone:
                    default:
                        return new NearestChordToneHarmonyStrategy();
                }
            }
        }

        #endregion

        #region Generation Methods

        public MidiFile GenerateSong(SongConfig song)
        {
            // Preflight: list every track and its pattern
            if (settings?.logGenerator == true && song?.Parts != null)
            {
                for (int pi = 0; pi < song.Parts.Count; pi++)
                {
                    var part = song.Parts[pi];
                    Debug.Log($"{DebugTag} Part='{part.Name}' TS={TimeSignatureProperties[part.TimeSignature].BeatsPerMeasure}/" +
                              $"{TimeSignatureProperties[part.TimeSignature].BeatUnit} Ton={part.Tonality} Root={part.RootNote} meas={part.Measures}");
                    for (int ti = 0; ti < (part.Tracks?.Count ?? 0); ti++)
                    {
                        var cfg = part.Tracks[ti];
                        Debug.Log($"{DebugTag}   role={cfg.Role} mus={cfg.MusicianId} inst={InstName(cfg)} pattern={PatternName(cfg)}");
                    }
                }
            }

            Debug.Log($"{DebugTag} Generating Midi for song");

            return _orchestrator.GenerateSong(song);
        }
        #endregion

        public static void ApplyChannelVolume(MidiFile file, int channel, int volume01_127)
        {
            var vol = (SevenBitNumber)Mathf.Clamp(volume01_127, 0, 127);
            foreach (var chunk in file.GetTrackChunks())
            {
                // Insert after our bank/patch events (indexes 0..2), but be safe.
                int insertAt = Mathf.Min(3, chunk.Events.Count);
                chunk.Events.Insert(insertAt, new ControlChangeEvent((SevenBitNumber)7, vol)
                {
                    Channel = (FourBitNumber)channel,
                    DeltaTime = 0
                });
            }
        }

        #region Private Methods

        private static string InstName(SongConfig.PartConfig.TrackConfig cfg)
        {
            if (cfg?.Instrument != null) return cfg.Instrument.InstrumentName;
            if (cfg?.PercussionInstrument != null) return cfg.PercussionInstrument.InstrumentName;
            return "-";
        }

        private static string PatternName(SongConfig.PartConfig.TrackConfig cfg)
        {
            var p = cfg?.Parameters?.Pattern;
            return p != null ? $"{p.GetType().Name}:{p.name}" : "-";
        }
        #endregion
    }
}