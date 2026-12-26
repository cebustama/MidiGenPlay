using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Composing;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static MidiGenPlay.MusicTheory.MusicTheory;

namespace MidiGenPlay.Composition
{
    public sealed class PartRender
    {
        public MidiFile merged;
        // MGP-ALWTTT-DBG-1 (D-DBG1=A, BREAKING re-key): every per-track
        // surface is keyed on (musicianId, TrackRole). A musicianId alone is
        // not unique — the same musician can own several roles in one part
        // (the BASS-1 case) — so string keys were dropping stems/instruments.
        public Dictionary<MusicianTrackKey, MidiFile> stemsByMusician = new();
        public Dictionary<MusicianTrackKey, MIDIInstrumentSO> melInstByMusician = new();
        public Dictionary<MusicianTrackKey, MIDIPercussionInstrumentSO> percInstByMusician = new();
        // MGP-ALWTTT-DBG-1 (Ask A): per-track readback — what each composer
        // actually resolved this render (source, pre-clone asset name,
        // palette, figures/archetypes/progression per role). Populated by the
        // sink GenerateOne installs on ctx.ReportResolved; tracks whose
        // composer does not report (Harmony in v1, ID-2=A) simply have no
        // entry.
        public Dictionary<MusicianTrackKey, ResolvedTrackChoice> resolvedByTrack = new();
        // MGP-MIX-1 (D-MIX-5=A): the CC7 value actually emitted per track —
        // entries exist ONLY for melodic tracks that had a mixGains entry.
        // Orchestrator-stamped (this is applied by GenerateOne, not resolved
        // by a composer, so it does NOT belong on ResolvedTrackChoice).
        public Dictionary<MusicianTrackKey, int> appliedCc7ByTrack = new();
        // MGP-ALWTTT-BASS-ORDER-1 (D-ORD-RB): which source WON the
        // per-render SHARED progression, so the host can key caches on "the
        // host default determined the harmonic output" instead of the (now
        // invalid) !hasBacking proxy. Stamped by the orchestrator at the end
        // of GenerateSinglePart (StampSharedProgressionReadback):
        // RenderOverride / CardOverride / CardPalette / TrackParameters /
        // Procedural come straight from the Backing track's readback;
        // HostDefault means the seeded defaultProgression won (with or
        // without an articulation-only Backing row); None means no shared
        // harmony was resolved this render (consumers used a private Pattern
        // or rendered nothing). Composers never report HostDefault.
        public ResolvedSource sharedProgressionSource = ResolvedSource.None;
        public string sharedProgressionAssetName;
        // MGP-MEL-1 P7 (D6=B): the ChordProgressionData that WON the shared
        // channel this render, as a RUNTIME CLONE (captured from the
        // per-render cache, i.e. post TS-normalization / requality whenever
        // those ran) -- never an asset reference, so host-side mutation can
        // never touch project assets. Null when nothing won the shared
        // channel (no publisher: consumers used a private Pattern or
        // rendered nothing). This is the jam-continuity carry channel: the
        // host reads it after a render and, when the NEXT played card should
        // ACCOMPANY the ongoing harmony instead of replacing it (e.g. same
        // tonality), imposes it via the Backing patternOverride (precedence
        // step 0). Tonality-change transport is free by construction: the
        // data is degree-based, so imposing the SAME object under a new
        // part tonality re-renders it in the new mode.
        // MGP-HARM-LEVEL-2: with PartConfig.HarmonicLevel active this is the progression
        // BEFORE the level (what sounded = this + the level of that render).
        public ChordProgressionData sharedProgressionData;
        public long partTicks;
        public int bpm;
    }

    public interface ISongOrchestrator
    {
        MidiFile GenerateSong(SongConfig song, int? seedOverride = null);

        PartRender GenerateSinglePart(
            SongConfig.PartConfig part,
            IReadOnlyList<TrackRole> rolesForChannels,
            int partIndex,
            int? bpmOverride = null,
            // MGP-ALWTTT-DBG-1 (D-DBG1=A, BREAKING): re-keyed to (musicianId, role).
            Dictionary<MusicianTrackKey, MIDIInstrumentSO> instrumentOverrides = null,
            int? seedOverride = null,
            // MGP-ALWTTT-DBG-3 (Ask C, D-DBG4=A): per-render pattern/progression
            // override, precedence step 0 in each composer. Value is the common
            // PatternDataSO base (DrumPatternData / ChordProgressionData /
            // MelodyPatternData); composers clone-on-apply and warn+ignore on
            // type mismatch. Bassline entries are warn+ignore in v1.
            IReadOnlyDictionary<MusicianTrackKey, PatternDataSO> patternOverrides = null,
            // MGP-MIX-1 (D-MIX-2=A): per-render consumer mix gain, keyed
            // (musicianId, role). Entry present => one CC7 on THAT track's
            // channel: clamp(round(Instrument.volume01 * gain * 100), 0, 127)
            // — identity (1.0 * 1.0) lands on 100, the GM channel-volume
            // default, so a gain of 1.0 is level-neutral next to tracks with
            // no entry (D-MIX-3). Null map, empty map, or no entry => ZERO new
            // events => bit-identical to 1.1.0. Rhythm entries: warn + ignore
            // in v1 (all Rhythm tracks share MIDI channel 9, so per-musician
            // CC7 cannot target one drummer; D-MIX-4=A). Pure data: touches no
            // ctx.rng, no seed chain — same map + same seed => same bytes.
            IReadOnlyDictionary<MusicianTrackKey, float> mixGains = null,
            // MGP-ALWTTT-BASS-SOLO-1 (D-SOLO-SURF=A2): HOST-supplied default
            // progression, pre-seeded into the per-render shared cache for
            // parts with NO Backing track so harmony consumers (Bassline,
            // Melody, Harmony) can render. Warn + ignore when a Backing track
            // exists (D-SOLO-GUARD=A). Seeded as-is — no TS normalization on
            // this path (D-SOLO-NORM=A). Pure: zero rng draws; null leaves the
            // render byte-identical.
            ChordProgressionData defaultProgression = null);
    }

    /// Coordinates parts/repetitions, meta events, metronome, composer calls, trimming, shifting, and merging.
    public sealed class SongOrchestrator : ISongOrchestrator
    {
        private const string LogTag = "<color=#4fe>[SongOrchestrator]</color>";

        private readonly MidiGenPlayConfig _settings;
        private readonly IReadOnlyDictionary<TrackRole, ITrackComposerFactory> _factories;
        private readonly IChordVoicer _voicer; // forwarded into GenContext

        public SongOrchestrator(
            MidiGenPlayConfig settings,
            IReadOnlyDictionary<TrackRole, ITrackComposerFactory> factories,
            IChordVoicer voicer = null)
        {
            _settings = settings;
            _factories = factories ?? throw new ArgumentNullException(nameof(factories));
            _voicer = voicer;
        }

        public MidiFile GenerateSong(SongConfig song, int? seedOverride = null)
        {
            if (song == null) throw new ArgumentNullException(nameof(song));

            // MGP-ALWTTT-SEED-1: resolve the base seed once per render call.
            // Null => bit-identical to previous behavior (defaultSeed).
            int baseSeed = ResolveBaseSeed(seedOverride, _settings.defaultSeed);

            var fullSong = new MidiFile();

            // Meta track (tempo & time-signature stamps + markers)
            var metaChunk = new TrackChunk();
            fullSong.Chunks.Add(metaChunk);
            var metaMgr = metaChunk.ManageTimedEvents();

            long cursorTicks = 0; // where next part/repetition starts

            foreach (var entry in song.Structure)
            {
                var part = song.Parts[entry.PartIndex];
                if (part?.Tracks == null || part.Tracks.Count == 0) continue;

                // BPM-DET-1 (D-BPM1=A / D-BPM3=B): honor an explicit part BPM,
                // else roll the tempo on a dedicated seeded substream (D-BPM2=A)
                // instead of the unseeded MusicTheory helper — so a full-song
                // render is reproducible under the same seed. Per part-occurrence.
                int bpm = part.ExplicitBpm
                    ?? RollTempoBpm(ResolveTempoSeed(baseSeed, entry.PartIndex),
                                    part.TempoRange, TempoRule.MultiplesOfTen);
                var partTempo = TempoMap.Create(Tempo.FromBeatsPerMinute(bpm));

                // Channel allocation for this part
                var channelMap = BuildChannelMap(part.Tracks.Select(t => t.Role).ToList());

                // DAW-friendly labels
                var partTag = $"part:{entry.PartIndex}:{part.Name}:{part.Tonality}:{part.RootNote}";
                metaMgr.Objects.Add(new TimedEvent(new TextEvent(partTag), cursorTicks));
                metaMgr.Objects.Add(new TimedEvent(new MarkerEvent($"PART {entry.PartIndex} - {part.Name}"), cursorTicks));

                // Precompute part duration (ticks)
                int beatsPerBar = GetTimeSignatureDetails(part.TimeSignature, bpm).BeatsPerMeasure;
                var beatSpan = GetBeatSpan(part.TimeSignature);
                long ticksPerBeat = TimeConverter.ConvertFrom(beatSpan, partTempo);
                long ticksPerMeasure = ticksPerBeat * beatsPerBar;
                long partTicks = ticksPerMeasure * Math.Max(1, part.Measures);

                int hostMeasures = part.Measures;
                for (int rep = 0; rep < entry.RepeatCount; rep++)
                {
                    // JAZZ-ESTILOS-1: the card may lend the part its progression's length.
                    int r = rep;
                    part.Measures = AdoptedMeasuresOf(part, hostMeasures,
                        c => ResolveTrackSeedSong(baseSeed, entry.PartIndex, r, c.Role, c.MusicianId), c => null);
                    partTicks = ticksPerMeasure * Math.Max(1, part.Measures);

                    // Stamp time-signature + tempo at the repetition start
                    int tsNum = TimeSignatureProperties[part.TimeSignature].BeatsPerMeasure;
                    int tsDen = TimeSignatureProperties[part.TimeSignature].BeatUnit;

                    metaMgr.Objects.Add(new TimedEvent(new TimeSignatureEvent((byte)tsNum, (byte)tsDen, 24, 8), cursorTicks));
                    int usPerQuarter = Mathf.RoundToInt(60000000f / Mathf.Max(1, bpm));
                    metaMgr.Objects.Add(new TimedEvent(new SetTempoEvent(usPerQuarter), cursorTicks));

                    if (_settings?.logGenerator == true)
                        Debug.Log($"{LogTag} Part='{part.Name}' rep={rep + 1} TS={tsNum}/{tsDen} BPM={bpm} @tick={cursorTicks}");

                    // Metronome clip for this repetition (optional)
                    var metro = GenerateMetronomeTrackFile(part.TimeSignature, bpm, part.Measures, bankNumber: 1, presetNumber: 0);
                    ShiftFile(metro, cursorTicks);
                    MergeInto(fullSong, metro);

                    var progressionByPart = new Dictionary<SongConfig.PartConfig, ChordProgressionData>();
                    var producedByRole = new Dictionary<TrackRole, MidiFile>();
                    var melodyByPartAndMusician =
                        new Dictionary<SongConfig.PartConfig,
                        Dictionary<string, List<MidiGenerator.GuideNote>>>();
                    // MGP-ALWTTT-BASS-POCKET-1 (D-PKT-SRC=B): rhythm onset
                    // channel, list-backed so "first publisher" is publication
                    // (track-list) order by construction.
                    var rhythmOnsetsByPart =
                        new Dictionary<SongConfig.PartConfig,
                        List<(string musicianId, List<MidiGenerator.RhythmOnset> onsets)>>();
                    // MGP-DRUM-ACCENT-1 (D1=A): role-keyed accent channel.
                    var accentsByPart = NewAccentStore();

                    // --- GENERATION CONTEXT ---
                    var ctx = new MidiGenerator.GenContext
                    {
                        Settings = _settings,
                        rng = new System.Random(ResolveRepContextSeed(baseSeed, entry.PartIndex, rep)),
                        songSeed = baseSeed,   // MGP-BASS-PALETTE-1
                        ChordVoicer = _voicer,
                        chordVoicingPreset = _settings.voiceLeading,
                        DefaultMelodicInstrument = part.Tracks.FirstOrDefault(t => t.Instrument != null)?.Instrument,

                        GetTrackForRole = (p, role) => producedByRole.TryGetValue(role, out var f) ? f : null,
                        ExtractMonophonicNotes = (mf) => mf?.GetNotes()?.OrderBy(n => n.Time).ToList()
                                                  ?? new List<Melanchall.DryWetMidi.Interaction.Note>(),
                        FindChordEventAt = (prog, tempoMap, ts, absTicks) => prog?.FindChordEventAt(tempoMap, ts, absTicks),

                        // Progression cache
                        GetProgressionForPart = (p) =>
                        {
                            if (progressionByPart.TryGetValue(p, out var pr)) return pr;
                            return FindProgressionForPart(p); // existing authored-based lookup
                        },

                        SetProgressionForPart = CreateSetProgressionForPart(progressionByPart),

                        // Tonality cache
                        GetTonalityProfileForPart = (p) =>
                        {
                            // delegate to settings
                            return _settings != null
                                ? _settings.GetProfileForTonality(p.Tonality)
                                : null;
                        },

                        // Melodies cache
                        GetMelodyForPartMusician = (p, musicianId) =>
                        {
                            if (melodyByPartAndMusician.TryGetValue(p, out var dictForPart))
                            {
                                if (!string.IsNullOrEmpty(musicianId) &&
                                    dictForPart.TryGetValue(musicianId, out var guideNotes))
                                {
                                    return guideNotes;
                                }
                            }
                            return null;
                        },

                        SetMelodyForPartMusician = (p, musicianId, guideNotes) =>
                        {
                            if (string.IsNullOrEmpty(musicianId) || guideNotes == null)
                                return;

                            if (!melodyByPartAndMusician.TryGetValue(p, out var dictForPart))
                            {
                                dictForPart =
                                    new Dictionary<string, List<MidiGenerator.GuideNote>>();
                                melodyByPartAndMusician[p] = dictForPart;
                            }

                            dictForPart[musicianId] = guideNotes;

                            if (_settings?.logGenerator == true)
                            {
                                Debug.Log($"<color=yellow>{LogTag} Cached melody for part '{p.Name}' " +
                                          $"musician='{musicianId}' notes={guideNotes.Count}</color>");
                            }
                        },

                        GetFirstMelodyMusicianIdForPart = (p) =>
                        {
                            if (melodyByPartAndMusician.TryGetValue(p, out var dictForPart))
                            {
                                // pick first musicianId that actually has notes
                                foreach (var kvp in dictForPart)
                                {
                                    var musId = kvp.Key;
                                    var notes = kvp.Value;
                                    if (!string.IsNullOrEmpty(musId) &&
                                        notes != null &&
                                        notes.Count > 0)
                                    {
                                        return musId;
                                    }
                                }
                            }
                            return null;
                        },

                        // MGP-ALWTTT-BASS-POCKET-1 (D-PKT-SRC=B)
                        SetRhythmOnsetsForPartMusician =
                            CreateSetRhythmOnsetsForPartMusician(rhythmOnsetsByPart, _settings),
                        GetRhythmOnsetsForPart =
                            CreateGetRhythmOnsetsForPart(rhythmOnsetsByPart),

                        // MGP-DRUM-ACCENT-1 (D1=A)
                        SetAccentsForPartMusician =
                            CreateSetAccentsForPartMusician(accentsByPart, _settings),
                        GetAccentsForPart =
                            CreateGetAccentsForPart(accentsByPart)
                    };

                    // MGP-ALWTTT-BASS-ORDER-1 (D-ORD-MECH=A / D-ORD-SCOPE=A):
                    // same pass contract as GenerateSinglePart — the Backing
                    // track(s) COMPOSE first so the shared harmony is resolved
                    // and published before any consumer, while the track-LIST
                    // order (channels, seeds, per-role publication order)
                    // stays untouched and the byte layout is preserved by the
                    // deferred index-ordered merge. See the single-part site
                    // for the full rationale.
                    var trackFiles = new MidiFile[part.Tracks.Count];

                    void RunPass(Func<TrackRole, bool> rolePredicate, bool? pass1c = null, bool? pass1d = null)
                    {
                        for (int i = 0; i < part.Tracks.Count; i++)
                        {
                            var cfg = part.Tracks[i];
                            if (!rolePredicate(cfg.Role)) continue;
                            if (pass1c.HasValue && ComposesInPass1c(cfg, part.Connection) != pass1c.Value) continue;
                            if (pass1d.HasValue && ComposesInPass1d(cfg, ctx, part) != pass1d.Value) continue;

                            // Deterministically seed a RNG for THIS track in
                            // THIS rep (derived from the caller-supplied base
                            // seed when present). Keyed on (role, musicianId)
                            // — never on compose order.
                            var trackSeed = ResolveTrackSeedSong(
                                baseSeed, entry.PartIndex, rep, cfg.Role, cfg.MusicianId);

                            var trackRng = new System.Random(trackSeed);

                            trackFiles[i] = GenerateOne(part, cfg, channelMap[i],
                                bpm, partTicks, cursorTicks, ctx, producedByRole,
                                trackRng, trackSeed);
                        }
                    }

                    // MGP-COMP-ACCENT-1 (V4, D1=D): PASS 0 — Rhythm, the
                    // onset and accent publisher, before EVERY listener,
                    // the Backing included (chords follow the accents).
                    // Rhythm reads no harmony, so moving it ahead of the
                    // Backing changes no byte; list order, channels and
                    // per-track seeds never depended on compose order
                    // (ORDER-1).
                    // WH-1d (D1 = A′): the harmonic-rhythm plan, before PASS 0.
                    PrepassHarmonicRhythm(part, ctx,
                        c => ResolveTrackSeedSong(baseSeed, entry.PartIndex, rep, c.Role, c.MusicianId),
                        c => null);
                    // V7x (D1 = A): the melody's turns, for the bass that answers.
                    if (ctx != null) { ctx.connection = part.Connection; ctx.connectionTable = part.ConnectionTable; ctx.melodyTurns = MelodyTurnsOf(part); ctx.melodyCall = null; ctx.bassAnswerOnsets = null; ctx.ruleSung = null; ctx.ruleStep = 0; ctx.ruleScale = null; }
                    RunPass(role => role == TrackRole.Rhythm);
                    // PASS 0b: Backing — the shared-harmony publisher.
                    RunPass(role => role == TrackRole.Backing);
                    // PASS 1b: everything except Backing, Rhythm and Harmony.
                    RunPass(role => role != TrackRole.Backing
                                 && role != TrackRole.Rhythm
                                 && role != TrackRole.Harmony, pass1c: false, pass1d: false);
                    // V7 (D3): PASS 1c — a melody that listens to the band
                    // composes after the bass, to hear its claims. Off = empty.
                    RunPass(role => role == TrackRole.Melody, pass1c: true);
                    // V7x (echo): PASS 1d — a bass that echoes the voice
                    // composes after it. Off = empty.
                    RunPass(role => role == TrackRole.Bassline, pass1d: true);
                    // Slice 4 (R4-2): the fill inside the answer plays its rhythm.
                    ApplyTurnFill(part, ctx, trackFiles, cursorTicks, partTicks);
                    ApplyRuleMirror(part, ctx, trackFiles, channelMap, cursorTicks);
                    // PASS 2: Harmony (reads Melody via the caches).
                    RunPass(role => role == TrackRole.Harmony);

                    // Deferred merge in track-LIST index order: the chunk
                    // sequence is byte-identical to the pre-ORDER-1 layout
                    // whenever per-track content is unchanged, regardless of
                    // compose order.
                    for (int i = 0; i < trackFiles.Length; i++)
                        if (trackFiles[i] != null)
                            MergeInto(fullSong, trackFiles[i]);

                    // Boundary event at exact end (safety)
                    long endTick = cursorTicks + partTicks;
                    metaMgr.Objects.Add(new TimedEvent(
                        new ControlChangeEvent((SevenBitNumber)(byte)ControlName.AllSoundOff, (SevenBitNumber)0)
                        { Channel = (FourBitNumber)MidiGenerator.MetronomeChannel }, endTick));

                    // Advance to next repetition
                    cursorTicks += partTicks;
                    part.Measures = hostMeasures;
                }
            }

            metaMgr.Dispose();
            if (_settings?.logGenerator == true) LogTrackEnds(fullSong, "Song");
            return fullSong;
        }

        public PartRender GenerateSinglePart(
            SongConfig.PartConfig part,
            IReadOnlyList<TrackRole> rolesForChannels,
            int partIndex,
            int? bpmOverride = null,
            Dictionary<MusicianTrackKey, MIDIInstrumentSO> instrumentOverrides = null,
            int? seedOverride = null,
            IReadOnlyDictionary<MusicianTrackKey, PatternDataSO> patternOverrides = null,
            IReadOnlyDictionary<MusicianTrackKey, float> mixGains = null,
            ChordProgressionData defaultProgression = null)
        {
            // JAZZ-ESTILOS-1: the card may lend the part its progression's length, for
            // this render only. The host's value comes back after it, so the host's
            // cache keys (which read part.Measures before rendering) never move.
            int hostMeasures = part != null ? part.Measures : 0;
            try
            {
                if (part?.Tracks != null)
                {
                    int seed = ResolveBaseSeed(seedOverride, _settings.defaultSeed);
                    part.Measures = AdoptedMeasuresOf(part, hostMeasures,
                        c => ResolveTrackSeedPart(seed, partIndex, c.Role, c.MusicianId),
                        c => patternOverrides != null &&
                             patternOverrides.TryGetValue(new MusicianTrackKey(c.MusicianId, c.Role), out var po)
                             ? po : null);
                }
                return GenerateSinglePartCore(part, rolesForChannels, partIndex, bpmOverride,
                    instrumentOverrides, seedOverride, patternOverrides, mixGains, defaultProgression);
            }
            finally
            {
                if (part != null) part.Measures = hostMeasures;
            }
        }

        /// <summary>Longest part a card may ask for with adoptProgressionLength.</summary>
        public const int MaxAdoptedMeasures = 16;

        /// <summary>
        /// JAZZ-ESTILOS-1: the part length for a progression of <paramref name="progMeasures"/>
        /// bars: the nearest whole number of turns (at least one) when the part cannot
        /// hold it evenly. Unchanged when it already fits, when the host shortened the
        /// part below 8 bars on purpose, or when the result would pass
        /// <see cref="MaxAdoptedMeasures"/>.
        /// </summary>
        public static int AdoptedMeasures(int partMeasures, int progMeasures)
        {
            if (partMeasures < 8 || progMeasures < 1 || partMeasures % progMeasures == 0) return partMeasures;
            int turns = Math.Max(1, (int)Math.Round(partMeasures / (double)progMeasures, MidpointRounding.AwayFromZero));
            int adopted = turns * progMeasures;
            return adopted > MaxAdoptedMeasures ? partMeasures : adopted;
        }

        /// <summary>
        /// Works out, before anything composes, which progression the first Backing card
        /// with adoptProgressionLength will play: the render override, else the card's
        /// pick with the track's own seed (its rng's first draw, as in
        /// ChordTrackComposer.PrepassHarmonicRhythm). Publishes nothing.
        /// </summary>
        private int AdoptedMeasuresOf(SongConfig.PartConfig part, int hostMeasures,
            Func<SongConfig.PartConfig.TrackConfig, int> seedOf,
            Func<SongConfig.PartConfig.TrackConfig, PatternDataSO> overrideOf)
        {
            foreach (var cfg in part.Tracks)
            {
                if (cfg == null || cfg.Role != TrackRole.Backing) continue;
                if (!(cfg.Parameters?.Style is BackingCardConfigSO card) || !card.adoptProgressionLength) continue;
                var prog = overrideOf(cfg) as ChordProgressionData
                           ?? card.PickProgressionOverride(new System.Random(seedOf(cfg)),
                                  part.TimeSignature, _settings, out _, verbose: false);
                if (prog == null || prog.events == null || prog.events.Count == 0) return hostMeasures;
                int adopted = AdoptedMeasures(hostMeasures, prog.Measures);
                if (adopted != hostMeasures && _settings?.logGenerator == true)
                    Debug.Log($"{LogTag} AdoptProgressionLength: part '{part.Name}' {hostMeasures} -> {adopted} " +
                              $"bars (progression '{prog.name}', {prog.Measures} bars; card '{card.name}').");
                return adopted;
            }
            return hostMeasures;
        }

        private PartRender GenerateSinglePartCore(
            SongConfig.PartConfig part,
            IReadOnlyList<TrackRole> rolesForChannels,
            int partIndex,
            int? bpmOverride = null,
            Dictionary<MusicianTrackKey, MIDIInstrumentSO> instrumentOverrides = null,
            int? seedOverride = null,
            IReadOnlyDictionary<MusicianTrackKey, PatternDataSO> patternOverrides = null,
            IReadOnlyDictionary<MusicianTrackKey, float> mixGains = null,
            ChordProgressionData defaultProgression = null)
        {
            if (part == null || part.Tracks == null || part.Tracks.Count == 0)
                return new PartRender { merged = new MidiFile(), stemsByMusician = new(), partTicks = 0, bpm = 120 };

            // MGP-ALWTTT-SEED-1: resolve the base seed once per render call.
            // Null => bit-identical to previous behavior (defaultSeed).
            int baseSeed = ResolveBaseSeed(seedOverride, _settings.defaultSeed);

            var full = new MidiFile();
            var metaChunk = new TrackChunk();
            full.Chunks.Add(metaChunk);
            var metaMgr = metaChunk.ManageTimedEvents();

            // --- Tempo / TS / timing ---
            // BPM-DET-1 (D-BPM1=A): bpmOverride (host) > part.ExplicitBpm >
            // seeded roll. ExplicitBpm becomes a live reader here and in
            // GenerateSong; for every current caller it is null and/or an override
            // is supplied, so the golden bpmOverride path stays bit-identical.
            int bpm = bpmOverride
                ?? part.ExplicitBpm
                ?? RollTempoBpm(ResolveTempoSeed(baseSeed, partIndex),
                                part.TempoRange, TempoRule.MultiplesOfTen);
            if (_settings?.logGenerator == true)
            {
                Debug.Log($"{LogTag} [BPM] Part='{part.Name}' idx={partIndex} " +
                          $"chosenBPM={bpm} (override={(bpmOverride.HasValue ? "yes" : "no")})");
            }
            var tempoMap = TempoMap.Create(Tempo.FromBeatsPerMinute(bpm));

            int tsNum = TimeSignatureProperties[part.TimeSignature].BeatsPerMeasure;
            int tsDen = TimeSignatureProperties[part.TimeSignature].BeatUnit;

            // Stamp TS & tempo at tick 0
            metaMgr.Objects.Add(new TimedEvent(new TimeSignatureEvent((byte)tsNum, (byte)tsDen, 24, 8), 0));
            int usPerQuarter = Mathf.RoundToInt(60000000f / Mathf.Max(1, bpm));
            metaMgr.Objects.Add(new TimedEvent(new SetTempoEvent(usPerQuarter), 0));

            var beatSpan = GetBeatSpan(part.TimeSignature);
            long ticksPerBeat = TimeConverter.ConvertFrom(beatSpan, tempoMap);
            long ticksPerMeasure = ticksPerBeat * tsNum;
            long partTicks = ticksPerMeasure * Math.Max(1, part.Measures);

            var metro = GenerateMetronomeTrackFile(
                part.TimeSignature, bpm, part.Measures, bankNumber: 1, presetNumber: 0);
            // no shift needed (single-part render starts at 0)
            MergeInto(full, metro);

            // --- Per-part caches (identical concept to GenerateSong) ---
            var progressionByPart = new Dictionary<SongConfig.PartConfig, ChordProgressionData>();

            // MGP-ALWTTT-BASS-SOLO-1 (D-SOLO-SRC=A / D-SOLO-SURF=A2): host-supplied
            // default progression, pre-seeded into the shared cache before the
            // track passes so every harmony consumer (Bassline, Melody,
            // Harmony) sees it via GetProgressionForPart.
            // MGP-ALWTTT-BASS-ORDER-1 (D-ORD-GUARD=A): the guard is no longer
            // "any Backing present" but a STATIC harmony-source sniff — an
            // articulation-only Backing card (no override, no valid palette
            // entry, no authored Pattern, no per-render override) does NOT
            // displace the default; the Backing composer consumes the seeded
            // default via its shared-cache step instead of going procedural.
            // Still a pure dictionary write: zero rng draws (D-SOLO-DET);
            // null => byte-identical.
            var seedResult = TrySeedDefaultProgression(
                part, defaultProgression, progressionByPart, patternOverrides);
            var melodyByPartAndMusician = new Dictionary<SongConfig.PartConfig, Dictionary<string, List<MidiGenerator.GuideNote>>>();
            var producedByRole = new Dictionary<TrackRole, MidiFile>();
            // MGP-ALWTTT-BASS-POCKET-1 (D-PKT-SRC=B): rhythm onset channel,
            // list-backed so "first publisher" is publication order.
            var rhythmOnsetsByPart =
                new Dictionary<SongConfig.PartConfig,
                List<(string musicianId, List<MidiGenerator.RhythmOnset> onsets)>>();
            // MGP-DRUM-ACCENT-1 (D1=A): role-keyed accent channel.
            var accentsByPart = NewAccentStore();

            // --- GenContext (same delegates as GenerateSong) ---
            var partSeed = ResolvePartContextSeed(baseSeed, partIndex);
            var ctx = new MidiGenerator.GenContext
            {
                Settings = _settings,
                rng = new System.Random(partSeed),
                songSeed = baseSeed,   // MGP-BASS-PALETTE-1
                ChordVoicer = _voicer,
                chordVoicingPreset = _settings.voiceLeading,
                DefaultMelodicInstrument = part.Tracks.FirstOrDefault(t => t.Instrument != null)?.Instrument,

                GetTrackForRole = (p, role) => producedByRole.TryGetValue(role, out var f) ? f : null,

                ExtractMonophonicNotes = (mf) =>
                    mf?.GetNotes()?.OrderBy(n => n.Time).ToList()
                    ?? new List<Melanchall.DryWetMidi.Interaction.Note>(),

                FindChordEventAt = (prog, tmap, ts, absTicks) => prog?.FindChordEventAt(tmap, ts, absTicks),

                // chord progression cache
                GetProgressionForPart = (p) =>
                {
                    if (progressionByPart.TryGetValue(p, out var pr)) return pr;
                    return FindProgressionForPart(p);
                },
                SetProgressionForPart = CreateSetProgressionForPart(progressionByPart),

                // tonality profile lookup delegated to settings
                GetTonalityProfileForPart = (p) =>
                {
                    return _settings != null ? _settings.GetProfileForTonality(p.Tonality) : null;
                },

                // melody cache (per part, per musician)
                GetMelodyForPartMusician = (p, musicianId) =>
                {
                    if (melodyByPartAndMusician.TryGetValue(p, out var dictForPart) &&
                        !string.IsNullOrEmpty(musicianId) &&
                        dictForPart.TryGetValue(musicianId, out var guideNotes))
                        return guideNotes;
                    return null;
                },
                SetMelodyForPartMusician = (p, musicianId, guideNotes) =>
                {
                    if (string.IsNullOrEmpty(musicianId) || guideNotes == null) return;

                    if (!melodyByPartAndMusician.TryGetValue(p, out var dictForPart))
                    {
                        dictForPart = new Dictionary<string, List<MidiGenerator.GuideNote>>();
                        melodyByPartAndMusician[p] = dictForPart;
                    }
                    dictForPart[musicianId] = guideNotes;

                    if (_settings?.logGenerator == true)
                        Debug.Log($"<color=yellow>{LogTag} Cached melody for part '{p.Name}' " +
                                  $"musician='{musicianId}' notes={guideNotes.Count}</color>");
                },
                GetFirstMelodyMusicianIdForPart = (p) =>
                {
                    if (melodyByPartAndMusician.TryGetValue(p, out var dictForPart))
                    {
                        foreach (var kvp in dictForPart)
                        {
                            var musId = kvp.Key;
                            var notes = kvp.Value;
                            if (!string.IsNullOrEmpty(musId) && notes != null && notes.Count > 0)
                                return musId;
                        }
                    }
                    return null;
                },

                // MGP-ALWTTT-BASS-POCKET-1 (D-PKT-SRC=B)
                SetRhythmOnsetsForPartMusician =
                    CreateSetRhythmOnsetsForPartMusician(rhythmOnsetsByPart, _settings),
                GetRhythmOnsetsForPart =
                    CreateGetRhythmOnsetsForPart(rhythmOnsetsByPart),

                // MGP-DRUM-ACCENT-1 (D1=A)
                SetAccentsForPartMusician =
                    CreateSetAccentsForPartMusician(accentsByPart, _settings),
                GetAccentsForPart =
                    CreateGetAccentsForPart(accentsByPart)
            };

            // Channel allocation must mirror the session channel layout
            var channelMap =
                BuildChannelMap((rolesForChannels ?? Array.Empty<TrackRole>()).ToList());


            var render = new PartRender { merged = full, partTicks = partTicks, bpm = bpm };

            // MGP-ALWTTT-BASS-ORDER-1 (D-ORD-MECH=A): per-track compose slots,
            // merged AFTER all passes in track-LIST index order — compose
            // order and byte layout are decoupled.
            var trackFiles = new MidiFile[part.Tracks.Count];

            // Local helper: run one generation “pass” controlled by a role predicate
            void GeneratePass(Func<TrackRole, bool> rolePredicate, bool? pass1c = null, bool? pass1d = null)
            {
                for (int i = 0; i < part.Tracks.Count; i++)
                {
                    var cfg = part.Tracks[i];
                    if (!rolePredicate(cfg.Role)) continue;
                    if (pass1c.HasValue && ComposesInPass1c(cfg, part.Connection) != pass1c.Value) continue;
                    if (pass1d.HasValue && ComposesInPass1d(cfg, ctx, part) != pass1d.Value) continue;

                    // MGP-ALWTTT-DBG-1: all per-track lookups keyed on
                    // (musicianId, role) — D-DBG1=A.
                    var trackKey = new MusicianTrackKey(cfg.MusicianId, cfg.Role);

                    // Honor pinned instrument, if any
                    if (instrumentOverrides != null
                        && !string.IsNullOrEmpty(cfg.MusicianId)
                        && instrumentOverrides.TryGetValue(trackKey, out var inst)
                        && inst != null)
                    {
                        if (_settings?.logGenerator == true)
                            Debug.Log($"{LogTag} [Override] Using pinned instrument '{inst.InstrumentName}' for mus='{cfg.MusicianId}' role={cfg.Role}.");
                        cfg.Instrument = inst; // composer must honor this
                    }

                    // MGP-ALWTTT-DBG-3 (Ask C): per-render pattern override for
                    // THIS track only. Stateless: looked up per call and handed
                    // to GenerateOne, which swap/restores it on the context.
                    PatternDataSO patternOverride = null;
                    if (patternOverrides != null &&
                        patternOverrides.TryGetValue(trackKey, out var po))
                    {
                        patternOverride = po;
                    }

                    // MGP-MIX-1 (D-MIX-2=A / D-MIX-4=A): per-render mix gain
                    // for THIS track only. Stateless per call, same discipline
                    // as patternOverride. Rhythm entries are ignored in v1:
                    // every Rhythm track lives on shared channel 9, so a
                    // per-musician CC7 there would leak across drummers.
                    float? mixGain = null;
                    if (mixGains != null &&
                        mixGains.TryGetValue(trackKey, out var mg))
                    {
                        if (cfg.Role == TrackRole.Rhythm)
                        {
                            Debug.LogWarning(
                                $"{LogTag} [MixGain] Rhythm entries are " +
                                $"ignored in v1 (shared channel 9) — " +
                                $"mus='{cfg.MusicianId}'. No CC7 emitted.");
                        }
                        else
                        {
                            mixGain = mg;
                        }
                    }

                    // MGP-ALWTTT-DBG-1 (Ask A): collection sink. The composer
                    // fills the content fields; identity (musicianId, role) is
                    // stamped HERE, authoritatively, from the track config.
                    void CollectResolved(ResolvedTrackChoice choice)
                    {
                        if (choice == null) return;
                        choice.musicianId = cfg.MusicianId;
                        choice.role = cfg.Role;
                        render.resolvedByTrack[trackKey] = choice;
                    }

                    // Deterministic per-track RNG (derived from the caller-supplied
                    // base seed when present).
                    var trackSeed = ResolveTrackSeedPart(baseSeed, partIndex, cfg.Role, cfg.MusicianId);
                    var trackRng = new System.Random(trackSeed);

                    trackFiles[i] = GenerateOne(part, cfg, channelMap[i], bpm,
                        partTicks, cursorTicks: 0, ctx, producedByRole, trackRng,
                        trackSeed, patternOverride, CollectResolved,
                        mixGain,
                        // MGP-MIX-1 (D-MIX-5=A): record what was actually
                        // emitted; keyed identically to every other surface.
                        cc7 => render.appliedCc7ByTrack[trackKey] = cc7);

                    // Report back the actually-used instrument so caller can pin it
                    if (!string.IsNullOrEmpty(cfg.MusicianId) && cfg.Instrument != null)
                        render.melInstByMusician[trackKey] = cfg.Instrument;
                }
            }

            // MGP-ALWTTT-BASS-ORDER-1 (D-ORD-MECH=A): PASS 0 — the Backing
            // track(s) compose FIRST, unconditionally, so the shared harmony
            // (render override / card pick / seeded default / authored
            // Pattern / procedural) is resolved, TS-normalized, requalified
            // and PUBLISHED before any consumer (Bassline, Melody) composes.
            // Track-LIST order stays untouched — channels, ChannelRoles and
            // the per-track seeds never depended on compose order — and the
            // byte layout is preserved by the deferred index-ordered merge
            // below. This closes F-BASS-ORDER-1 (bass-before-backing play
            // order rendered permanent silence) by construction.
            // MGP-COMP-ACCENT-1 (V4, D1=D): PASS 0 — Rhythm first (the onset
            // and accent publisher), so every listener — the Backing
            // included — hears it whatever the track-list order. Rhythm
            // reads no harmony, so running it before the Backing changes no
            // byte. Interim rule: queue session 3 ("the entry order leads")
            // may replace it.
            // WH-1d (D1 = A′): the harmonic-rhythm plan, before PASS 0, with
            // the same per-track seed and per-render override the Backing gets.
            PrepassHarmonicRhythm(part, ctx,
                c => ResolveTrackSeedPart(baseSeed, partIndex, c.Role, c.MusicianId),
                c => patternOverrides != null &&
                     patternOverrides.TryGetValue(new MusicianTrackKey(c.MusicianId, c.Role), out var hrPo)
                     ? hrPo : null);
            // V7x (D1 = A): the melody's turns, for the bass that answers.
            if (ctx != null) { ctx.connection = part.Connection; ctx.connectionTable = part.ConnectionTable; ctx.melodyTurns = MelodyTurnsOf(part); ctx.melodyCall = null; ctx.bassAnswerOnsets = null; ctx.ruleSung = null; ctx.ruleStep = 0; ctx.ruleScale = null; }

            GeneratePass(role => role == TrackRole.Rhythm);

            // PASS 0b: Backing — the shared-harmony publisher (ORDER-1).
            GeneratePass(role => role == TrackRole.Backing);

            // PASS 1b: everything except Backing, Rhythm and Harmony
            GeneratePass(role => role != TrackRole.Backing
                              && role != TrackRole.Rhythm
                              && role != TrackRole.Harmony, pass1c: false, pass1d: false);

            // V7 (D3): PASS 1c — a melody that listens to the band composes
            // after the bass, to hear its claims. Off = empty pass. Seeds
            // never depended on compose order (ORDER-1).
            GeneratePass(role => role == TrackRole.Melody, pass1c: true);

            // V7x (echo): PASS 1d — a bass that echoes the voice composes
            // after it, to read what it sang (ctx.melodyCall). Off = empty.
            GeneratePass(role => role == TrackRole.Bassline, pass1d: true);
            // Slice 4 (R4-2): the fill inside the answer plays its rhythm.
            ApplyTurnFill(part, ctx, trackFiles, 0, partTicks);
            ApplyRuleMirror(part, ctx, trackFiles, channelMap, 0);

            // PASS 2: only Harmony
            GeneratePass(role => role == TrackRole.Harmony);

            // MGP-ALWTTT-BASS-ORDER-1 (D-ORD-MECH=A): deferred merge in
            // track-LIST index order — the merged chunk sequence [meta,
            // metro, track0..N] is byte-identical to the pre-ORDER-1 layout
            // whenever per-track content is unchanged, regardless of compose
            // order.
            for (int i = 0; i < trackFiles.Length; i++)
                if (trackFiles[i] != null) MergeInto(full, trackFiles[i]);

            // Safety boundary at exact end of the part
            long endTick = partTicks; // cursorTicks = 0 in single-part
            metaMgr.Objects.Add(new TimedEvent(
                new ControlChangeEvent(
                    (SevenBitNumber)(byte)ControlName.AllSoundOff, (SevenBitNumber)0)
                { Channel = (FourBitNumber)MidiGenerator.MetronomeChannel }, endTick));

            // --- Collect stems by (musicianId, role) — MGP-ALWTTT-DBG-1 (ID-1=A):
            // the tag itself carries both fields ("mus:{id}:{role}", stamped by
            // TagTrackWithMusician in GenerateOne), so the chunk remains the
            // single source of its own identity (no side maps to keep in sync).
            render.stemsByMusician = new Dictionary<MusicianTrackKey, MidiFile>();
            foreach (var chunk in full.GetTrackChunks())
            {
                var tag = chunk.Events.OfType<TextEvent>()
                            .FirstOrDefault(te => te.Text != null && te.Text.StartsWith("mus:"));
                if (tag != null && TryParseMusicianTag(tag.Text, out var musId, out var role))
                {
                    var stemFile = new MidiFile(new TrackChunk(chunk.Events.ToArray()));
                    render.stemsByMusician[new MusicianTrackKey(musId, role)] = stemFile;
                }
            }

            metaMgr.Dispose();
            if (_settings?.logGenerator == true) LogTrackEnds(full, $"Part[{partIndex}]");

            // MGP-ALWTTT-BASS-ORDER-1 (D-ORD-RB): stamp which source won the
            // shared progression this render.
            StampSharedProgressionReadback(render, part, seedResult, defaultProgression);

            // MGP-MEL-1 P7 (D6=B): snapshot the winning shared progression as
            // a runtime clone (keep the cache instance's name so the identity
            // matches sharedProgressionAssetName -- no "(Clone)" drift). Pure
            // dictionary read + Instantiate: zero rng draws.
            if (progressionByPart.TryGetValue(part, out var sharedProg) &&
                sharedProg != null)
            {
                // MGP-HARM-LEVEL-2: with a harmonic level, carry the progression BEFORE the
                // level. Instantiate drops the [NonSerialized] "already arranged" mark, so an
                // arranged snapshot imposed on the next render would be arranged on top of
                // itself, one more ornament per loop. No level = the same object as before.
                var carried = sharedProg.harmonicLevelSource != null
                    ? sharedProg.harmonicLevelSource : sharedProg;
                var snapshot = UnityEngine.Object.Instantiate(carried);
                snapshot.name = sharedProg.name;
                render.sharedProgressionData = snapshot;
            }

            return render;
        }

        // MGP-ALWTTT-BASS-ORDER-1 (D-ORD-MECH=A): composes, trims, tags,
        // gains and SHIFTS one track, then RETURNS it — the physical merge is
        // deferred to the caller, which merges all slots in track-LIST index
        // order after the passes. Null return = nothing composed (missing
        // factory / null composer), slot stays empty.
        private MidiFile GenerateOne(
            SongConfig.PartConfig part,
            SongConfig.PartConfig.TrackConfig cfg,
            int channel,
            int bpm,
            long partTicks,
            long cursorTicks,
            MidiGenerator.GenContext ctx,
            IDictionary<TrackRole, MidiFile> producedByRole,
            System.Random rng,
            int trackSeed,
            // MGP-ALWTTT-DBG (Ask C / Ask A): both trailing params are
            // stateless per call and default to null — GenerateSong passes
            // nothing (no override channel, no PartRender to collect into).
            PatternDataSO patternOverride = null,
            Action<ResolvedTrackChoice> reportResolved = null,
            // MGP-MIX-1: stateless per call, defaults preserve the exact
            // 1.1.0 behavior. mixGain is pre-filtered by the caller (Rhythm
            // never reaches here with a value; D-MIX-4=A).
            float? mixGain = null,
            Action<int> reportAppliedCc7 = null)
        {
            if (!_factories.TryGetValue(cfg.Role, out var factory))
            {
                Debug.LogWarning($"{LogTag} No composer factory for role {cfg.Role}");
                return null;
            }

            // Ask the factory to build the right composer for THIS track
            var composer = factory.CreateFor(part, cfg, ctx);
            if (composer == null)
            {
                Debug.LogWarning($"{LogTag} Factory returned null composer for role {cfg.Role}");
                return null;
            }

            if (_settings?.logGenerator == true)
            {
                Debug.Log($"{LogTag} Start part='{part.Name}' role={cfg.Role} " +
                    $"ch={channel} inst={InstName(cfg)}" +
                    $"@tick={cursorTicks} lenTicks={partTicks}");
            }

            var prev = ctx.rng;
            if (rng != null) ctx.rng = rng;
            // MGP-ALWTTT-ARTIC-1: expose the seed int behind trackRng so
            // composers can derive dedicated substreams (same swap/restore
            // discipline as rng).
            var prevSeed = ctx.trackSeed;
            ctx.trackSeed = trackSeed;
            // MGP-ALWTTT-DBG (D-DBG2=A / D-DBG4=A): install the per-render
            // pattern override and the readback sink for exactly the duration
            // of THIS Compose — the same swap/restore discipline as rng and
            // trackSeed, so neither can leak across tracks or renders.
            var prevOverride = ctx.patternOverride;
            ctx.patternOverride = patternOverride;
            var prevReport = ctx.ReportResolved;
            ctx.ReportResolved = reportResolved;

            var trackFile = composer.Compose(part, cfg, bpm, channel, ctx);

            ctx.ReportResolved = prevReport;
            ctx.patternOverride = prevOverride;
            ctx.trackSeed = prevSeed;
            if (rng != null) ctx.rng = prev;

            int trimmedMeta = TrimFileToLength(trackFile, partTicks);
            if (trimmedMeta > 0 && _settings?.logGenerator == true)
                Debug.Log($"{LogTag} [LOOP-1] {cfg.Role} '{cfg.MusicianId}': {trimmedMeta} " +
                          $"meta event(s) past the part end (tick {partTicks}) removed.");
            TagTrackWithMusician(trackFile, cfg.MusicianId, cfg.Role);

            // MGP-MIX-1 (D-MIX-1=A / D-MIX-3): consumer mix gain, applied as
            // one CC7 on this track's channel, in the generated bytes (never a
            // playback-layer state — IMixController is a separate, live-mix
            // concern). Multiplicative law: effective = volume01 * gain,
            // identity mapped to the GM channel-volume default (100), so
            // gain 1.0 is level-neutral and gains up to 1.27 have headroom.
            // volume01=0 or gain=0 => CC7=0: the track is muted but its note
            // events remain in the file. Applied BEFORE ShiftFile so the CC7
            // travels with the bank/patch preamble to the part start. No RNG,
            // no seed involvement — determinism is by construction.
            if (mixGain.HasValue)
            {
                float vol01 = cfg.Instrument != null ? cfg.Instrument.volume01 : 1f;
                int cc7 = Mathf.Clamp(
                    Mathf.RoundToInt(vol01 * mixGain.Value * 100f), 0, 127);
                MidiGenerator.ApplyChannelVolume(trackFile, channel, cc7);
                reportAppliedCc7?.Invoke(cc7);

                if (_settings?.logGenerator == true)
                {
                    Debug.Log($"{LogTag} [MixGain] mus='{cfg.MusicianId}' " +
                              $"role={cfg.Role} ch={channel} vol01={vol01:0.###} " +
                              $"gain={mixGain.Value:0.###} => CC7={cc7}");
                }
            }

            if (_settings?.logGenerator == true)
            {
                var (tracks0, notes0, last0) = Inspect(trackFile);
                Debug.Log(
                    $"{LogTag} Trimmed [{cfg.Role}] ch={channel} inst='{InstName(cfg)}' " +
                    $"pattern='{PatternName(cfg)}' tracks={tracks0} notes={notes0} " +
                    $"lastTickRelative={last0} lenTicks={partTicks}");
            }

            ShiftFile(trackFile, cursorTicks);

            // ORDER-1: publication for cross-track reads happens at COMPOSE
            // time (unchanged position relative to this track's own compose);
            // the physical MergeInto is deferred to the caller's index-ordered
            // merge, so chunk order follows the track LIST, not compose order.
            producedByRole[cfg.Role] = trackFile;

            if (_settings?.logGenerator == true)
            {
                var (tracks, notes, last) = Inspect(trackFile);
                // Log text kept verbatim for log-tooling compatibility; since
                // ORDER-1 the physical merge happens after the passes.
                Debug.Log(
                    $"{LogTag} Merged [{cfg.Role}] ch={channel} inst='{InstName(cfg)}' " +
                    $"pattern='{PatternName(cfg)}' tracks={tracks} notes={notes} " +
                    $"lastTickAbsolute={last} cursorTicks={cursorTicks} lenTicks={partTicks}");
            }

            return trackFile;
        }

        // ---------- Helpers (assembly concerns) ----------

        private static MidiFile GenerateMetronomeTrackFile(
            MusicTheory.MusicTheory.TimeSignature timeSignature,
            int bpm,
            int measures,
            int bankNumber = 1, int presetNumber = 0)
        {
            var ts = GetTimeSignatureDetails(timeSignature, bpm);
            var tic = Melanchall.DryWetMidi.MusicTheory.Notes.D5;
            var tac = Melanchall.DryWetMidi.MusicTheory.Notes.DSharp5;

            var pb = new PatternBuilder().MoveToStart();
            for (int m = 0; m < measures; m++)
            {
                for (int beat = 0; beat < ts.BeatsPerMeasure; beat++)
                {
                    var beatSpan = GetBeatSpan(timeSignature);
                    pb.Note(beat == 0 ? tic : tac, beatSpan);
                }
            }

            var pattern = pb.Build();
            var tempoMap = TempoMap.Create(Tempo.FromBeatsPerMinute(bpm));
            var file = pattern.ToFile(tempoMap);

            SetBankAndPatch(file, bankNumber, presetNumber, MidiGenerator.MetronomeChannel);
            ForceChannel(file, MidiGenerator.MetronomeChannel);
            return file;
        }

        private static void SetBankAndPatch(MidiFile mf, int bankNumber, int presetNumber, int channel)
        {
            foreach (var chunk in mf.GetTrackChunks())
            {
                int msb = bankNumber; // MPTK expects MSB=bank, LSB=0
                int lsb = 0;

                chunk.Events.Insert(0, new ControlChangeEvent((SevenBitNumber)0, (SevenBitNumber)msb)
                { Channel = (FourBitNumber)channel, DeltaTime = 0 });

                chunk.Events.Insert(1, new ControlChangeEvent((SevenBitNumber)32, (SevenBitNumber)lsb)
                { Channel = (FourBitNumber)channel, DeltaTime = 0 });

                chunk.Events.Insert(2, new ProgramChangeEvent((SevenBitNumber)presetNumber)
                { Channel = (FourBitNumber)channel, DeltaTime = 1 });
            }
        }

        private static void ForceChannel(MidiFile file, int channel)
        {
            foreach (var ev in file.GetTrackChunks().SelectMany(c => c.Events))
                if (ev is ChannelEvent ce) ce.Channel = (FourBitNumber)channel;
        }

        private static List<int> BuildChannelMap(List<TrackRole> roles)
        {
            var map = Enumerable.Repeat(-1, roles?.Count ?? 0).ToList();
            var used = new HashSet<int>();

            // Drums → ch 9
            for (int i = 0; i < map.Count; i++)
                if (roles[i] == TrackRole.Rhythm) { map[i] = 9; used.Add(9); }

            int Next()
            {
                for (int ch = 0; ch < 16; ch++)
                    if (ch != 9 && !used.Contains(ch)) { used.Add(ch); return ch; }
                return 0;
            }

            for (int i = 0; i < map.Count; i++) if (map[i] == -1) map[i] = Next();
            return map;
        }

        private static void ShiftFile(MidiFile file, long offset)
        {
            foreach (var chunk in file.GetTrackChunks())
                using (var mgr = chunk.ManageTimedEvents())
                    foreach (var te in mgr.Objects) te.Time += offset;
        }

        private static void MergeInto(MidiFile target, MidiFile source)
        {
            foreach (var chunk in source.GetTrackChunks())
                target.Chunks.Add(chunk.Clone());
        }

        // MGP-ALWTTT-DBG-1 (ID-1=A): the "mus:" tag now carries the role —
        // "mus:{musicianId}:{TrackRole}" — because a musicianId alone cannot
        // disambiguate a musician owning two roles. The tag format is internal
        // surface (stamped and parsed only here); parse tolerates ':' inside
        // musicianId by treating the LAST segment as the role. A legacy
        // "mus:{id}" tag (no role segment) fails the parse and is skipped —
        // stamping and collection change together in this file, so no mixed
        // state exists within a render.
        private static void TagTrackWithMusician(
            MidiFile trackFile, string musicianId, TrackRole role)
        {
            var chunk = trackFile.GetTrackChunks().FirstOrDefault();
            if (chunk == null || string.IsNullOrEmpty(musicianId)) return;
            chunk.Events.Insert(0, new TextEvent(FormatMusicianTag(musicianId, role)));
        }

        // Internal for test access (Tests/Editor/SongOrchestratorKeyingTests.cs).
        public static string FormatMusicianTag(string musicianId, TrackRole role)
            => $"mus:{musicianId}:{role}";

        // Internal for test access (Tests/Editor/SongOrchestratorKeyingTests.cs).
        public static bool TryParseMusicianTag(
            string text, out string musicianId, out TrackRole role)
        {
            musicianId = null;
            role = default;
            if (string.IsNullOrEmpty(text)) return false;
            if (!text.StartsWith("mus:", StringComparison.Ordinal)) return false;

            var payload = text.Substring(4);
            int sep = payload.LastIndexOf(':');
            if (sep <= 0 || sep >= payload.Length - 1) return false;

            var roleStr = payload.Substring(sep + 1);
            if (!Enum.TryParse(roleStr, out role)) return false;

            musicianId = payload.Substring(0, sep);
            return true;
        }

        /// <returns>Non-channel (meta) events removed past <paramref name="maxTicks"/>.</returns>
        private static int TrimFileToLength(MidiFile file, long maxTicks)
        {
            int removedMeta = 0;
            foreach (var chunk in file.GetTrackChunks())
            {
                chunk.Events.ProcessNotes(
                    action: n =>
                    {
                        long newLen = maxTicks - n.Time;
                        if (newLen < 1) newLen = 1;
                        n.Length = newLen;
                    },
                    match: n => n.Time < maxTicks && n.EndTime > maxTicks
                );

                chunk.Events.RemoveNotes(n => n.Time >= maxTicks);

                using (var evMgr = chunk.ManageTimedEvents())
                {
                    // LOOP-COMPASES-1: every event past the part goes, not only channel
                    // events. A composer's meta tags (the Backing "chd:" chord markers of
                    // an 8-bar progression in a 4-bar part) used to survive the trim and
                    // stretch the file -- and so the loop -- with silent bars.
                    var toRemove = new List<TimedEvent>();
                    foreach (var te in evMgr.Objects)
                        if (te.Time > maxTicks)
                            toRemove.Add(te);
                    foreach (var te in toRemove)
                    {
                        if (!(te.Event is ChannelEvent)) removedMeta++;
                        evMgr.Objects.Remove(te);
                    }
                }
            }
            return removedMeta;
        }

        private static void LogTrackEnds(MidiFile file, string tag = "Song")
        {
            var tempoMap = file.GetTempoMap();
            int idx = 0;
            foreach (var chunk in file.GetTrackChunks())
            {
                var last = chunk.GetTimedEvents().LastOrDefault();
                var secs = last == null
                    ? 0.0
                    : TimeConverter.ConvertTo<MetricTimeSpan>(last.Time, tempoMap).TotalSeconds;
                //Debug.Log($"[{tag}] Track {idx++} last @tick={last?.Time} s={secs:0.###} evt={last?.Event}");
            }
        }

        private static ChordProgressionData FindProgressionForPart(SongConfig.PartConfig part)
        {
            if (part?.Tracks == null) return null;
            foreach (var tr in part.Tracks)
                if (tr?.Role == TrackRole.Backing)
                    return tr.Parameters?.Pattern as ChordProgressionData;
            return null;
        }

        private static (int tracks, int notes, long lastTick) Inspect(MidiFile f)
        {
            if (f == null) return (0, 0, 0);
            var chunks = f.GetTrackChunks().ToList();
            var notes = f.GetNotes().Count();
            var last = chunks.SelectMany(c => c.GetTimedEvents())
                              .Select(te => te.Time).DefaultIfEmpty(0).Max();
            return (chunks.Count, notes, last);
        }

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

        // ── Seed derivation seams (MGP-ALWTTT-SEED-1) ─────────────────────────
        // Internal for test access (Tests/Editor/SongOrchestratorSeedTests.cs).
        // These must stay bit-identical to the pre-batch inline expressions when
        // the caller supplies no seed: baseSeed == settings.defaultSeed reproduces
        // the original strings and arithmetic exactly. Seed POLICY (when the seed
        // changes, what it derives from) is host-side; the package only consumes
        // what it is given and never invents per-render entropy.

        public static int ResolveBaseSeed(int? seedOverride, int defaultSeed)
            => seedOverride ?? defaultSeed;

        // GenerateSong ctx.rng — original operator precedence preserved:
        // (baseSeed + partIndex * 397) ^ rep.
        public static int ResolveRepContextSeed(int baseSeed, int partIndex, int rep)
            => baseSeed + partIndex * 397 ^ rep;

        // GenerateSinglePart ctx.rng.
        public static int ResolvePartContextSeed(int baseSeed, int partIndex)
            => baseSeed + partIndex * 397;

        /// <summary>
        /// WH-1d (D1 = A′): computes the part's harmonic-rhythm plan before any
        /// track composes and leaves it on the context. First Backing track in
        /// LIST order whose card has a plan wins — the same one that publishes
        /// <c>ctx.harmonicRhythm</c> today (the Backing pass runs in list order).
        /// Reads no shared rng; publishes nothing else.
        /// </summary>
        private void PrepassHarmonicRhythm(SongConfig.PartConfig part, MidiGenerator.GenContext ctx,
            Func<SongConfig.PartConfig.TrackConfig, int> seedOf,
            Func<SongConfig.PartConfig.TrackConfig, PatternDataSO> overrideOf)
        {
            if (ctx == null || part?.Tracks == null) return;
            ctx.harmonicRhythmPlan = null;
            ctx.harmonicRhythmChordsOnly = false;
            var composer = new ChordTrackComposer(_settings, _voicer);
            foreach (var cfg in part.Tracks)
            {
                if (cfg == null || cfg.Role != TrackRole.Backing) continue;
                if (!(cfg.Parameters?.Style is BackingCardConfigSO card) ||
                    card.harmonicRhythm == null || !card.harmonicRhythm.IsActive) continue;
                var plan = composer.PrepassHarmonicRhythm(part, cfg, ctx, seedOf(cfg),
                                                          overrideOf(cfg), out _);
                ctx.harmonicRhythmPlan = plan;
                ctx.harmonicRhythmChordsOnly = ChordTrackComposer.CompsInTriplets(card, seedOf(cfg), part.TimeSignature);
                if (_settings?.logGenerator == true)
                    Debug.Log($"{LogTag} WH-1d prepass part='{part.Name}' mus='{cfg.MusicianId}' " +
                              (plan == null ? "no plan (no progression resolved before composing)"
                                            : $"pushed={plan.Count(p => p.ant > 0)}/{plan.Count} " +
                                              $"leads={plan.Count(p => p.HasLead)}"));
                return;
            }
        }

        /// <summary>
        /// MGP-BAND-CONNECTION-4 (R4-2 = B): after every bass has composed, the drum
        /// fills that fall inside the bass's answer are rewritten with the answer's
        /// rhythm (<see cref="DrumTurnFill"/>). Only when the level's row asks for
        /// it, a melody leaves turns and a bass answered; otherwise no drum byte
        /// changes. 4/4 only (as the turns). Every Rhythm track whose card has
        /// fills. Runs before the deferred merge, so stems and song carry it.
        /// </summary>
        private void ApplyTurnFill(SongConfig.PartConfig part, MidiGenerator.GenContext ctx,
            MidiFile[] trackFiles, long cursorTicks, long partTicks)
        {
            if (part == null || ctx == null || trackFiles == null || !ctx.melodyTurns.HasValue ||
                ctx.bassAnswerOnsets == null || ctx.bassAnswerOnsets.Count == 0) return;
            if (BandConnectionTable.TurnFillAt(ctx.connection, ctx.connectionTable) !=
                BandConnectionTable.TurnFill.CloseWithAnswer) return;
            var accents = ctx.GetAccentsForPart?.Invoke(part, TrackRole.Rhythm);
            if (accents == null || accents.Count == 0) return;
            int bpb = GetTimeSignatureDetails(part.TimeSignature).BeatsPerMeasure;
            if (bpb != 4) return;
            var claimed = AccentFollowPlanner.ClaimedBeats(ctx.GetAccentsForPart, part,
                TrackRole.Backing, TrackRole.Bassline);
            for (int i = 0; i < trackFiles.Length && i < part.Tracks.Count; i++)
            {
                var cfg = part.Tracks[i];
                if (cfg == null || cfg.Role != TrackRole.Rhythm || trackFiles[i] == null) continue;
                if (!(trackFiles[i].TimeDivision is TicksPerQuarterNoteTimeDivision tpq) ||
                    tpq.TicksPerQuarterNote <= 0) continue;
                double tpb = tpq.TicksPerQuarterNote;
                var fills = DrumTurnFill.FillsInsideAnswer(accents, bpb, partTicks / tpb, ctx.melodyTurns.Value);
                int changed = DrumTurnFill.Apply(trackFiles[i], cursorTicks, tpb, fills,
                    ctx.bassAnswerOnsets, claimed);
                if (_settings?.logGenerator == true)
                    Debug.Log($"{LogTag} [CONEXION-4] turn fill: part='{part.Name}' mus='{cfg.MusicianId}' " +
                              $"fills in the answer={fills.Count} rewritten={changed}");
            }
        }

        /// <summary>
        /// MGP-BASS-RULE-2: the chords compose before the voice, so their right hand gets the voice upside
        /// down here (<see cref="BassRulePlanner.Mirror"/>), once the voice has sung. Only the first Backing
        /// track whose card asks for it, under a melody that sings by a rule; otherwise no byte changes.
        /// On the same key, a chord note gives way. Runs before the deferred merge, so stems and song carry it.
        /// </summary>
        private void ApplyRuleMirror(SongConfig.PartConfig part, MidiGenerator.GenContext ctx,
            MidiFile[] trackFiles, IReadOnlyList<int> channels, long cursorTicks)
        {
            if (part?.Tracks == null || ctx?.ruleSung == null || trackFiles == null ||
                DrumRulePlanner.StopBarsOf(part) == null) return;
            for (int i = 0; i < trackFiles.Length && i < part.Tracks.Count; i++)
            {
                var cfg = part.Tracks[i];
                if (cfg == null || cfg.Role != TrackRole.Backing || trackFiles[i] == null ||
                    !(cfg.Parameters?.Style is BackingCardConfigSO card) || card.ruleMirror == RuleMirror.Off ||
                    !(cfg.Instrument is MIDIInstrumentSO inst) ||
                    !(trackFiles[i].TimeDivision is TicksPerQuarterNoteTimeDivision tpq)) continue;
                var chunk = trackFiles[i].GetTrackChunks().FirstOrDefault();
                if (chunk == null) continue;

                int tonic = (int)part.RootNote;
                var scale = GetNotesFromScale(GetScaleFromTonality(part.Tonality, part.RootNote), part.RootNote, 4, 7)
                    .Select(n => (((int)n.NoteName - tonic) % 12 + 12) % 12).ToArray();
                var mirror = BassRulePlanner.Mirror(ctx.ruleSung, BassRulePlanner.MirrorFrom(card.ruleMirror, part.Measures),
                    tonic, ctx.ruleScale ?? scale, inst.lowestNote, BassTrackComposer.ResolveRegisterCeiling(inst.octaveMax));
                double tpb = tpq.TicksPerQuarterNote;
                using (var notes = chunk.ManageNotes())
                {
                    foreach (var m in mirror)
                    {
                        long at = cursorTicks + (long)Math.Round(m.s * tpb), length = Math.Max(1L, (long)Math.Round(m.d * tpb));
                        int key = Mathf.Clamp(m.m, 0, 127);
                        foreach (var same in notes.Objects.Where(n => (int)n.NoteNumber == key &&
                                     n.Time < at + length && n.Time + n.Length > at).ToList())
                            if (same.Time < at) same.Length = at - same.Time;
                            else notes.Objects.Remove(same);
                        notes.Objects.Add(new Melanchall.DryWetMidi.Interaction.Note((SevenBitNumber)key, length, at)
                        { Velocity = (SevenBitNumber)Mathf.Clamp(m.v, 1, 127), Channel = (FourBitNumber)channels[i] });
                    }
                }
                if (_settings?.logGenerator == true)
                    Debug.Log($"{LogTag} CANON-1 mirror: part='{part.Name}' mus='{cfg.MusicianId}' {card.ruleMirror}, {mirror.Count} notes");
                return;
            }
        }

        /// <summary>
        /// V7x (MGP-BASS-ANSWER-1, D1 = A): the turns the part's melody leaves, or null.
        /// First Melody track in LIST order whose card renders by figure, listens to the
        /// band and has <c>turnsWithBass</c> on. Pure: reads the cards only, so it can run
        /// before any track composes (the bass composes before the melody that listens).
        /// The window is the planner's: bars 3–4 of every 4-bar phrase (4/4 only).
        /// </summary>
        public static BassAnswerPlanner.Turns? MelodyTurnsOf(SongConfig.PartConfig part)
        {
            if (part?.Tracks == null) return null;
            foreach (var cfg in part.Tracks)
                if (cfg != null && cfg.Role == TrackRole.Melody &&
                    cfg.Parameters?.Style is MelodyCardConfigSO card &&
                    card.ListenAt(part.Connection) is MelodyListenSettings l && l.turnsWithBass &&
                    !MelodyFigurePlanner.Refits(card.figureSettings, part.Measures)) // JAZZ-ESTILOS-1b
                    return new BassAnswerPlanner.Turns { phraseBars = 4, from = 2, bars = 2 };
            return null;
        }

        /// <summary>V7 (MGP-MEL-LISTEN-1, D3): a figure melody whose card listens to
        /// the band composes in PASS 1c, after the rest of 1b (the bass), so it hears
        /// the bass's claims. Everything else stays where it was.</summary>
        public static bool ComposesInPass1c(SongConfig.PartConfig.TrackConfig cfg,
            BandConnection level = BandConnection.ByCards) =>
            cfg != null && cfg.Role == TrackRole.Melody &&
            cfg.Parameters?.Style is MelodyCardConfigSO card && card.ListenAt(level) != null;

        /// <summary>V7x (echo): a bass whose answer echoes the voice composes in PASS 1d,
        /// after the melody that leaves turns, to read what it sang. Only when a melody
        /// leaves turns AND the card (or any variant of its palette: the variant is drawn
        /// inside the composer) has Echo on. Trade-off: the melody of 1c does not hear
        /// this bass's claims. MGP-BASS-RULE-1: so does a bass that follows a voice that
        /// sings by a rule. Everything else stays in 1b, byte-identical.</summary>
        public static bool ComposesInPass1d(SongConfig.PartConfig.TrackConfig cfg, MidiGenerator.GenContext ctx,
            SongConfig.PartConfig part = null) =>
            cfg != null && cfg.Role == TrackRole.Bassline && ctx != null &&
            ((ctx.melodyTurns.HasValue &&
              cfg.Parameters?.Style is BasslineCardConfigSO card && card.EchoesVoice(ctx.connection)) ||
             BassRulePlanner.Follows(part, cfg));

        public static int ResolveTrackSeedSong(
            int baseSeed, int partIndex, int rep, TrackRole role, string musicianId)
            => StableHash32($"{baseSeed}|p={partIndex}|rep={rep}|r={role}|m={musicianId}");

        public static int ResolveTrackSeedPart(
            int baseSeed, int partIndex, TrackRole role, string musicianId)
            => StableHash32($"{baseSeed}|p={partIndex}|r={role}|m={musicianId}");

        // MGP-ALWTTT-ARTIC-1: dedicated articulation substream seed. Derived
        // from the per-track seed (itself derived from baseSeed, SEED-1 chain),
        // so the random-articulation stream is fully caller-seed deterministic
        // WITHOUT consuming ctx.rng (CA-T1 shared-stream hazard). Consumed by
        // ChordTrackComposer when a backing card selects
        // ChordExpressionType.Random.
        public static int ResolveArticulationSeed(int trackSeed)
            => StableHash32($"{trackSeed}|artic");

        // CA-V1 (D-V1-RATE-STREAM=A): dedicated arpeggio-rate substream. Kept
        // separate from "|artic" so that toggling the rate sentinel on a card
        // cannot shift the figure roll sequence — the same orthogonality the
        // articulation stream has against ctx.rng.
        public static int ResolveArticulationRateSeed(int trackSeed)
            => StableHash32($"{trackSeed}|articrate");

        // CA-V1 (D-V1-JIT-SRC=A): dedicated velocity-jitter substream. Consumed
        // as a SEED for a pure mix, not as a stream — see VelocityJitter. Since
        // trackSeed already folds in role + musicianId, backing and bass on the
        // same part jitter independently by construction.
        public static int ResolveVelocityJitterSeed(int trackSeed)
            => StableHash32($"{trackSeed}|articvel");

        // MGP-ARTIC-SCHED-3: dedicated substream for the ArticulationSchedule
        // Random sentinel (one draw per render). Separate from "|artic" so the
        // sentinel never shifts the figure plan or rolls.
        /// <summary>MGP-BASS-PALETTE-1: the bass palette's variant draw. Fed the
        /// song seed when the draw spans every level (one variant per song,
        /// D-BASS-DRAW) or the track seed when it is restricted to one level
        /// (a variant per loop).</summary>
        public static int ResolveBassVariantSeed(int seed)
            => StableHash32($"{seed}|bassvariant");

        public static int ResolveArticulationScheduleSeed(int trackSeed)
            => StableHash32($"{trackSeed}|articsched");

        // MGP-STEP-PATTERN-1: dedicated substream for the step-template draw
        // of a StepPattern backing card (one draw per render, and only when
        // two or more templates compete). Separate from every other
        // articulation stream and from ctx.rng, so adding templates to a card
        // never shifts voicings, figures or rates.
        public static int ResolveStepPatternSeed(int trackSeed)
            => StableHash32($"{trackSeed}|steppattern");

        // CUARTAS-1: key of the quartal choices (on/off, size, slide). Three pure
        // hashes, never a stream: no draw moves anywhere else.
        public static int ResolveQuartalSeed(int trackSeed, string choice)
            => StableHash32($"{trackSeed}|quartal|{choice}");

        // B3 WALK-2 (D-W2-RNG=B): dedicated walk substream seed. Consumed as
        // the KEY of a pure per-(event, hit) integer mix in BassTrackComposer
        // (the VelocityJitter idiom), never as a stateful stream — so there is
        // no draw order to protect and no roll discipline to maintain.
        public static int ResolveWalkSeed(int trackSeed)
            => StableHash32($"{trackSeed}|walk");

        // BPM-DET-1 (D-BPM2=A): dedicated tempo substream seed. FNV-1a over a
        // documented string keyed on (baseSeed, partIndex) — the tempo is chosen
        // per part-occurrence, not per rep, so rep is intentionally NOT in the
        // string (D-BPM2-KEY=A: two occurrences of the same part index roll the
        // same tempo). Distinct from the arithmetic ctx.rng seeds, so the tempo
        // roll cannot perturb any per-part/track draw.
        public static int ResolveTempoSeed(int baseSeed, int partIndex)
            => StableHash32($"{baseSeed}|p={partIndex}|tempo");

        // BPM-DET-1 (D-BPM3=B): the seeded tempo roll lives in the orchestrator,
        // NOT in MusicTheory (which stays a dumb, unseeded helper). Same valid-BPM
        // set as MusicTheory.GetBPMFromRange (via GetValidBpms) but drawn from a
        // seeded stream. Degenerate empty set (not reachable for the shipped ranges
        // + MultiplesOfTen) falls back to 120, matching the empty-part fallback.
        public static int RollTempoBpm(int tempoSeed, TempoRange range, TempoRule rule)
        {
            var valid = GetValidBpms(range, rule);
            if (valid.Count == 0) return 120;
            var rng = new System.Random(tempoSeed);
            return valid[rng.Next(valid.Count)];
        }

        public static int StableHash32(string s)
        {
            unchecked
            {
                uint hash = 2166136261;          // FNV-1a 32-bit
                for (int i = 0; i < s.Length; i++)
                {
                    hash ^= s[i];
                    hash *= 16777619;
                }
                return (int)hash;
            }
        }

        // ── MGP-ALWTTT-BASS-SOLO-1 (D-SOLO-SRC=A / D-SOLO-SURF=A2) ────────────
        // PUBLIC test seam, matching the house pattern of the other pure seams
        // in this codebase (SongOrchestrator.ResolveTrackSeedPart,
        // ChordTrackComposer.TryDirectionalFirstChordCore): both are public
        // despite AssemblyInfo.cs describing them as internal-with-
        // InternalsVisibleTo. See the batch notes — that InternalsVisibleTo
        // entry appears inert (test assembly name mismatch), so public is the
        // de-facto convention here.

        /// <summary>Outcome of the per-render default-progression seeding.</summary>
        public enum DefaultProgressionSeedResult
        {
            NotSupplied,            // no default passed — byte-identical legacy path
            Seeded,                 // part has no Backing track; cache pre-seeded
            IgnoredBackingPresent,  // D-SOLO-GUARD=A: Backing owns harmony — warn+ignore
            // MGP-ALWTTT-BASS-ORDER-1 (D-ORD-GUARD=A): a Backing track exists
            // but carries NO harmony source (articulation-only card) — the
            // default IS seeded and the Backing composer consumes it via its
            // shared-cache step. Appended member; earlier values unchanged.
            SeededBackingArticulationOnly,
        }

        /// <summary>
        /// MGP-ALWTTT-BASS-SOLO-1. Pre-seeds the per-render shared-progression
        /// cache with a HOST-supplied default so harmony-consuming tracks
        /// (Bassline, Melody, Harmony) can render in a part that has no Backing
        /// track — otherwise the only publishers of the shared channel are the
        /// Backing composer (card palette / override / procedural) and the
        /// authored fallback (<see cref="FindProgressionForPart"/>, which reads
        /// the Backing track's Pattern), so a backing-less part renders silence
        /// on those roles (Bass SSoT §1).
        ///
        /// D-SOLO-GUARD=A: if the part HAS a Backing track the default is
        /// warn + ignore — the Backing track owns the shared harmony. Seeding
        /// under it would fork the render (the Backing card-palette publish is
        /// guarded by "don't overwrite": backing would sound its own pick while
        /// the other tracks consumed the pre-seeded default). To impose harmony
        /// on a part WITH backing, use the per-render patternOverride on the
        /// Backing track (precedence step 0, imposes unconditionally).
        ///
        /// D-SOLO-NORM=A: seeded AS-IS; TS normalization is the Backing
        /// composer's site and does not run here. Hosts must author the default
        /// in the part TS (documented discipline; mirrors the Bass SSoT §1
        /// normalization-order hazard).
        ///
        /// D-SOLO-DET: pure dictionary write — zero rng draws, no stream
        /// perturbation. A null default leaves the render byte-identical.
        ///
        /// Clone-on-seed mirrors the override discipline (decouples runtime
        /// state from the asset instance); the clone keeps the source asset's
        /// name so the Ask-A readback stays meaningful.
        /// </summary>
        public static DefaultProgressionSeedResult TrySeedDefaultProgression(
            SongConfig.PartConfig part,
            ChordProgressionData defaultProgression,
            Dictionary<SongConfig.PartConfig, ChordProgressionData> progressionByPart)
        {
            // PRE-ORDER-1 seam, kept verbatim for BC (test-pinned): the guard
            // here is the ORIGINAL binary "any Backing present => warn +
            // ignore" (D-SOLO-GUARD=A). The orchestrator itself now calls the
            // 4-parameter overload below, whose guard is the ORDER-1
            // harmony-source sniff (D-ORD-GUARD=A).
            if (defaultProgression == null)
                return DefaultProgressionSeedResult.NotSupplied;

            if (part?.Tracks != null &&
                part.Tracks.Any(t => t != null && t.Role == TrackRole.Backing))
            {
                Debug.LogWarning(
                    $"[SongOrchestrator] defaultProgression ('{defaultProgression.name}') " +
                    $"supplied but part '{part.Name}' has a Backing track. The Backing " +
                    $"track owns the shared harmony (D-SOLO-GUARD=A); to impose a " +
                    $"progression on a part WITH backing, use the per-render " +
                    $"patternOverride on the Backing track instead. Ignoring.");
                return DefaultProgressionSeedResult.IgnoredBackingPresent;
            }

            SeedDefaultCore(part, defaultProgression, progressionByPart);
            return DefaultProgressionSeedResult.Seeded;
        }

        /// <summary>
        /// MGP-ALWTTT-BASS-ORDER-1 (D-ORD-GUARD=A). The ORDER-1 seeding seam
        /// the orchestrator actually calls: same seeding core as the legacy
        /// overload, but the guard is a STATIC harmony-source sniff
        /// (<see cref="BackingTrackCarriesHarmonySource"/>) instead of mere
        /// Backing presence — an articulation-only Backing card (future
        /// bossa/ska/power-chord bundles without palette/override) must NOT
        /// displace the host default. When the default is seeded under such a
        /// Backing row, the Backing composer consumes it via its shared-cache
        /// step (and TS-normalizes/requalifies it in place of the raw
        /// D-SOLO-NORM=A hazard — a strict improvement, on record).
        ///
        /// Recorded edge (presence-based sniff): a palette that LOOKS valid
        /// here (≥ 1 non-null, weight &gt; 0 entry — mirroring
        /// PickRandomProgression's filter) can still fail its TS-aware pick at
        /// compose time; the Backing then degrades to procedural and the
        /// (suppressed) default does NOT resurge. Not silence — documented
        /// gap, matching the pre-ORDER-1 "palette pick failed" semantics.
        ///
        /// Determinism: pure — zero rng draws (D-SOLO-DET unchanged), the
        /// sniff reads only serialized asset/override state.
        /// </summary>
        public static DefaultProgressionSeedResult TrySeedDefaultProgression(
            SongConfig.PartConfig part,
            ChordProgressionData defaultProgression,
            Dictionary<SongConfig.PartConfig, ChordProgressionData> progressionByPart,
            IReadOnlyDictionary<MusicianTrackKey, PatternDataSO> patternOverrides)
        {
            if (defaultProgression == null)
                return DefaultProgressionSeedResult.NotSupplied;

            bool hasBacking = false;
            bool backingCarriesHarmony = false;
            if (part?.Tracks != null)
            {
                foreach (var t in part.Tracks)
                {
                    if (t == null || t.Role != TrackRole.Backing) continue;
                    hasBacking = true;

                    PatternDataSO ovr = null;
                    if (patternOverrides != null && patternOverrides.TryGetValue(
                            new MusicianTrackKey(t.MusicianId, TrackRole.Backing),
                            out var po))
                        ovr = po;

                    if (BackingTrackCarriesHarmonySource(t, ovr))
                    {
                        backingCarriesHarmony = true;
                        break;
                    }
                }
            }

            if (backingCarriesHarmony)
            {
                Debug.LogWarning(
                    $"[SongOrchestrator] defaultProgression ('{defaultProgression.name}') " +
                    $"supplied but part '{part.Name}' has a Backing track carrying its " +
                    $"own harmony source (card override/palette, authored Pattern, or " +
                    $"per-render override) — that source owns the shared harmony " +
                    $"(D-ORD-GUARD=A). To impose a progression on such a part, use the " +
                    $"per-render patternOverride on the Backing track instead. Ignoring.");
                return DefaultProgressionSeedResult.IgnoredBackingPresent;
            }

            SeedDefaultCore(part, defaultProgression, progressionByPart);
            return hasBacking
                ? DefaultProgressionSeedResult.SeededBackingArticulationOnly
                : DefaultProgressionSeedResult.Seeded;
        }

        /// <summary>Shared seeding core of both TrySeedDefaultProgression
        /// overloads — the exact pre-ORDER-1 clone + requality + cache write.</summary>
        private static void SeedDefaultCore(
            SongConfig.PartConfig part,
            ChordProgressionData defaultProgression,
            Dictionary<SongConfig.PartConfig, ChordProgressionData> progressionByPart)
        {
            // RUNTIME-REQUALITY (D-RQ-SITE, site 2): in the backing-less path
            // no ChordTrackComposer runs, so the diatonic re-resolution for
            // opt-in assets happens here, against the part's tonality at seed
            // time. AsAuthored (default) returns the SAME reference => the
            // plain clone below runs, exactly the pre-REQUALITY behavior.
            // When requality DID clone, that clone is already a fresh runtime
            // instance — reuse it (single clone, no double Instantiate).
            // ORDER-1 note: when the default is seeded under an
            // articulation-only Backing (SeededBackingArticulationOnly), the
            // Backing composer's own 2c step re-applies requality to the
            // cached clone — idempotent on content (diatonic re-resolution of
            // an already-diatonic result), at worst one extra clone.
            var requalified = ChordProgressionRequality.ApplyDiatonicRequality(
                ChordProgressionRequality.ForPinnedMode(defaultProgression, part), part.Tonality);
            var clone = ReferenceEquals(requalified, defaultProgression)
                ? UnityEngine.Object.Instantiate(defaultProgression)
                : requalified;
            clone.name = defaultProgression.name; // keep readback identity (no "(Clone)")
            // MGP-HARM-LEVEL-1 (V3), site 2: the part's harmonic level, after
            // requality. No settings / intensity 0 = the same reference. The
            // result is marked, so an articulation-only Backing composer does
            // not arrange it again.
            clone = ProgressionLevelApply.Apply(clone, part);
            progressionByPart[part] = clone;
        }

        /// <summary>
        /// MGP-ALWTTT-BASS-ORDER-1 (D-ORD-GUARD=A): STATIC, draw-free
        /// harmony-source sniff on ONE Backing track config. True when the
        /// track would resolve harmony from any source ABOVE the host default
        /// in the shared-progression precedence:
        /// per-render override (step 0) &gt; card progressionOverride &gt;
        /// card palette (≥ 1 valid entry: non-null progression, weight &gt; 0
        /// — the exact PickRandomProgression filter) &gt; authored
        /// TrackParameters.Pattern. False = articulation-only Backing: the
        /// host default may seed under it. Pure; reads no rng, mutates
        /// nothing. Public test seam (house convention).
        /// </summary>
        public static bool BackingTrackCarriesHarmonySource(
            SongConfig.PartConfig.TrackConfig backingCfg,
            PatternDataSO renderOverrideForThisTrack)
        {
            if (renderOverrideForThisTrack is ChordProgressionData) return true;
            if (backingCfg == null) return false;
            if (backingCfg.Parameters?.Pattern is ChordProgressionData) return true;

            var card = backingCfg.Parameters?.Style as BackingCardConfigSO;
            if (card == null) return false;
            if (card.progressionOverride != null) return true;

            var entries = card.progressionPalette != null
                ? card.progressionPalette.entries : null;
            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    if (e != null && e.progression != null && e.weight > 0f)
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// MGP-ALWTTT-BASS-ORDER-1 (D-ORD-RB): stamps
        /// <see cref="PartRender.sharedProgressionSource"/> /
        /// <see cref="PartRender.sharedProgressionAssetName"/> from the
        /// seeding result and the FIRST (track-list order) Backing track's
        /// readback entry. With Backing composing in PASS 0, the only possible
        /// pre-Backing publisher of the shared cache is the host-default seed,
        /// so Backing reporting <see cref="ResolvedSource.SharedProgression"/>
        /// maps to <see cref="ResolvedSource.HostDefault"/> exactly when a
        /// seed happened (defensive: an unseeded SharedProgression is kept
        /// as-is). No Backing entry at all: the seeded default won if seeding
        /// happened, else nothing won the SHARED channel (consumers used a
        /// private Pattern or rendered nothing) => None. Pure; public test
        /// seam (house convention).
        /// </summary>
        public static void StampSharedProgressionReadback(
            PartRender render,
            SongConfig.PartConfig part,
            DefaultProgressionSeedResult seedResult,
            ChordProgressionData defaultProgression)
        {
            if (render == null) return;

            bool seeded =
                seedResult == DefaultProgressionSeedResult.Seeded ||
                seedResult == DefaultProgressionSeedResult.SeededBackingArticulationOnly;

            ResolvedTrackChoice backing = null;
            if (part?.Tracks != null)
            {
                foreach (var t in part.Tracks)
                {
                    if (t == null || t.Role != TrackRole.Backing) continue;
                    if (render.resolvedByTrack.TryGetValue(
                            new MusicianTrackKey(t.MusicianId, TrackRole.Backing),
                            out var rc) && rc != null)
                    {
                        backing = rc;
                        break;
                    }
                }
            }

            if (backing != null)
            {
                render.sharedProgressionSource =
                    backing.source == ResolvedSource.SharedProgression && seeded
                        ? ResolvedSource.HostDefault
                        : backing.source;
                render.sharedProgressionAssetName = backing.sourceAssetName;
                return;
            }

            if (seeded)
            {
                render.sharedProgressionSource = ResolvedSource.HostDefault;
                render.sharedProgressionAssetName =
                    defaultProgression != null ? defaultProgression.name : null;
            }
            else
            {
                render.sharedProgressionSource = ResolvedSource.None;
                render.sharedProgressionAssetName = null;
            }
        }

        private Action<SongConfig.PartConfig, ChordProgressionData>
            CreateSetProgressionForPart(
            Dictionary<SongConfig.PartConfig, ChordProgressionData> progressionByPart)
        {
            return (p, pr) =>
            {
                progressionByPart[p] = pr;

                if (_settings?.logGenerator == true && pr != null)
                {
                    // 1) Roman numerals (existing behaviour)
                    var seqRoman = string.Join("  ",
                        pr.events.Select(e => ToRomanRich(e.degree, e.quality)));

                    // 2) Concrete chord labels using MusicTheory
                    var chordLabels = pr.events.Select(e =>
                    {
                        // MGP-TONALITY-1 D-TON10: ChordPitchClasses is
                        // accidental-agnostic; re-spell the root here so the
                        // log names the chord the composers actually play
                        // (was printing 'BMajor' for a bII that renders Bb).
                        var pcs = ChordPitchClasses(p.Tonality, p.RootNote, e.degree, e.quality);
                        if (pcs == null || pcs.Length == 0)
                            return "?";

                        if (e.degreeAccidental != 0)
                        {
                            var accRoot = TransposeNoteName(pcs[0], e.degreeAccidental);
                            pcs = GetChordNoteNames(accRoot, e.quality);
                            if (pcs == null || pcs.Length == 0)
                                return "?";
                        }

                        var rootPc = pcs[0];

                        // Spell root relative to the key (C, D♭, etc.)
                        var rootLabel = SpellNoteForDegree(rootPc, p.RootNote, (int)e.degree);

                        var notesStr = string.Join(" ", pcs.Select(n => n.ToString()));

                        // Example: "Cmaj7 [C E G B]" – e.quality.ToString() already carries the suffix
                        return $"{rootLabel}{e.quality} [{notesStr}]";
                    });

                    var seqChords = string.Join("  ", chordLabels);

                    Debug.Log(
                        $"<color=orange>{LogTag} " +
                        $"Cached progression for part '{p.Name}': {seqRoman}</color>");
                    Debug.Log(
                        $"<color=orange>{LogTag} " +
                        $"Progression chords for part '{p.Name}': {seqChords}</color>");
                }
            };
        }

        // ------------------------------------------------------------------
        // MGP-ALWTTT-BASS-POCKET-1 (D-PKT-SRC=B) — rhythm onset channel.
        // Same factory idiom as CreateSetProgressionForPart. The store is
        // LIST-backed per part so "first publisher" is publication order by
        // construction (never dictionary-enumeration order). Re-publication by
        // the same (part, musicianId) replaces its own entry in place (a
        // composer publishes at most once per Compose; the guard covers
        // repeated renders against a stale cache, which cannot occur today but
        // costs nothing). Empty/null payloads are ignored — publishing nothing
        // must be indistinguishable from not publishing (degrade contract).
        // ------------------------------------------------------------------
        public static Action<SongConfig.PartConfig, string, List<MidiGenerator.RhythmOnset>>
            CreateSetRhythmOnsetsForPartMusician(
            Dictionary<SongConfig.PartConfig,
                List<(string musicianId, List<MidiGenerator.RhythmOnset> onsets)>> store,
            MidiGenPlayConfig settings)
        {
            return (p, musicianId, onsets) =>
            {
                if (p == null || onsets == null || onsets.Count == 0) return;

                if (!store.TryGetValue(p, out var list))
                {
                    list = new List<(string, List<MidiGenerator.RhythmOnset>)>();
                    store[p] = list;
                }

                var key = musicianId ?? "";
                int existing = list.FindIndex(e => (e.musicianId ?? "") == key);
                if (existing >= 0) list[existing] = (key, onsets);
                else list.Add((key, onsets));

                if (settings?.logGenerator == true)
                {
                    Debug.Log($"<color=cyan>{LogTag} Published rhythm onsets for part " +
                              $"'{p.Name}' musician='{key}' count={onsets.Count}</color>");
                }
            };
        }

        public static Func<SongConfig.PartConfig, List<MidiGenerator.RhythmOnset>>
            CreateGetRhythmOnsetsForPart(
            Dictionary<SongConfig.PartConfig,
                List<(string musicianId, List<MidiGenerator.RhythmOnset> onsets)>> store)
        {
            return (p) =>
            {
                if (p == null || !store.TryGetValue(p, out var list)) return null;
                foreach (var (_, onsets) in list)
                    if (onsets != null && onsets.Count > 0)
                        return onsets;
                return null;
            };
        }

        // ------------------------------------------------------------------
        // MGP-DRUM-ACCENT-1 (D1=A) — accent channel. Same idiom as the onset
        // channel, keyed by (part, role): list-backed so the first publisher
        // of a role wins by publication order; re-publication by the same
        // (role, musicianId) replaces in place; empty/null payloads ignored.
        // ------------------------------------------------------------------
        public static Dictionary<SongConfig.PartConfig,
            List<(TrackRole role, string musicianId, List<MidiGenerator.AccentPoint> accents)>>
            NewAccentStore()
            => new Dictionary<SongConfig.PartConfig,
                List<(TrackRole, string, List<MidiGenerator.AccentPoint>)>>();

        public static Action<SongConfig.PartConfig, TrackRole, string, List<MidiGenerator.AccentPoint>>
            CreateSetAccentsForPartMusician(
            Dictionary<SongConfig.PartConfig,
                List<(TrackRole role, string musicianId, List<MidiGenerator.AccentPoint> accents)>> store,
            MidiGenPlayConfig settings)
        {
            return (p, role, musicianId, accents) =>
            {
                if (p == null || accents == null || accents.Count == 0) return;

                if (!store.TryGetValue(p, out var list))
                {
                    list = new List<(TrackRole, string, List<MidiGenerator.AccentPoint>)>();
                    store[p] = list;
                }

                var key = musicianId ?? "";
                int existing = list.FindIndex(e => e.role == role && (e.musicianId ?? "") == key);
                if (existing >= 0) list[existing] = (role, key, accents);
                else list.Add((role, key, accents));

                if (settings?.logGenerator == true)
                {
                    Debug.Log($"<color=cyan>{LogTag} Published accents for part " +
                              $"'{p.Name}' role={role} musician='{key}' count={accents.Count}</color>");
                }
            };
        }

        public static Func<SongConfig.PartConfig, TrackRole, List<MidiGenerator.AccentPoint>>
            CreateGetAccentsForPart(
            Dictionary<SongConfig.PartConfig,
                List<(TrackRole role, string musicianId, List<MidiGenerator.AccentPoint> accents)>> store)
        {
            return (p, role) =>
            {
                if (p == null || !store.TryGetValue(p, out var list)) return null;
                foreach (var (r, _, accents) in list)
                    if (r == role && accents != null && accents.Count > 0)
                        return accents;
                return null;
            };
        }

        // MGP-DRUM-FILL-1 (D6): dedicated fill substream seed, derived from
        // the per-track seed like the articulation/walk substreams. Consumed
        // as the KEY of a pure per-measure hash (DrumFillPlanner), never as a
        // stateful stream; ctx.rng is untouched, so fills-off stays
        // draw-for-draw identical.
        public static int ResolveFillSeed(int trackSeed)
            => StableHash32($"{trackSeed}|fill");

        // MGP-BASS-PHRASE-1 (D11=A): the bass phrase substream. Consumed only
        // as the KEY of BassPhrasePlanner's pure hashes (mixed with the card's
        // phraseSeed), never as a stream; ctx.rng is untouched.
        public static int ResolveBassPhraseSeed(int trackSeed)
            => StableHash32($"{trackSeed}|bassphrase");

        private static MusicalTimeSpan GetBeatSpan(MusicTheory.MusicTheory.TimeSignature ts)
        {
            int unit = TimeSignatureProperties[ts].BeatUnit;
            if (unit == 2) return MusicalTimeSpan.Half;
            if (unit == 4) return MusicalTimeSpan.Quarter;
            if (unit == 8) return MusicalTimeSpan.Eighth;
            if (unit == 16) return MusicalTimeSpan.Sixteenth;
            return MusicalTimeSpan.Quarter;
        }
    }

    /// <summary>
    /// MGP-BAND-CONNECTION-4 (CONEXION-1 slice 4, R4-2 = B): the drum fill that
    /// knows about the turn. The drums compose first (PASS 0) and cannot know what
    /// the bass will answer, so this is a post-pass over the drum track, run by
    /// <c>SongOrchestrator</c> after PASS 1d: a fill that falls inside the bass's
    /// answer is rewritten to play the answer's rhythm on the snare, in crescendo
    /// (ear page J and M, 2026-12-08: "se escuchan de verdad"). With an echo the
    /// answer's rhythm is the voice's, so the three say the same phrase.
    ///
    /// Kept: the kick, and every stroke another musician already answered (the
    /// claims of chords and bass: the fill's entry and close hits), because they
    /// composed hearing the first fill. The crash on the next downbeat is outside
    /// the window. Fewer than two answer notes inside the fill = the fill stays.
    /// Pure and rng-free.
    /// </summary>
    public static class DrumTurnFill
    {
        public const int VelocityStart = 78;
        public const int VelocityEnd = 118;
        const double Eps = 1e-6;

        /// <summary>The fills (first stroke → end of the bar of the last) that start
        /// inside a window where the bass answers.</summary>
        public static List<(double s, double e)> FillsInsideAnswer(
            IReadOnlyList<MidiGenerator.AccentPoint> accents, int beatsPerBar, double lenBeats,
            BassAnswerPlanner.Turns turns)
        {
            var result = new List<(double, double)>();
            var entries = new List<double>();
            var closes = new List<double>();
            AccentFollowPlanner.FillEdges(accents, entries, closes);
            var wins = BassAnswerPlanner.Windows(beatsPerBar, lenBeats, new BassAnswerPlanner.Options
            { phraseBars = turns.phraseBars, from = turns.from, bars = turns.bars });
            for (int i = 0; i < entries.Count && i < closes.Count; i++)
            {
                double s = entries[i];
                double e = Math.Min(lenBeats, (AccentFollowPlanner.BarOf(closes[i], beatsPerBar) + 1) * (double)beatsPerBar);
                foreach (var (ws, we) in wins)
                    if (s >= ws - Eps && s < we - Eps) { result.Add((s, e)); break; }
            }
            return result;
        }

        /// <summary>The strokes of the rewritten fill in [s, e): the answer's onsets
        /// plus the claimed beats, in crescendo. Null = keep the fill (fewer than two
        /// answer onsets inside).</summary>
        public static List<(double beat, int velocity)> Strokes(double s, double e,
            IReadOnlyList<double> answer, IReadOnlyList<double> claimed)
        {
            var beats = new List<double>();
            void Take(IReadOnlyList<double> list)
            {
                if (list == null) return;
                foreach (double b in list)
                {
                    if (b < s - Eps || b >= e - Eps) continue;
                    bool has = false;
                    foreach (double x in beats) if (Math.Abs(x - b) <= AccentFollowPlanner.MatchEps) { has = true; break; }
                    if (!has) beats.Add(b);
                }
            }
            Take(answer);
            if (beats.Count < 2) return null;
            Take(claimed);
            beats.Sort();
            var strokes = new List<(double, int)>(beats.Count);
            for (int j = 0; j < beats.Count; j++)
                strokes.Add((beats[j], (int)Math.Round(
                    VelocityStart + (VelocityEnd - VelocityStart) * j / (double)(beats.Count - 1))));
            return strokes;
        }

        /// <summary>Rewrites the fills of <paramref name="drums"/> in place. Returns
        /// how many fills changed. <paramref name="offsetTicks"/> is where the part
        /// starts in the file.</summary>
        public static int Apply(MidiFile drums, long offsetTicks, double ticksPerBeat,
            IReadOnlyList<(double s, double e)> fills,
            IReadOnlyList<double> answer, IReadOnlyList<double> claimed)
        {
            if (drums == null || fills == null || fills.Count == 0 || ticksPerBeat <= 0) return 0;
            // the chunk that carries the notes (a stem is one chunk; be safe with more)
            var chunk = drums.GetTrackChunks().FirstOrDefault(c => c.Events.OfType<NoteOnEvent>().Any());
            if (chunk == null) return 0;
            int changed = 0;
            using (var notes = chunk.ManageNotes())
            {
                foreach (var (s, e) in fills)
                {
                    var strokes = Strokes(s, e, answer, claimed);
                    if (strokes == null) continue;
                    long ts = offsetTicks + (long)Math.Round(s * ticksPerBeat);
                    long te = offsetTicks + (long)Math.Round(e * ticksPerBeat);
                    var victims = notes.Objects
                        .Where(n => n.Time >= ts && n.Time < te &&
                                    !DrumFillPlanner.IsKick((Melanchall.DryWetMidi.Standards.GeneralMidiPercussion)(byte)n.NoteNumber))
                        .OrderBy(n => n.Time).ToList();
                    if (victims.Count == 0) continue;
                    var model = victims.FirstOrDefault(n =>
                        AccentFollowPlanner.LaneOf((Melanchall.DryWetMidi.Standards.GeneralMidiPercussion)(byte)n.NoteNumber) == AccentLanes.Snare);
                    var pitch = model != null ? model.NoteNumber
                                              : (SevenBitNumber)(byte)Melanchall.DryWetMidi.Standards.GeneralMidiPercussion.AcousticSnare;
                    var like = model ?? victims[0];
                    foreach (var v in victims) notes.Objects.Remove(v);
                    foreach (var (beat, velocity) in strokes)
                        notes.Objects.Add(new Note(pitch, like.Length,
                            offsetTicks + (long)Math.Round(beat * ticksPerBeat))
                        {
                            Channel = like.Channel,
                            Velocity = (SevenBitNumber)(byte)Math.Max(1, Math.Min(127, velocity)),
                            OffVelocity = like.OffVelocity,
                        });
                    changed++;
                }
            }
            return changed;
        }
    }
}
