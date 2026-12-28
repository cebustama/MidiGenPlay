using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Composing;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.MusicTheory;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using static MidiGenPlay.MusicTheory.MusicTheory;
using DryWetMidiNote = Melanchall.DryWetMidi.MusicTheory.Note;
using GeneralMidiPercussion = Melanchall.DryWetMidi.Standards.GeneralMidiPercussion;

namespace MidiGenPlay.Composition
{
    public class MelodyTrackComposer : ITrackComposer
    {
        private readonly MidiGenPlayConfig _settings;
        private readonly MelodicLeadingConfig _cfg;
        private readonly IMelodyStrategy _strategy;

        private IMelodyStrategy _baseStrategy;      // replaces direct _strategy usage
        private MelodicStyleSO _melodicStyle;       // optional, from MelodyCardConfigSO

        private PhrasePlanner _phrasePlanner;
        private PhrasePlanner.PhraseMemory _phraseMemory; // running memory

        public MelodyTrackComposer(
            MidiGenPlayConfig settings,
            MelodicLeadingConfig cfg,
            IMelodyStrategy strategy = null)
        {
            _settings = settings;
            _cfg = cfg;
            _baseStrategy = strategy ?? new NearestChordToneMelodyStrategy();

            _phraseMemory = new PhrasePlanner.PhraseMemory
            {
                lastPhraseId = -1,
                lastContourDir = 0,
                lastPhraseEndNote = null
            };

            _phrasePlanner = new PhrasePlanner(_cfg, _phraseMemory);
        }

        public MidiFile Compose(
            SongConfig.PartConfig part,
            SongConfig.PartConfig.TrackConfig cfg,
            int bpm, int channel,
            MidiGenerator.GenContext ctx)
        {
            var instrument = (MIDIInstrumentSO)cfg.Instrument;
            if (instrument == null)
            {
                Debug.LogWarning("[MelodyTrackComposer] Missing melodic instrument.");
                return new MidiFile();
            }

            // MGP-ALWTTT-DBG-3 (Ask C, D-DBG4=A) — precedence STEP 0: a
            // per-render override installed on the context wins over the card's
            // patternOverride and TrackParameters.Pattern. Clone-on-apply; type
            // mismatch (anything that isn't a MelodyPatternData, e.g. a
            // ChordProgressionData aimed at this track) = warn + ignore.
            MelodyPatternData overridePattern = null;
            var renderOverride = ctx?.patternOverride;
            if (renderOverride != null)
            {
                overridePattern = renderOverride as MelodyPatternData;
                if (overridePattern == null)
                {
                    Debug.LogWarning(
                        $"[MelodyTrackComposer] patternOverride type mismatch for role " +
                        $"{cfg.Role}: expected MelodyPatternData, got " +
                        $"{renderOverride.GetType().Name} ('{renderOverride.name}'). " +
                        $"Ignoring override.");
                }
                else
                {
                    overridePattern = ScriptableObject.Instantiate(overridePattern); // clone-on-apply
                }
            }

            // Phase 4 (D-MEL4.1) + INT1 (D-MEL-INT1): authored-melody override. A melody card's
            // patternOverride wins (mirrors RhythmCardConfigSO.patternOverride precedence); else a
            // track-level TrackParameters.Pattern is used. When present, render the authored pattern
            // directly and skip the procedural pipeline (cf. RhythmTrackComposer's ComposeFromGrid).
            var cardPattern = (cfg.Parameters?.Style as MelodyCardConfigSO)?.patternOverride;

            // MGP-MEL-FIGURE-1 (D-MELFIG-2=A): figure mode sits after the render
            // override and the card's patternOverride, before TrackParameters.Pattern.
            // Off (Procedural, the default) this block is skipped entirely.
            var figureCard = cfg.Parameters?.Style as MelodyCardConfigSO;
            if (overridePattern == null && cardPattern == null && figureCard != null &&
                figureCard.melodyMode == MelodyCardConfigSO.MelodyMode.Figure)
            {
                if (part.TimeSignature == MidiGenPlay.MusicTheory.MusicTheory.TimeSignature.FourFour)
                    return ComposeFigure(instrument, bpm, part, cfg, figureCard, channel, ctx);

                // D-MELFIG-5=A: the cells are 4/4 only.
                Debug.LogWarning(
                    $"[MelodyTrackComposer] Card '{figureCard.name}' is in Figure mode but part " +
                    $"'{part?.Name}' is in {part.TimeSignature}; figure melodies are 4/4 only. " +
                    "Falling back to the procedural pipeline.");
            }

            var melodyPattern = overridePattern
                                ?? cardPattern
                                ?? (cfg.Parameters?.Pattern as MelodyPatternData);
            if (melodyPattern != null)
            {
                // MGP-MEL-1 P6.2 (inert-config signal): when a pattern wins,
                // the card's procedural surfaces (style / palette / leading
                // overrides) are silenced by design (SS7 precedence) -- say so
                // instead of failing silently. logGenerator-gated, at most
                // once per render (mirrors the TONFILTER-1 signal idiom).
                var inertCard = cfg.Parameters?.Style as MelodyCardConfigSO;
                if (_settings?.logGenerator == true && inertCard != null &&
                    (inertCard.style != null ||
                     inertCard.phrasePaletteOverride != null ||
                     inertCard.leadingOverride != null))
                {
                    Debug.LogWarning(
                        $"[MelodyTrackComposer] Card '{inertCard.name}' resolves an " +
                        $"authored pattern ('{melodyPattern.name}') -- its procedural " +
                        $"fields (style/phrasePaletteOverride/leadingOverride) are " +
                        $"INERT for this render (patternOverride silences the " +
                        $"procedural pipeline; see " +
                        $"authoring/SSoT_Authoring_Melody_Composition.md precedence).");
                }

                var patternFile = ComposeFromPattern(
                    instrument, bpm, part, cfg, melodyPattern, channel, ctx);

                // MGP-ALWTTT-DBG-1 (Ask A): authored-path readback (source +
                // pre-clone asset name; the archetype list belongs to the
                // procedural path only).
                ctx?.ReportResolved?.Invoke(new ResolvedTrackChoice
                {
                    source = overridePattern != null ? ResolvedSource.RenderOverride
                           : cardPattern != null ? ResolvedSource.CardOverride
                           : ResolvedSource.TrackParameters,
                    sourceAssetName = overridePattern != null
                        ? renderOverride.name // pre-clone (D-DBG3)
                        : melodyPattern.name,
                });

                return patternFile;
            }

            // Tonality profile for this part (Dorian, Mixolydian, Pentatonic, etc.)
            var profile = ctx?.GetTonalityProfileForPart?.Invoke(part);

            var prog = ResolveProgression(part, cfg, ctx);

            //return ComposePerBeatMelody(instrument, bpm, part, prog, channel, ctx);
            var procFile = ComposeMelodyFromProgression(instrument, bpm, part, cfg, prog, channel, ctx, profile);
            // MGP-MEL-GLIDE-1b (opt-in): the procedural path has no card block, so the
            // glide comes from the track (TrackParameters.MelodyGlide). null/Off = untouched.
            int procGlides = ApplyGlideFromFile(procFile, cfg.Parameters?.MelodyGlide, channel);
            if (procGlides > 0 && _settings?.logGenerator == true)
                Debug.Log($"[MelodyTrackComposer] (procedural) part='{part?.Name}' " +
                          $"glide={cfg.Parameters.MelodyGlide.mode} ({procGlides}).");
            return procFile;
        }

        /// <summary>
        /// MGP-MEL-GLIDE-1b: glide for a finished file, read from its own notes
        /// (absolute ticks, quarter-note beats). Used by the procedural path, after
        /// StampBankAndPatch / ForceAllChannel, so the bends are written on
        /// <paramref name="channel"/>. Slurred mode has no slur marks here and
        /// glides nothing. Returns how many notes glide.
        /// </summary>
        public static int ApplyGlideFromFile(MidiFile file, MelodyGlideSettings glide, int channel)
        {
            if (file == null || glide == null || !glide.IsActive) return 0;
            if (!(file.TimeDivision is TicksPerQuarterNoteTimeDivision div) || div.TicksPerQuarterNote <= 0)
                return 0;
            double tpq = div.TicksPerQuarterNote;
            var chunk = file.GetTrackChunks().FirstOrDefault();
            if (chunk == null) return 0;

            var notes = chunk.GetNotes()
                .OrderBy(n => n.Time).ThenBy(n => (int)n.NoteNumber).ToList();
            if (notes.Count < 2) return 0;
            var list = new List<(double beat, double dur, int midi)>(notes.Count);
            foreach (var n in notes) list.Add((n.Time / tpq, n.Length / tpq, (int)n.NoteNumber));

            var glides = MelodyGlidePlanner.Plan(list, null, glide);
            if (glides.Count == 0) return 0;
            var ramps = new List<PitchBendWriter.RampGesture>(glides.Count);
            foreach (var g in glides)
                ramps.Add(new PitchBendWriter.RampGesture(
                    (long)Math.Round(g.startBeat * tpq), (long)Math.Round(g.endBeat * tpq),
                    g.fromSemitones, 0));
            PitchBendWriter.ApplyGestures(file, null, ramps, PitchBendWriter.DefaultRangeSemitones, channel);
            return ramps.Count;
        }

        /// <summary>
        /// The part's progression: the shared one, else the card's
        /// progressionOverride (D-MELFIG-3b=A: only when the part has none yet; it
        /// is then shared), else TrackParameters.Pattern, else a procedural one
        /// built and shared. With no progressionOverride this is exactly the
        /// pre-MGP-MEL-FIGURE-1 inline code (same calls, same rng draws, same logs).
        /// </summary>
        private ChordProgressionData ResolveProgression(
            SongConfig.PartConfig part,
            SongConfig.PartConfig.TrackConfig cfg,
            MidiGenerator.GenContext ctx)
        {
            var shared = ctx?.GetProgressionForPart?.Invoke(part);
            var forced = (cfg.Parameters?.Style as MelodyCardConfigSO)?.progressionOverride;
            if (forced != null)
            {
                if (shared == null)
                {
                    ctx?.SetProgressionForPart?.Invoke(part, forced);
                    if (_settings?.logGenerator == true)
                        Debug.Log($"[MelodyTrackComposer] Card progressionOverride '{forced.name}' " +
                                  $"set as the shared progression of part '{part.Name}'.");
                    return forced;
                }
                if (!ReferenceEquals(shared, forced))
                    Debug.LogWarning(
                        $"[MelodyTrackComposer] Card progressionOverride '{forced.name}' ignored for " +
                        $"part '{part?.Name}': the part already has a progression ('{shared.name}'), " +
                        "set by a track that rendered first. The shared one wins (D-MELFIG-3b).");
            }

            // Get an existing progression or build+store one
            var prog = shared
                    ?? (cfg.Parameters?.Pattern as ChordProgressionData);

            if (prog == null)
            {
                var rng = ctx?.rng ?? new System.Random();

                prog = ChordTrackComposer.BuildProceduralProgression(
                    part, ctx, rng, verbose: true);

                ctx?.SetProgressionForPart?.Invoke(part, prog);
                if (_settings?.logGenerator == true)
                    Debug.Log($"[MelodyTrackComposer] " +
                        $"Built & cached procedural progression for part '{part.Name}'.");
            }
            else if (_settings?.logGenerator == true)
            {
                var seq = string.Join("  ", prog.events.Select(e => ToRomanRich(e.degree, e.quality)));
                Debug.Log($"[MelodyTrackComposer] Using cached/authored progression: {seq}");
            }

            return prog;
        }

        // ------------------------------------------------------------------
        // MGP-MEL-FIGURE-1 — figure mode (Taller de melodías port)
        // ------------------------------------------------------------------

        /// <summary>
        /// Renders the part with <see cref="MelodyFigurePlanner"/>: the planner plans in
        /// scale degrees and beats against the part's scale and the shared progression's
        /// chord roots (D-MELFIG-3=A); one base octave keeps the whole melody inside the
        /// instrument (D-MELFIG-7=A); emission mirrors <see cref="ComposeFromPattern"/>
        /// (audit, guide notes for Harmony, bank/patch, channel). The melody itself
        /// draws nothing from ctx.rng (the planner owns its mulberry32 streams); a
        /// missing progression is built exactly as on the procedural path.
        /// </summary>
        private MidiFile ComposeFigure(
            MIDIInstrumentSO instrument,
            int bpm,
            SongConfig.PartConfig part,
            SongConfig.PartConfig.TrackConfig trackCfg,
            MelodyCardConfigSO card,
            int channel,
            MidiGenerator.GenContext ctx)
        {
            var prog = ResolveProgression(part, trackCfg, ctx);

            var tempoMap = TempoMap.Create(Tempo.FromBeatsPerMinute(bpm));
            var pb = new PatternBuilder().MoveToStart();
            var beatSpan = GetBeatSpan(part.TimeSignature);
            const int beatsPerBar = MelodyFigurePlanner.BeatsPerBar;

            // Scale as semitone offsets from the root (7 modes in the game; the planner takes any length).
            var scale = GetScaleFromTonality(part.Tonality, part.RootNote);
            var scaleNotes = GetNotesFromScale(scale, part.RootNote, 4, 7);
            var intervals = new int[scaleNotes.Count];
            for (int i = 0; i < intervals.Length; i++)
                intervals[i] = scaleNotes[i].NoteNumber - scaleNotes[0].NoteNumber;

            int seed = FigureSeed(card.figureSeed, card.figureVaryPerSong, ctx?.trackSeed ?? 0);
            var chordAt = ChordRootLookup(prog, beatsPerBar);
            var pcsLookup = ChordPcsLookup(prog, scaleNotes.Select(n => n.NoteName).ToArray(), beatsPerBar);   // MGP-MEL-CHORDFIT-1
            // V7 D0 = A: with a harmonic-rhythm plan that pushes, the planner reads the
            // chord where it SOUNDS (at), not where it is written. No pushes = null =
            // the lookups exactly as before.
            var sounding = SoundingBeatLookup(ctx?.harmonicRhythmPlan);
            Func<int, double, int> rootFn = sounding == null
                ? (Func<int, double, int>)((bar, beat) => chordAt(beat))
                : (bar, beat) => chordAt(sounding(beat));
            Func<int, double, int[]> pcsFn = sounding == null || pcsLookup == null
                ? pcsLookup
                : (bar, beat) => pcsLookup(bar, sounding(beat));
            // MGP-MEL-HEAT-1: under 105 ms a sixteenth is too short for a sung syllable; triplets then.
            var figure = (card.figureSettings ?? new MelodyFigurePlanner.Settings()).Clone();
            figure.heat = part.MelodyHeat;
            figure.heatSixteenths = bpm <= 142;
            // MGP-MEL-SCALE-1: null = the seven notes of the mode, exactly as before.
            var palette = MelodyPalette.For(figure.scale, intervals);
            if (figure.scale != MelodyScale.PartMode && palette == null && _settings?.logGenerator == true)
                Debug.Log($"[MelodyTrackComposer] (figure) '{card.name}': {part.Tonality} has no {figure.scale}; it sings the seven notes.");
            var planned = MelodyFigurePlanner.Plan(
                figure,
                seed, Mathf.Max(1, part.Measures), palette ?? (IReadOnlyList<int>)intervals, rootFn, pcsFn);
            // SOLO-3: a solo with characters keeps the figure melody only if it was drawn. The solo sets its own register.
            SoloCharacterPlanner.Solo solo = null;
            if (card.HasSoloCharacters)
            {
                if (palette != null)
                    Debug.LogWarning($"[MelodyTrackComposer] (solo) '{card.name}': the characters do not know the scale {figure.scale}; it plays the figure.");
                else
                {
                    var asFigure = planned;
                    solo = SoloCharacterPlanner.Compose(card.soloCharacters, seed, Mathf.Max(1, part.Measures), intervals, rootFn, () => asFigure);
                    planned = solo.line;
                }
            }
            if (palette != null) intervals = palette.ToArray();   // from here on, the degrees are the palette's

            int rootOct = ChooseFigureRootOctave(planned, intervals, (int)part.RootNote,
                instrument.octaveMin, instrument.octaveMax, out bool fits);
            if (solo != null) { rootOct = (int)part.RootNote > 6 ? 3 : 4; fits = true; }   // the tonic nearest to middle C
            int rootMidi = (rootOct + 1) * 12 + (int)part.RootNote;

            // V7 (MGP-MEL-LISTEN-1): the melody listens to the band. Off = the planned
            // notes go straight to emission, exactly as before.
            var emitted = new List<(double beat, double dur, int midi, int vel)>(planned.Count);
            foreach (var n in planned)
                emitted.Add((n.beat, n.dur,
                    Mathf.Clamp(MelodyFigurePlanner.DegreeToMidi(intervals, rootMidi, n.degree) + n.alter, 0, 127),
                    n.velocity));
            // MGP-BAND-CONNECTION-1: the block that rules at the part's level (ByCards = the card's).
            var listenBlock = card.ListenAt(part != null ? part.Connection : BandConnection.ByCards);
            if (listenBlock != null)
            {
                var tonicPc = (int)scaleNotes[0].NoteName;
                var listenOptions = listenBlock.ToOptions(seed);
                if (MelodyFigurePlanner.Refits(card.figureSettings, part.Measures)) listenOptions.turns = false; // JAZZ-ESTILOS-1b
                var listened = ListenToBand(part, ctx, listenOptions, planned, emitted,
                    pcsFn == null ? null : (Func<double, int[]>)(b => (palette != null && pcsFn(0, b) is int[] own ? palette.Singable(own) : pcsFn(0, b))?.Select(pc => (pc + tonicPc) % 12).ToArray()),
                    beatsPerBar);
                planned = listened.Select(l => { var p = planned[l.src]; p.beat = l.s; p.dur = l.d; p.velocity = l.v; return p; }).ToList();
                emitted = listened.Select(l => (l.s, l.d, l.m, l.v)).ToList();
                // V7x (echo): the melody that leaves turns publishes what it sang, for a
                // bass that echoes it (PASS 1d). First melody wins, as MelodyTurnsOf.
                if (ctx != null && listenBlock.turnsWithBass && ctx.melodyCall == null)
                    ctx.melodyCall = emitted.OrderBy(e => e.Item1)
                        .Select(e => new BassAnswerPlanner.BNote { s = e.Item1, d = e.Item2, m = e.Item3, v = e.Item4 })
                        .ToList();
            }

            // MGP-BASS-RULE-1: the line of a rule, for a bass that follows it (PASS 1d). First melody wins.
            if (ctx != null && card.SingsByRule && ctx.ruleSung == null)
            {
                ctx.ruleSung = emitted.OrderBy(e => e.beat)
                    .Select(e => new BassAnswerPlanner.BNote { s = e.beat, d = e.dur, m = e.midi, v = e.vel }).ToList();
                ctx.ruleStep = MelodyFigurePlanner.RuleStepOf(card.figureSettings, seed);
                ctx.ruleScale = palette?.ToArray();
            }

            var auditScaleNames = scaleNotes.Select(n => n.NoteName).ToArray();
            var capturedMelody = new List<MidiGenerator.GuideNote>(planned.Count);
            foreach (var n in emitted)
            {
                int midi = n.midi;
                var note = DryWetMidiNote.Get((SevenBitNumber)midi);
                double dur = Math.Max(MinNoteBeats, n.dur);

                Diagnostics.TonalityAudit.Check(
                    "Melody", note, auditScaleNames, null,
                    n.beat, beatsPerBar,
                    part.Tonality, part.RootNote,
                    "figure", card.name,
                    _settings == null || _settings.tonalityAuditShowInfo);

                pb.MoveToTime(BeatsToSpan(n.beat, beatSpan));
                pb.Note(note, BeatsToSpan(dur, beatSpan), (SevenBitNumber)Mathf.Clamp(n.vel, 1, 127));
                capturedMelody.Add(new MidiGenerator.GuideNote { startBeats = n.beat, durBeats = dur, note = note });
            }

            // SOLO-3: the echo's repeats and the second voice. They sound, but the band does not take them as the melody.
            if (solo != null)
                foreach (var n in solo.extra)
                {
                    pb.MoveToTime(BeatsToSpan(n.beat, beatSpan));
                    pb.Note(DryWetMidiNote.Get((SevenBitNumber)Mathf.Clamp(MelodyFigurePlanner.DegreeToMidi(intervals, rootMidi, n.degree), 0, 127)),
                        BeatsToSpan(Math.Max(MinNoteBeats, n.dur), beatSpan), (SevenBitNumber)Mathf.Clamp(n.velocity, 1, 127));
                }

            var file = pb.Build().ToFile(tempoMap);
            // MGP-MEL-GLIDE-1 (opt-in): post-build surgery, the bass molde — BEFORE
            // StampBankAndPatch / ForceAllChannel. Off or no glides = the file is not touched.
            int glideCount = 0;
            if (card.glide != null && card.glide.IsActive)
            {
                var glideNotes = new List<(double beat, double dur, int midi)>(emitted.Count);
                foreach (var n in emitted) glideNotes.Add((n.beat, Math.Max(MinNoteBeats, n.dur), n.midi));
                var glides = MelodyGlidePlanner.Plan(glideNotes, planned.Select(p => p.slur).ToList(), card.glide);
                var ramps = new List<PitchBendWriter.RampGesture>(glides.Count);
                foreach (var g in glides)
                    ramps.Add(new PitchBendWriter.RampGesture(
                        TimeConverter.ConvertFrom(BeatsToSpan(g.startBeat, beatSpan), tempoMap),
                        TimeConverter.ConvertFrom(BeatsToSpan(g.endBeat, beatSpan), tempoMap),
                        g.fromSemitones, 0));
                PitchBendWriter.ApplyGestures(file, null, ramps);
                glideCount = ramps.Count;
            }
            StampBankAndPatch(file, instrument, channel);
            MarkSlurs(file, planned, beatSpan, tempoMap);   // MGP-MEL-HOLD-1: CC68 around slurred notes
            if (solo != null) MarkSounds(file, solo, beatSpan, tempoMap);
            ForceAllChannel(file, channel);

            if (!fits)
                Debug.LogWarning($"[MelodyTrackComposer] (figure) '{card.name}': the melody is wider " +
                                 $"than '{instrument.name}' (octaves {instrument.octaveMin - 1}..{instrument.octaveMax - 1}); " +
                                 $"some notes fall outside it. Lower the figure's range.");
            if (_settings?.logGenerator == true)
            {
                var (tracks, notes, lastTick) = Inspect(file);
                Debug.Log($"[MelodyTrackComposer] (figure) '{card.name}' figure={card.figureSettings?.figure} " +
                          $"seed={seed} (card {card.figureSeed}, varyPerSong={card.figureVaryPerSong}) " +
                          $"rootOctave={rootOct} notes={notes} lastTick={lastTick} part='{part.Name}'" +
                          (listenBlock != null ? $" listen=On (planned→heard {emitted.Count})" +
                              (part.Connection != BandConnection.ByCards ? $" connection={part.Connection}" : "") : "") +
                          (card.figureSettings != null && card.figureSettings.runs > 0 ? $" runs={card.figureSettings.runs:0.##}" : "") +
                          (part.MelodyHeat > 0 ? $" heat={part.MelodyHeat}" : "") +
                          (palette != null ? $" scale={figure.scale}" : "") +
                          (sounding != null ? " D0=sounding-chord" : "") +
                          (glideCount > 0 ? $" glide={card.glide.mode} ({glideCount})" : "") + ".");
            }

            if (solo != null)
                Debug.Log($"[MelodyTrackComposer] (solo) '{card.name}': {solo.first}{(solo.second != solo.first ? " → " + solo.second : "")}, " +
                          $"{solo.line.Count} notes, {solo.extra.Count} extra, seed={seed}.");

            if (ctx != null && ctx.SetMelodyForPartMusician != null)
                ctx.SetMelodyForPartMusician(part, trackCfg?.MusicianId, capturedMelody);

            ctx?.ReportResolved?.Invoke(new ResolvedTrackChoice
            {
                source = ResolvedSource.CardFigure,
                sourceAssetName = card.name,
            });

            return file;
        }

        /// <summary>
        /// V7 D0 = A: maps a beat to the beat the chord lookups should read, so the
        /// melody hears the chord that SOUNDS. A beat inside a pushed change
        /// (<c>[at, nominal)</c>) reads the new chord (<c>nominal</c>). Null when the
        /// plan pushes nothing (no plan, or anticipation off): the lookups stay as they were.
        /// </summary>
        public static Func<double, double> SoundingBeatLookup(IReadOnlyList<HarmonicRhythmPlanner.Entry> plan)
        {
            if (plan == null) return null;
            var pushed = plan.Where(p => p != null && p.ant > 0).Select(p => (p.at, p.nominal)).ToArray();
            if (pushed.Length == 0) return null;
            return beat =>
            {
                foreach (var (at, nominal) in pushed)
                    if (beat >= at - 1e-9 && beat < nominal - 1e-9) return nominal;
                return beat;
            };
        }

        /// <summary>
        /// V7 (MGP-MEL-LISTEN-1): what the band published, as <see cref="MelodyListenPlanner.Band"/>,
        /// and the planner run on the planned notes. Drum accents (with strong kick / snare / crash
        /// read from the onsets, as the ear page's accents()), fills (a run of fill accents, to the
        /// end of the bar of its last stroke), the Backing and Bassline claims, the plan.
        /// Missing sources degrade to "nothing to hear" for that behaviour.
        /// </summary>
        static List<MelodyListenPlanner.LNote> ListenToBand(
            SongConfig.PartConfig part, MidiGenerator.GenContext ctx, MelodyListenPlanner.Options opt,
            IReadOnlyList<MelodyFigurePlanner.Note> planned,
            IReadOnlyList<(double beat, double dur, int midi, int vel)> emitted,
            Func<double, int[]> pcsAt, int bpb)
        {
            var band = BandFor(part, ctx, pcsAt, bpb);
            var notes = new List<MelodyListenPlanner.LNote>(planned.Count);
            for (int i = 0; i < planned.Count; i++)
                notes.Add(new MelodyListenPlanner.LNote
                {
                    s = emitted[i].beat, d = emitted[i].dur, m = emitted[i].midi, v = emitted[i].vel,
                    bar = planned[i].bar, fin = planned[i].phraseEnd, firma = planned[i].signature, src = i,
                });
            return MelodyListenPlanner.Listen(notes, band, opt);
        }

        public static MelodyListenPlanner.Band BandFor(
            SongConfig.PartConfig part, MidiGenerator.GenContext ctx, Func<double, int[]> pcsAt, int bpb)
        {
            var band = new MelodyListenPlanner.Band { bpb = bpb, pcsAt = pcsAt };
            var published = ctx?.GetAccentsForPart?.Invoke(part, TrackRole.Rhythm);
            var onsets = ctx?.GetRhythmOnsetsForPart?.Invoke(part);
            if (published != null)
            {
                var sorted = published.OrderBy(a => a.beat).ToList();
                foreach (var a in sorted)
                {
                    var acc = new MelodyListenPlanner.Acc { b = a.beat, w = a.weight, fill = a.isFill };
                    if (onsets != null)
                        foreach (var o in onsets)
                        {
                            if (Math.Abs(o.beat - a.beat) > AccentFollowPlanner.MatchEps) continue;
                            double v = o.velocity / 127.0;
                            double w = AccentDeriver.InstrumentWeight(o.instrument) * v * v;
                            switch (o.instrument)
                            {
                                case GeneralMidiPercussion.AcousticBassDrum:
                                case GeneralMidiPercussion.BassDrum1:
                                    if (w >= 0.36) acc.k = true; break;
                                case GeneralMidiPercussion.AcousticSnare:
                                case GeneralMidiPercussion.ElectricSnare:
                                    if (w >= 0.36) acc.sn = true; break;
                                case GeneralMidiPercussion.CrashCymbal1:
                                case GeneralMidiPercussion.CrashCymbal2:
                                    acc.cr = true; break;
                            }
                        }
                    band.acc.Add(acc);
                }
                var entries = new List<double>();
                var closes = new List<double>();
                AccentFollowPlanner.FillEdges(published, entries, closes);
                for (int i = 0; i < entries.Count && i < closes.Count; i++)
                    band.fills.Add(new MelodyListenPlanner.Fill
                    {
                        s = entries[i],
                        e = (AccentFollowPlanner.BarOf(closes[i], bpb) + 1) * (double)bpb,
                    });
            }
            band.claims = AccentFollowPlanner.ClaimedBeats(ctx?.GetAccentsForPart, part,
                TrackRole.Backing, TrackRole.Bassline);
            var plan = ctx?.harmonicRhythmPlan;
            if (plan != null)
                foreach (var p in plan)
                    if (p != null)
                        band.plan.Add(new MelodyListenPlanner.Step { nominal = p.nominal, at = p.at, ant = p.ant, breath = p.breath });
            return band;
        }

        /// <summary>D-MELFIG-6=A: the card's seed, or mixed with the track seed (murmur3 fmix).</summary>
        public static int FigureSeed(int cardSeed, bool varyPerSong, int trackSeed)
        {
            if (!varyPerSong) return cardSeed;
            unchecked
            {
                uint h = (uint)trackSeed;
                h ^= h >> 16; h *= 0x85ebca6bu; h ^= h >> 13; h *= 0xc2b2ae35u; h ^= h >> 16;
                return cardSeed ^ (int)h;
            }
        }

        /// <summary>Chord ROOT degree (0..6) sounding at a beat, the progression tiled
        /// over the part. The degree accidental is ignored: the planner builds the
        /// triad in the scale, as the workshop does. No progression → the tonic.</summary>
        /// <summary>
        /// MGP-MEL-CHORDFIT-1: the pitch classes (0..11 from the tonic) of the chord that really
        /// sounds at a beat, built exactly as ChordTrackComposer and the bass build it (the
        /// degree's note, its accidental, the quality). Null when there is no progression.
        /// </summary>
        public static Func<int, double, int[]> ChordPcsLookup(ChordProgressionData prog, NoteName[] scaleNames, int beatsPerBar)
        {
            var evts = (prog?.events ?? new List<ChordProgressionData.ChordEvent>())
                .OrderBy(e => e.startStep).ToList();
            if (evts.Count == 0 || scaleNames == null || scaleNames.Length == 0) return null;
            int sub = Math.Max(1, prog.subdivisions);
            int total = prog.TotalSteps(beatsPerBar);
            if (total <= 0) total = evts.Max(e => e.startStep + Math.Max(1, e.lengthSteps));
            int tonic = (int)scaleNames[0];
            var pcsOf = evts.Select(e =>
            {
                var root = TransposeNoteName(scaleNames[(int)e.degree % scaleNames.Length], e.degreeAccidental);
                return GetChordNoteNames(root, e.quality).Select(nn => (((int)nn - tonic) % 12 + 12) % 12).ToArray();
            }).ToArray();
            return (bar, beat) =>
            {
                int step = (int)Math.Floor(beat * sub + 1e-9);
                step = ((step % total) + total) % total;
                int pick = 0;
                for (int i = 0; i < evts.Count; i++) if (evts[i].startStep <= step) pick = i;
                return pcsOf[pick];
            };
        }

        /// <summary>
        /// MGP-MEL-HOLD-1: a slurred group (an anchor note and the slur notes after it) gets
        /// CC68 (legato footswitch) = 127 just after the anchor starts and = 0 when the group
        /// ends. The singer (ALWTTT V8) sings notes that start under CC68 on the same syllable,
        /// gliding; a GM synth ignores or ties them.
        /// </summary>
        static void MarkSlurs(MidiFile file, IReadOnlyList<MelodyFigurePlanner.Note> planned, MusicalTimeSpan beatSpan, TempoMap tempoMap)
        {
            var chunk = file.GetTrackChunks().FirstOrDefault();
            if (chunk == null || planned.All(n => !n.slur)) return;
            using var mgr = chunk.ManageTimedEvents();
            for (int i = 1; i < planned.Count; i++)
            {
                if (!planned[i].slur || planned[i - 1].slur) continue;
                int j = i; while (j + 1 < planned.Count && planned[j + 1].slur) j++;
                double on = planned[i - 1].beat + Math.Min(0.05, planned[i - 1].dur / 4);
                double off = planned[j].beat + planned[j].dur;
                long tOn = TimeConverter.ConvertFrom(BeatsToSpan(on, beatSpan), tempoMap);
                long tOff = TimeConverter.ConvertFrom(BeatsToSpan(off, beatSpan), tempoMap);
                mgr.Objects.Add(new TimedEvent(new ControlChangeEvent((SevenBitNumber)68, (SevenBitNumber)127), tOn));
                mgr.Objects.Add(new TimedEvent(new ControlChangeEvent((SevenBitNumber)68, (SevenBitNumber)0), tOff));
                i = j;
            }
        }

        /// <summary>SOLO-3: which of the soloist's sounds plays from each point on (<see cref="SoloCharacterPlanner.SoundController"/>).</summary>
        static void MarkSounds(MidiFile file, SoloCharacterPlanner.Solo solo, MusicalTimeSpan beatSpan, TempoMap tempoMap)
        {
            var chunk = file.GetTrackChunks().FirstOrDefault();
            if (chunk == null) return;
            using var mgr = chunk.ManageTimedEvents();
            foreach (var (beat, value) in solo.sounds)
                mgr.Objects.Add(new TimedEvent(new ControlChangeEvent((SevenBitNumber)SoloCharacterPlanner.SoundController, (SevenBitNumber)value),
                    TimeConverter.ConvertFrom(BeatsToSpan(beat, beatSpan), tempoMap)));
        }

        public static Func<double, int> ChordRootLookup(ChordProgressionData prog, int beatsPerBar)
        {
            var evts = (prog?.events ?? new List<ChordProgressionData.ChordEvent>())
                .OrderBy(e => e.startStep).ToList();
            if (evts.Count == 0) return _ => 0;
            int sub = Math.Max(1, prog.subdivisions);
            int total = prog.TotalSteps(beatsPerBar);
            if (total <= 0) total = evts.Max(e => e.startStep + Math.Max(1, e.lengthSteps));
            return beat =>
            {
                int step = (int)Math.Floor(beat * sub + 1e-9);
                step = ((step % total) + total) % total;
                int pick = 0;
                for (int i = 0; i < evts.Count; i++) if (evts[i].startStep <= step) pick = i;
                return (int)evts[pick].degree;
            };
        }

        /// <summary>
        /// D-MELFIG-7=A: the root octave that puts the whole planned melody inside the
        /// instrument band (octaveMin-1 .. octaveMax-1, the ChooseMelodicRegister
        /// convention), centred; ties go low. If none fits, the least overflow.
        /// </summary>
        public static int ChooseFigureRootOctave(
            IReadOnlyList<MelodyFigurePlanner.Note> planned, int[] intervals, int rootPc,
            int instrumentOctaveMin, int instrumentOctaveMax, out bool fits)
        {
            int minOct = instrumentOctaveMin - 1, maxOct = instrumentOctaveMax - 1;
            int lowMidi = (minOct + 1) * 12, highMidi = (maxOct + 1) * 12 + 11;
            int lo = int.MaxValue, hi = int.MinValue;
            foreach (var n in planned)
            {
                int rel = MelodyFigurePlanner.DegreeToMidi(intervals, 0, n.degree);
                lo = Math.Min(lo, rel); hi = Math.Max(hi, rel);
            }
            if (lo > hi) { lo = 0; hi = 0; }
            double bandCenter = (lowMidi + highMidi) / 2.0;
            int best = Mathf.Clamp((minOct + maxOct) / 2, minOct, maxOct);
            double bestOver = double.MaxValue, bestDist = double.MaxValue;
            for (int o = minOct - 3; o <= maxOct + 1; o++)
            {
                int root = (o + 1) * 12 + rootPc;
                double over = Math.Max(0, lowMidi - (root + lo)) + Math.Max(0, (root + hi) - highMidi);
                double dist = Math.Abs(root + (lo + hi) / 2.0 - bandCenter);
                if (over < bestOver || (over == bestOver && dist < bestDist))
                { best = o; bestOver = over; bestDist = dist; }
            }
            fits = bestOver == 0;
            return best;
        }

        private MidiFile ComposeMelodyFromProgression(
            MIDIInstrumentSO instrument,
            int bpm,
            SongConfig.PartConfig part,
            SongConfig.PartConfig.TrackConfig trackCfg,
            ChordProgressionData prog,
            int channel,
            MidiGenerator.GenContext ctx,
            TonalityProfileSO profile)
        {
            // -------------------------------
            // 0) Resolve authoring from card
            // -------------------------------
            // Typed base in TrackParameters.Style; melody bundle derives from it.
            var cardCfg = trackCfg?.Parameters?.Style as MelodyCardConfigSO; // may be null
            // Build effective leading (leading override wins; else constructor _cfg)
            var effectiveLeading = cardCfg?.leadingOverride != null ? cardCfg.leadingOverride : _cfg;

            // If palette override is provided, clone the leading (avoid mutating assets) and swap its palette.
            if (cardCfg?.phrasePaletteOverride != null)
            {
                var clone = ScriptableObject.Instantiate(effectiveLeading);
                clone.phrasePalette = cardCfg.phrasePaletteOverride;
                effectiveLeading = clone;
            }

            // Resolve leading allowed degrees
            HashSet<int> allowedDegrees = null;
            if (effectiveLeading != null &&
                effectiveLeading.restrictToScaleDegrees &&
                effectiveLeading.allowedScaleDegrees != null &&
                effectiveLeading.allowedScaleDegrees.Count > 0)
            {
                allowedDegrees = new HashSet<int>(effectiveLeading.allowedScaleDegrees);
            }

            // MEL-NULL-1 (C): the phrase palette is a HARD PRECONDITION of the procedural
            // pipeline, not an optional flourish. Without one, PhrasePlanner cannot plan a
            // single slot — it logged an error per chord span and returned null, and the
            // composer's `foreach` over that null aborted the ENTIRE song render (rhythm,
            // backing and bass included) with an NRE. A missing optional authoring asset
            // must never kill the render: fail once, loudly, and yield an empty melody track
            // so every other role still renders. Surfaced by the multi-track smoke harness.
            if (effectiveLeading == null || effectiveLeading.phrasePalette == null)
            {
                Debug.LogError(
                    $"[MelodyTrackComposer] No phrase palette for part '{part?.Name}' " +
                    $"(musician='{trackCfg?.MusicianId}', leading=" +
                    $"'{effectiveLeading?.name ?? "null"}'). The procedural melody pipeline " +
                    "cannot run — emitting an EMPTY melody track so the rest of the song " +
                    "still renders. Fix by assigning a PhrasePaletteSO to the leading config " +
                    "(MidiGenPlayConfig.melodicLeading), or to the melody card's " +
                    "leadingOverride / phrasePaletteOverride, or by giving the track an " +
                    "authored MelodyPatternData (which takes the ComposeFromPattern path and " +
                    "needs no palette).");
                return new MidiFile();
            }

            // Make the planner use the effective leading (so the palette is honored)
            _phrasePlanner = new PhrasePlanner(effectiveLeading, _phraseMemory);

            // MGP-ALWTTT-DBG-1 (Ask A): archetype-per-span accumulator for the
            // procedural readback (one entry per chord span, in span order).
            var archetypesBySpan = new List<string>();

            // Per-part base strategy from style (if any); otherwise keep constructor default
            var baseForThisPart = _baseStrategy;
            _melodicStyle = cardCfg?.style;
            if (_melodicStyle != null)
                baseForThisPart = ResolveStrategy(_melodicStyle.baseStrategy);

            // MGP-MEL-1 P3: observability -- the EFFECTIVE leading/palette
            // after resolving card overrides, so authoring can confirm from
            // the log which config the strategies actually consume (the F1
            // root-cause hunt could not). logGenerator-gated, zero rng draws.
            // NOTE: when phrasePaletteOverride applied, the leading name shows
            // the runtime clone's "(Clone)" suffix -- cosmetic, on record.
            if (_settings?.logGenerator == true)
            {
                string leadingSrc = cardCfg?.leadingOverride != null
                    ? "card.leadingOverride" : "default(_cfg)";
                string paletteSrc = cardCfg?.phrasePaletteOverride != null
                    ? "card.phrasePaletteOverride" : "leading.phrasePalette";
                Debug.Log(
                    $"[MelodyTrackComposer] Effective leading='{effectiveLeading.name}' ({leadingSrc}) " +
                    $"palette='{(effectiveLeading.phrasePalette != null ? effectiveLeading.phrasePalette.name : "null")}' ({paletteSrc}) " +
                    $"noteSource={effectiveLeading.noteSource} " +
                    // MGP-TRIAGE-ALWTTT-R3 (E2, D-MGPT-2=B): PREF, not a
                    // bound. ScaleFlow multiplies an over-step candidate's
                    // weight by 0.01 (ComputeMotionWeight) rather than
                    // excluding it, and AscendingClimb's no-candidate
                    // fallbacks leave the limit deliberately. Named so the
                    // log cannot be read as a contract.
                    $"maxStepPref={effectiveLeading.maxStepSemitones} " +
                    $"chanceRepeat={effectiveLeading.chanceRepeatNote:0.##} " +
                    $"restrictDegrees={effectiveLeading.restrictToScaleDegrees} " +
                    $"allowedDegrees={(allowedDegrees != null ? allowedDegrees.Count.ToString() : "-")}");
            }

            if (_settings?.logGenerator == true)
                Debug.Log(_melodicStyle != null
                    ? $"<color=yellow>[MelodyTrackComposer] Using melodic style " +
                      $"'{_melodicStyle.name}' baseStrategy={_melodicStyle.baseStrategy}</color>"
                    : "<color=yellow>[MelodyTrackComposer] No melodic style card " +
                      "(Style absent or not a MelodyCardConfigSO) — constructor defaults.</color>");

            // RNG, timeline, etc.
            var rng = ctx?.rng ?? new System.Random();
            var tempoMap = TempoMap.Create(Tempo.FromBeatsPerMinute(bpm));
            var pb = new PatternBuilder().MoveToStart();

            // === Global timing info for the part ===
            var tsInfo = GetTimeSignatureDetails(part.TimeSignature, bpm);
            int beatsPerBar = tsInfo.BeatsPerMeasure;
            // MEL-BEATUNIT-1: one Part beat as a musical span (4/4 -> Quarter,
            // 6/8 -> Eighth). Meter authority per SSoT_CONTRACTS.md section 5.
            var beatSpan = GetBeatSpan(part.TimeSignature);

            // Progression timing resolution:
            int stepsPerBeat = Mathf.Max(1, prog.subdivisions);

            // === Tonal / scale info ===
            var scale = GetScaleFromTonality(part.Tonality, part.RootNote);
            var scaleNames = GetNotesFromScale(scale, part.RootNote, 4, 7)
                                .Select(n => n.NoteName)
                                .ToArray();

            int partMeasures = Mathf.Max(1, part.Measures);
            double partTotalBeats = partMeasures * beatsPerBar;
            var tonicPc = scaleNames[0]; // degree-0 pitch class (tonic)

            // NoteName -> 0..6 scale degree index in this tonality
            var degreeLookup = new Dictionary<NoteName, int>();
            for (int i = 0; i < scaleNames.Length && i < 7; i++)
                if (!degreeLookup.ContainsKey(scaleNames[i])) degreeLookup[scaleNames[i]] = i;

            // === Sort chord progression events in time ===
            var evts = (prog.events ?? new List<ChordProgressionData.ChordEvent>())
                        .OrderBy(e => e.startStep)
                        .ToList();
            if (evts.Count == 0) return new MidiFile(); // nothing to do

            DryWetMidiNote lastMelody = null;
            var capturedMelody = new List<MidiGenerator.GuideNote>();

            // Local helper: weighted pick of per-phrase directives
            WeightedPhraseDirective PickDirective(
                List<WeightedPhraseDirective> list, System.Random r)
            {
                if (list == null || list.Count == 0) return null;
                float sum = 0f; foreach (var w in list) sum += Mathf.Max(0f, w.weight);
                float target = (float)(r.NextDouble() * Mathf.Max(sum, 0.0001f));
                foreach (var w in list)
                {
                    target -= Mathf.Max(0f, w.weight);
                    if (target <= 0f) return w;
                }
                return list[list.Count - 1];
            }

            DryWetMidiNote intervalAnchor = null;
            bool intervalAnchorSet = false;
            DryWetMidiNote lastIntervalTarget = null;   // the last note AFTER interval logic
            int cumulativeSemisFromAnchor = 0;          // optional if you want cumulative from anchor
            int intervalStepIndex = 0;

            // walk chord-by-chord (currently 1 phrase per chord span)
            for (int chordIndex = 0; chordIndex < evts.Count; chordIndex++)
            {
                var ce = evts[chordIndex];

                // --- 1. Harmonic context: chord pitch classes for this span ---
                // MGP-TONALITY-1 D-TON10 (F-TON-ACC-1): same accidental law
                // as backing and bass. Feeds the candidate pool, so with
                // PreferChordTones the melody now targets the chord that is
                // actually sounding. Identity when degreeAccidental==0.
                var degreeRoot = TransposeNoteName(
                    scaleNames[(int)ce.degree], ce.degreeAccidental);
                var chordPitchClasses = GetChordNoteNames(degreeRoot, ce.quality);

                // --- 2. Convert chord event timing (steps) -> beats ---
                double chordStartBeats = ce.startStep / (double)stepsPerBeat;
                double chordBeats = Mathf.Max(1, ce.lengthSteps) / (double)stepsPerBeat;

                // --- 3. Ask the PhrasePlanner to create expressive phrase slots ---
                var phraseSlots = _phrasePlanner.PlanPhraseSlotsForSpan(
                    chordStartBeats, chordBeats, beatsPerBar, chordIndex, rng, profile);

                // MGP-ALWTTT-DBG-1 (Ask A): capture the archetype chosen for
                // THIS span (planner observability property — no extra draws).
                archetypesBySpan.Add(_phrasePlanner.LastPlannedArchetypeName);

                // Choose the active strategy for THIS phrase (style can override per-phrase)
                IMelodyStrategy activeStrategy = baseForThisPart;
                var contour = ContourConstraint.None;
                RepeatLastNotesDirective repeat = null;
                InterPhraseIntervalDirective interval = null;

                if (_melodicStyle != null && _melodicStyle.usePerPhraseOverrides
                    && _melodicStyle.perPhraseDirectives != null
                    && _melodicStyle.perPhraseDirectives.Count > 0)
                {
                    var pickedDir = PickDirective(_melodicStyle.perPhraseDirectives, rng);
                    if (pickedDir != null)
                    {
                        // MGP-MEL-1 P2.1: the former MelodyStrategyId? field
                        // could never persist (Unity does not serialize
                        // Nullable<T>) -- the live read is now the explicit
                        // bool + value pair on WeightedPhraseDirective.
                        if (pickedDir.useOverrideStrategy)
                            activeStrategy = ResolveStrategy(pickedDir.overrideStrategy);

                        contour = pickedDir.contour;
                        // MGP-MEL-1 F1 (root cause of the flat-pitch defect):
                        // RepeatLastNotesDirective is a [Serializable] CLASS --
                        // Unity deserializes it as a non-null instance on EVERY
                        // directive, so "!= null" carries no authoring intent.
                        // The intent signal is .enabled (the exact contract
                        // ApplyIntervalDirective already applies to
                        // interval.enabled). Passing the raw reference made
                        // every directive-bearing phrase take the decorator's
                        // repeat branch and pin the whole phrase to its first
                        // note.
                        repeat = (pickedDir.repeatDirective != null &&
                                  pickedDir.repeatDirective.enabled)
                            ? pickedDir.repeatDirective : null;
                        interval = pickedDir.intervalDirective;
                    }

                    if (pickedDir != null && _settings?.logGenerator == true)
                    {
                        string intervalInfo = "none";
                        if (pickedDir.intervalDirective?.enabled == true)
                        {
                            var iv = pickedDir.intervalDirective;
                            switch (iv.mode)
                            {
                                case IntervalMode.FixedSemitones:
                                    intervalInfo = $"Fixed semis={iv.semitonesPerPhrase}";
                                    break;
                                case IntervalMode.PerDirectionSemitones:
                                    intervalInfo = $"Weighted semis (up={iv.upSemitones.Count}, down={iv.downSemitones.Count})";
                                    break;
                                case IntervalMode.PerDirectionScaleSteps:
                                    intervalInfo = $"Weighted SCALE steps (up={iv.upScaleSteps.Count}, down={iv.downScaleSteps.Count})";
                                    break;
                            }
                        }

                        /*
                        Debug.Log(
                            $"<color=yellow>[MelodyTrackComposer] Phrase dir | chordIdx={chordIndex} " +
                            $"overrideStrategy={pickedDir.overrideStrategy} " +
                            $"contour={pickedDir.contour} " +
                            $"intervalEnabled={pickedDir.intervalDirective?.enabled} " +
                            $"interval={intervalInfo}</color>");*/
                    }
                }

                if (contour != ContourConstraint.None || repeat != null)
                    activeStrategy =
                        new ConstrainedMelodyStrategy(
                            activeStrategy, contour, repeat,
                            logSnaps: _settings?.logGenerator == true);

                // track info about this phrase so we can fill in PhraseState:
                DryWetMidiNote phraseFirstNote = null;
                DryWetMidiNote phrasePeakNote = null;

                bool IsFinalSlotOfPart(PhrasePlanner.PhraseSlot s)
                {
                    bool lastChord = (chordIndex == evts.Count - 1);
                    bool lastSlot = (s.slotIndexInPhrase == s.totalSlotsInPhrase - 1);
                    return lastChord && lastSlot;
                }

                // --- 4. For each planned slot, pick pitch (or rest) and emit MIDI ---
                foreach (var slot in phraseSlots)
                {
                    if (!slot.playNote) { lastMelody = null; continue; }

                    // Build the PhraseState for this slot (what the strategy sees):
                    var phraseState = new PhrasePlanner.PhraseState
                    {
                        PhraseIndex = slot.phraseId,
                        NoteIndexInPhrase = slot.slotIndexInPhrase,
                        TotalNotesInPhrase = slot.totalSlotsInPhrase,
                        IsStrongBeat = slot.isAccent,
                        IsPhraseEnd = slot.isPhraseEnd,
                        DesiredContourDir = slot.desiredContourDir,
                        PhraseStartNote = phraseFirstNote,
                        PhrasePeakNote = phrasePeakNote
                    };

                    // Part-level context
                    var partState = new MelodyPartState
                    {
                        ChordIndex = chordIndex,
                        TotalChords = evts.Count,
                        IsFinalSlotOfPart = IsFinalSlotOfPart(slot),
                        PartStartBeat = 0.0,
                        PartTotalBeats = partTotalBeats,
                        TonicPC = tonicPc
                    };

                    // Ask the chosen strategy for the pitch here
                    // (Style → Strategy → Constraints)
                    var picked = activeStrategy.PickNext(
                        chordPitchClasses,
                        scaleNames,
                        degreeLookup,
                        lastMelody,
                        instrument,
                        effectiveLeading,
                        rng,
                        phraseState,
                        profile,
                        partState,
                        allowedDegrees);

                    // MGP-TONALITY-1 Task 2: remember the strategy's pick so
                    // the emission audit can attribute a violation to the
                    // interval directive when it changes the pitch class.
                    // Log-only local; never read by generation.
                    var preIntervalPick = picked;

                    // Apply inter-phrase interval pattern here
                    picked = ApplyIntervalDirective(
                        picked,
                        interval, // from style (may be null)
                        instrument,
                        profile,
                        scaleNames,
                        degreeLookup,
                        ref intervalAnchor,
                        ref intervalAnchorSet,
                        ref lastIntervalTarget,
                        ref cumulativeSemisFromAnchor,
                        ref intervalStepIndex,
                        chordIndex,
                        rng);

                    if (picked == null) { lastMelody = null; continue; }

                    // MGP-TONALITY-1 Task 2 (log-only): audit the EMITTED
                    // note against the part scale and this span's chord PCs
                    // (accidental-blind, as this composer computes them
                    // today -- F-TON-ACC-1 measures belief, not truth).
                    {
                        string tonOrigin =
                            (interval != null && interval.enabled &&
                             (preIntervalPick == null ||
                              preIntervalPick.NoteName != picked.NoteName))
                                ? "interval-directive"
                                : repeat != null
                                    ? "strategy+motif"
                                    : contour != ContourConstraint.None
                                        ? "strategy+contour"
                                        : "strategy";
                        Diagnostics.TonalityAudit.Check(
                            "Melody", picked, scaleNames, chordPitchClasses,
                            slot.whenBeat, beatsPerBar,
                            part.Tonality, part.RootNote,
                            tonOrigin,
                            archetypesBySpan.Count > 0
                                ? archetypesBySpan[archetypesBySpan.Count - 1]
                                : null,
                            _settings == null || _settings.tonalityAuditShowInfo);
                    }

                    // Track phrase-first and phrase-peak for future slots this phrase
                    if (phraseFirstNote == null) phraseFirstNote = picked;
                    if (phrasePeakNote == null ||
                        MelodyStrategyCommon.Semis(picked) >
                        MelodyStrategyCommon.Semis(phrasePeakNote))
                    {
                        phrasePeakNote = picked;
                    }

                    int velocityVal =
                        ChooseVelocityForSlot(slot, picked, profile, rng, effectiveLeading);
                    var velocity7 = (SevenBitNumber)Mathf.Clamp(velocityVal, 1, 127);

                    // --- DEBUG: per-note inspection ---
                    if (_settings?.logGenerator == true)
                    {
                        // Is this note a chord tone?
                        bool isChordTone = chordPitchClasses.Contains(picked.NoteName);

                        // Scale degree (0..6) if available, -1 otherwise
                        int degreeIdx = -1;
                        if (degreeLookup != null && degreeLookup.TryGetValue(picked.NoteName, out var idx))
                            degreeIdx = idx;

                        // Step in semitones from previous melody note (0 if none)
                        // MGP-TRIAGE-ALWTTT-R3 (E2, D-MGPT-2=B): this is the
                        // distance between EMITTED notes -- measured after the
                        // strategy, after ConstrainedMelodyStrategy's contour
                        // snap AND after ApplyIntervalDirective, which moves
                        // the note by design. It is NOT the quantity
                        // maxStepSemitones weights, so emittedStep > maxStepPref
                        // is expected and is not a contract violation.
                        int stepFromLast = 0;
                        if (lastMelody != null)
                        {
                            stepFromLast = Mathf.Abs(
                                MelodyStrategyCommon.Semis(picked) -
                                MelodyStrategyCommon.Semis(lastMelody));
                        }

                        Debug.Log(
                            $"[MelodySlot] chord={chordIndex} " +
                            $"beat={slot.whenBeat:F2} dur={slot.durBeats:F2} " +
                            $"note={picked} degree={degreeIdx} " +
                            $"chordTone={isChordTone} emittedStep={stepFromLast} " +
                            $"vel={velocityVal} accent={slot.isAccent} " +
                            $"phraseEnd={slot.isPhraseEnd} " +
                            $"phraseId={slot.phraseId} slot={slot.slotIndexInPhrase}/{slot.totalSlotsInPhrase}");
                    }
                    // --- end DEBUG ---

                    var startTs = BeatsToSpan(slot.whenBeat, beatSpan);
                    var durTs = BeatsToSpan(slot.durBeats, beatSpan);

                    pb.MoveToTime(startTs);
                    pb.Note(picked, durTs, velocity7);

                    capturedMelody.Add(new MidiGenerator.GuideNote
                    {
                        startBeats = slot.whenBeat,
                        durBeats = slot.durBeats,
                        note = picked
                    });

                    lastMelody = picked;
                    if (slot.isPhraseEnd)
                        _phraseMemory.lastPhraseEndNote = picked;
                }

                // sync planner memory across chords
                _phraseMemory = _phrasePlanner.GetMemory();
                _phraseMemory.lastPhraseEndNote = lastMelody;
                _phrasePlanner.SetMemory(_phraseMemory);
            }

            // --- finalize MIDI ---
            var file = pb.Build().ToFile(tempoMap);
            StampBankAndPatch(file, instrument, channel);
            ForceAllChannel(file, channel);

            if (_settings?.logGenerator == true)
            {
                var (tracks, notes, lastTick) = Inspect(file);
                Debug.Log($"[MelodyTrackComposer] " +
                    $"tracks={tracks} notes={notes} lastTick={lastTick}");
            }

            // cache guide notes for other systems
            if (ctx != null && ctx.SetMelodyForPartMusician != null)
            {
                var musicianId = trackCfg?.MusicianId;
                ctx.SetMelodyForPartMusician(part, musicianId, capturedMelody);
            }

            // MGP-ALWTTT-DBG-1 (Ask A): procedural readback — the corrected
            // melody payload is the LIST of archetypes chosen per chord span
            // (not a single pattern identity; no pattern asset exists here).
            ctx?.ReportResolved?.Invoke(new ResolvedTrackChoice
            {
                source = ResolvedSource.Procedural,
                melodyArchetypesBySpan = archetypesBySpan,
            });

            return file;
        }

        // === Phase 4: authored-melody pattern-override path ==========================
        //
        // Renders a MelodyPatternData directly instead of the procedural pipeline
        // (analogous to RhythmTrackComposer's DrumPatternData -> ComposeFromGrid).
        // Each note's (degree, octaveOffset) resolves to an absolute pitch against the
        // active Part tonality/root; timing stays in beats, and one beat is the PART's beat
        // unit (MEL-BEATUNIT-1, via BeatsToSpan -- 4/4 quarter, 6/8 eighth), matching
        // ComposeMelodyFromProgression; the authored loop is tiled to fill the Part.
        // No RNG is consumed, so the same pattern + same tonality/root + same meter yields
        // byte-identical MIDI, and ctx.rng draw order for other tracks is unaffected.
        // Runtime-only; no editor dependency.
        /// <summary>Floor so a zero or negative authored duration still sounds. Shared by
        /// the render path (<see cref="ComposeFromPattern"/>) and the resolution seam.</summary>
        public const double MinNoteBeats = 0.05;

        /// <summary>
        /// MEL-BEATUNIT-1: the SINGLE beats-to-span conversion used by every melody
        /// emission site (both live paths and the currently unreachable per-beat
        /// fallback). <paramref name="beatSpan"/> is
        /// <c>MusicTheory.GetBeatSpan(part.TimeSignature)</c>.
        ///
        /// Deviation on record (mirrors BassTrackComposer / CA-F2, SD-F2-3=B): the
        /// legacy melody paths multiplied MusicalTimeSpan.Quarter unconditionally, so
        /// in every beat-unit != 4 meter (6/8, 9/8, 12/8, 7/8) melody rendered at half
        /// speed against the beat-unit-aware rhythm grid, bass and Part window. Output
        /// is byte-identical in every beat-unit == 4 meter -- GetBeatSpan returns
        /// MusicalTimeSpan.Quarter there, so the substitution is a structural identity,
        /// not an empirical one (test-pinned). Pure and RNG-free.
        /// </summary>
        public static ITimeSpan BeatsToSpan(double beats, MusicalTimeSpan beatSpan)
            => beatSpan.Multiply(beats);

        /// <summary>A single resolved authored-melody note — the deterministic output of
        /// <see cref="ResolvePatternNotesCore"/>, ready to render via PatternBuilder.</summary>
        public readonly struct ResolvedMelodyNote
        {
            public readonly DryWetMidiNote Note;
            public readonly double WhenBeats;
            public readonly double DurBeats;
            public readonly int Velocity;
            /// <summary>MEL-ACCIDENTAL-1: the author moved it off the scale on purpose.</summary>
            public readonly bool Altered;

            public ResolvedMelodyNote(DryWetMidiNote note, double whenBeats, double durBeats, int velocity,
                bool altered = false)
            {
                Altered = altered;
                Note = note;
                WhenBeats = whenBeats;
                DurBeats = durBeats;
                Velocity = velocity;
            }
        }

        private MidiFile ComposeFromPattern(
            MIDIInstrumentSO instrument,
            int bpm,
            SongConfig.PartConfig part,
            SongConfig.PartConfig.TrackConfig trackCfg,
            MelodyPatternData pattern,
            int channel,
            MidiGenerator.GenContext ctx)
        {
            var tempoMap = TempoMap.Create(Tempo.FromBeatsPerMinute(bpm));
            var pb = new PatternBuilder().MoveToStart();

            // Part meter (same source the procedural path uses).
            var tsInfo = GetTimeSignatureDetails(part.TimeSignature, bpm);
            int beatsPerBar = tsInfo.BeatsPerMeasure;
            // MEL-BEATUNIT-1: one Part beat as a musical span (4/4 -> Quarter,
            // 6/8 -> Eighth). Meter authority per SSoT_CONTRACTS.md section 5.
            var beatSpan = GetBeatSpan(part.TimeSignature);

            // Meter-mismatch handling (D-MEL5.1 = A): the loop tiles by raw beats and warns;
            // note-to-barline alignment is only guaranteed when the authored bar length
            // matches the Part meter. Full bar-time renormalization of a mismatched melody
            // pattern is post-MVP (melody timing is continuous beats, unlike the rhythm step
            // grid that NormalizeGridPatternForPartIfNeeded remaps).
            if (_settings?.logGenerator == true && pattern.beatsPerMeasure != beatsPerBar)
                Debug.LogWarning($"[MelodyTrackComposer] Authored pattern beats/measure " +
                    $"({pattern.beatsPerMeasure}) != Part meter ({beatsPerBar}); tiling by beats.");

            // Deterministic note resolution. Extracted to the RNG-free seam
            // ResolvePatternNotesCore (degree -> pitch against the Part tonality/root from the
            // instrument's mid register per ChooseMelodicRegister's convention, octaveOffset
            // clamped to range; authored loop tiled to the Part with final-loop onset
            // truncation; duration floored; velocity clamped) so it can be unit-tested without
            // Unity fixtures. The output here is byte-identical to the prior inline loop.
            var resolved = ResolvePatternNotesCore(
                pattern.SnapshotOrdered(),
                part.Tonality, part.RootNote,
                instrument.octaveMin, instrument.octaveMax,
                (double)pattern.TotalBeats, part.Measures, beatsPerBar,
                MinNoteBeats);

            // MGP-TONALITY-1 Task 2 (log-only): tripwire audit. Authored
            // notes without an accidental are diatonic by construction; a red hit here means a
            // tonality/root plumbing fault, not an authoring one. No chord
            // context on this path (chordPcs: null).
            var auditScaleNames = GetNotesFromScale(
                    GetScaleFromTonality(part.Tonality, part.RootNote),
                    part.RootNote, 4, 7)
                .Select(n => n.NoteName).ToArray();

            var capturedMelody = new List<MidiGenerator.GuideNote>(resolved.Count);
            foreach (var rn in resolved)
            {
                if (!rn.Altered) Diagnostics.TonalityAudit.Check(
                    "Melody", rn.Note, auditScaleNames, null,
                    rn.WhenBeats, beatsPerBar,
                    part.Tonality, part.RootNote,
                    "authored-pattern", pattern.name,
                    _settings == null || _settings.tonalityAuditShowInfo);

                var startTs = BeatsToSpan(rn.WhenBeats, beatSpan);
                var durTs = BeatsToSpan(rn.DurBeats, beatSpan);

                pb.MoveToTime(startTs);
                pb.Note(rn.Note, durTs, (SevenBitNumber)rn.Velocity);

                // Cache as a guide note so a HarmonyTrackComposer can follow the lead (D-MEL4.4).
                capturedMelody.Add(new MidiGenerator.GuideNote
                {
                    startBeats = rn.WhenBeats,
                    durBeats = rn.DurBeats,
                    note = rn.Note
                });
            }

            // --- finalize MIDI (same as the procedural path) ---
            var file = pb.Build().ToFile(tempoMap);
            StampBankAndPatch(file, instrument, channel);
            ForceAllChannel(file, channel);

            if (_settings?.logGenerator == true)
            {
                var (tracks, notes, lastTick) = Inspect(file);
                Debug.Log($"[MelodyTrackComposer] (pattern) " +
                    $"tracks={tracks} notes={notes} lastTick={lastTick} from '{pattern.name}'.");
            }

            // cache guide notes for other systems (same per-part/per-musician cache)
            if (ctx != null && ctx.SetMelodyForPartMusician != null)
            {
                var musicianId = trackCfg?.MusicianId;
                ctx.SetMelodyForPartMusician(part, musicianId, capturedMelody);
            }

            return file;
        }

        /// <summary>
        /// Deterministic, Unity-free core of <see cref="ComposeFromPattern"/>: resolves an
        /// ordered authored-melody note list into the concrete (note, beat, duration,
        /// velocity) sequence the render loop emits. RNG-free — same inputs ⇒ same sequence.
        /// Mirrors the internal-seam testability idiom of
        /// <c>ChordTrackComposer.TryDirectionalFirstChordCore</c>.
        /// </summary>
        /// <param name="ordered">Notes in render order (e.g. <see cref="MelodyPatternData.SnapshotOrdered"/>).</param>
        /// <param name="tonality">Active Part tonality.</param>
        /// <param name="rootNote">Active Part root.</param>
        /// <param name="instrumentOctaveMin">Instrument octaveMin (the register band is octaveMin-1 .. octaveMax-1).</param>
        /// <param name="instrumentOctaveMax">Instrument octaveMax.</param>
        /// <param name="patternTotalBeats">The authored pattern's TotalBeats (loop length).</param>
        /// <param name="partMeasures">The Part's measure count.</param>
        /// <param name="beatsPerBar">The Part meter's beats per bar.</param>
        /// <param name="minNoteBeats">Duration floor (see <see cref="MinNoteBeats"/>).</param>
        public static List<ResolvedMelodyNote> ResolvePatternNotesCore(
            IReadOnlyList<MelodyPatternData.MelodyNoteEvent> ordered,
            Tonality tonality,
            NoteName rootNote,
            int instrumentOctaveMin,
            int instrumentOctaveMax,
            double patternTotalBeats,
            int partMeasures,
            int beatsPerBar,
            double minNoteBeats)
        {
            // Degree -> pitch resolves against the active Part tonality/root (D-MEL4.2).
            var scale = GetScaleFromTonality(tonality, rootNote);

            // Reference register = the instrument's mid octave (ChooseMelodicRegister
            // convention: octaveMin-1 .. octaveMax-1). octaveOffset is applied on top and
            // clamped to that range, so resolution can't produce an out-of-range note.
            int minOct = instrumentOctaveMin - 1;
            int maxOct = instrumentOctaveMax - 1;
            int refOct = Mathf.Clamp((minOct + maxOct) / 2, minOct, maxOct);

            // Loop the authored pattern to fill the Part; truncate the final partial loop.
            double loopBeats = Math.Max(1.0, patternTotalBeats);                       // Measures * beatsPerMeasure
            double partTotalBeats = Math.Max(1.0, (double)(Mathf.Max(1, partMeasures) * beatsPerBar));
            int repeats = Math.Max(1, (int)Math.Ceiling(partTotalBeats / loopBeats));

            var result = new List<ResolvedMelodyNote>((ordered?.Count ?? 0) * repeats);
            if (ordered == null) return result;

            for (int r = 0; r < repeats; r++)
            {
                double baseBeat = r * loopBeats;

                foreach (var ev in ordered)
                {
                    double whenBeats = baseBeat + ev.startBeat;
                    if (whenBeats >= partTotalBeats) continue;                        // past the Part end

                    int targetOct = Mathf.Clamp(refOct + ev.octaveOffset, minOct, maxOct);
                    if (!GetNoteFromScale(scale, ev.degree, rootNote, targetOct, out var note)
                        || note == null)
                        continue;

                    // MEL-ACCIDENTAL-1: the author's flat or sharp, after the degree is resolved.
                    int accidental = Mathf.Clamp(ev.accidental, -1, 1);
                    if (accidental != 0)
                        note = DryWetMidiNote.Get((SevenBitNumber)Mathf.Clamp(note.NoteNumber + accidental, 0, 127));

                    double durBeats = Math.Max(minNoteBeats, (double)ev.durationBeats);
                    int velocity = Mathf.Clamp(ev.velocity, 1, 127);

                    result.Add(new ResolvedMelodyNote(note, whenBeats, durBeats, velocity, accidental != 0));
                }
            }

            return result;
        }

        /// <summary>
        /// Generates one note per beat using the active chord's tones.
        /// UNREACHABLE as of MEL-BEATUNIT-1: the only call site is commented out in
        /// Compose. Kept and corrected in lockstep with the live paths so it cannot
        /// reintroduce the beat-unit desync if it is ever re-enabled; whether to delete
        /// it is a separate, undecided question.
        /// - Repeats the progression to fill the part.
        /// - Picks a chord tone per beat (root, third, fifth cycling).
        /// </summary>
        private MidiFile ComposePerBeatMelody(
            MIDIInstrumentSO instrument,
            int bpm,
            SongConfig.PartConfig part,
            ChordProgressionData prog,
            int channel,
            MidiGenerator.GenContext ctx,
            TonalityProfileSO profile)
        {
            var rng = ctx?.rng ?? new System.Random();

            var tsInfo = GetTimeSignatureDetails(part.TimeSignature, bpm);
            int beatsPerBar = tsInfo.BeatsPerMeasure;
            // MEL-BEATUNIT-1: one Part beat as a musical span (4/4 -> Quarter,
            // 6/8 -> Eighth). Meter authority per SSoT_CONTRACTS.md section 5.
            var beatSpan = GetBeatSpan(part.TimeSignature);

            int stepsPerBeat = Mathf.Max(1, prog.subdivisions);
            int stepsPerMeasure = beatsPerBar * stepsPerBeat;

            int patternMeasures = Mathf.Max(1, prog.Measures);
            int patternTotalSteps = patternMeasures * stepsPerMeasure;

            int partMeasures = Mathf.Max(1, part.Measures);
            int totalBeats = partMeasures * beatsPerBar;

            var pb = new PatternBuilder().MoveToStart();
            var tempoMap = TempoMap.Create(Tempo.FromBeatsPerMinute(bpm));

            // Scale degree roots for mapping event.degree -> concrete root note
            var scale = GetScaleFromTonality(part.Tonality, part.RootNote);
            var scaleNames =
                GetNotesFromScale(scale, part.RootNote, 4, 7).Select(n => n.NoteName).ToArray();

            // pre-sort events by startStep to speed up simple lookups
            var evts = (prog.events ??
                new List<ChordProgressionData.ChordEvent>()).OrderBy(e => e.startStep).ToList();
            if (evts.Count == 0) return new MidiFile(); // safety

            int toneCycle = 0;

            for (int b = 0; b < totalBeats; b++)
            {
                int stepInCycle = ((b * stepsPerBeat) % Mathf.Max(1, patternTotalSteps));

                var e = FindEventAtStep(evts, stepInCycle, patternTotalSteps);
                if (e == null) continue;

                // Get chord notes
                // MGP-TONALITY-1 D-TON10: accidental-aware, as in the
                // procedural path and in ChordTrackComposer.
                var degreeRoot = TransposeNoteName(
                    scaleNames[(int)e.degree], e.degreeAccidental);
                var chordPcs = GetChordNoteNames(degreeRoot, e.quality);

                // pick one tone in a simple cycle (root/3rd/5th[/7th])
                var pickIdx = toneCycle % chordPcs.Length;
                toneCycle++;

                // map to a playable octave range for the melodic instrument
                var note = ChooseMelodicRegister(chordPcs[pickIdx], instrument, rng);

                double whenBeats = b; // one note exactly on each beat
                var when = BeatsToSpan(whenBeats, beatSpan);
                var dur = beatSpan; // 1 beat (Part beat unit, MEL-BEATUNIT-1)

                pb.MoveToTime(when);
                // TODO: Randomize velocity within range
                pb.Note(note, dur, (SevenBitNumber)96);
            }

            var pattern = pb.Build();
            var file = pattern.ToFile(tempoMap);

            // match the other composers: set patch/bank & force channel
            StampBankAndPatch(file, instrument, channel);
            ForceAllChannel(file, channel);

            if (_settings?.logGenerator == true)
            {
                var (tracks, notes, last) = Inspect(file);
                Debug.Log($"[MelodyTrackComposer] tracks={tracks} notes={notes} lastTick={last}");
            }

            return file;
        }

        /// <summary>
        /// Finds the progression event active at a given absolute step within the repeating pattern.
        /// Chooses the last event whose startStep ≤ stepInCycle; falls back to first if none.
        /// </summary>
        private static ChordProgressionData.ChordEvent FindEventAtStep(
            List<ChordProgressionData.ChordEvent> orderedEvents, int stepInCycle, int patternTotalSteps)
        {
            ChordProgressionData.ChordEvent candidate = null;
            int best = int.MinValue;

            foreach (var ev in orderedEvents)
            {
                int s = Mathf.Clamp(ev.startStep, 0, Mathf.Max(0, patternTotalSteps - 1));
                if (s <= stepInCycle && s >= best) { candidate = ev; best = s; }
            }
            return candidate ?? orderedEvents.FirstOrDefault();
        }

        /// <summary>
        /// Picks a playable note for the melody from the instrument range,
        /// centered roughly in the instrument's mid register.
        /// </summary>
        private static DryWetMidiNote ChooseMelodicRegister(
            NoteName nn, MIDIInstrumentSO inst, System.Random rng)
        {
            int minOct = inst.octaveMin - 1;
            int maxOct = inst.octaveMax - 1;
            int mid = Mathf.Clamp((minOct + maxOct) / 2, minOct, maxOct);

            // small random wander around mid
            int oct = Mathf.Clamp(mid + (rng.Next(-1, 2)), minOct, maxOct);
            return DryWetMidiNote.Get(nn, oct);
        }

        /// <summary>Forces every ChannelEvent to a specific channel (0..15).</summary>
        private static void ForceAllChannel(MidiFile file, int channel)
        {
            foreach (var ev in file.GetTrackChunks().SelectMany(c => c.Events))
                if (ev is ChannelEvent ce) ce.Channel = (FourBitNumber)channel;
        }

        /// <summary>Stamps Bank Select + Program Change at the head of each track chunk.</summary>
        private static void StampBankAndPatch(MidiFile file, MIDIInstrumentSO inst, int channel)
        {
            if (!int.TryParse(inst.BankName?.Trim(), out var bank))
            {
                Debug.LogWarning($"[MelodyTrackComposer] Instrument bank is not numeric: '{inst.BankName}'");
                bank = 0;
            }

            foreach (var chunk in file.GetTrackChunks())
            {
                var msb = (SevenBitNumber)bank;
                var lsb = (SevenBitNumber)0;

                chunk.Events.Insert(0, new ControlChangeEvent((SevenBitNumber)0, msb)
                { Channel = (FourBitNumber)channel, DeltaTime = 0 });

                chunk.Events.Insert(1, new ControlChangeEvent((SevenBitNumber)32, lsb)
                { Channel = (FourBitNumber)channel, DeltaTime = 0 });

                chunk.Events.Insert(2, new ProgramChangeEvent((SevenBitNumber)inst.PatchIndex)
                { Channel = (FourBitNumber)channel, DeltaTime = 1 });
            }
        }

        /// <summary>Light inspection for logs.</summary>
        private static (int tracks, int notes, long lastTick) Inspect(MidiFile f)
        {
            if (f == null) return (0, 0, 0);
            var chunks = f.GetTrackChunks().ToList();
            var notes = f.GetNotes().Count();
            var last = chunks.SelectMany(c => c.GetTimedEvents())
                              .Select(te => te.Time).DefaultIfEmpty(0).Max();
            return (chunks.Count, notes, last);
        }

        private int ChooseVelocityForSlot(
            PhrasePlanner.PhraseSlot slot,
            Melanchall.DryWetMidi.MusicTheory.Note picked,
            TonalityProfileSO profile,
            System.Random rng,
            MelodicLeadingConfig leading)
        {
            // Use effectiveLeading if provided, otherwise fall back to constructor _cfg
            var cfg = leading != null ? leading : _cfg;

            // Basic first-pass:
            // - if accent: use accentVel range
            // - else if phrase end: phraseEndVel range
            // - else normalVel range

            int RandomBetween(int lo, int hi)
            {
                if (hi < lo) (lo, hi) = (hi, lo);
                return lo + rng.Next(hi - lo + 1);
            }

            if (slot.isAccent)
            {
                return RandomBetween(cfg.accentVelMin, cfg.accentVelMax);
            }

            if (slot.isPhraseEnd)
            {
                return RandomBetween(cfg.phraseEndVelMin, cfg.phraseEndVelMax);
            }

            return RandomBetween(cfg.normalVelMin, cfg.normalVelMax);
        }

        // Helpers
        private IMelodyStrategy ResolveStrategy(MelodyStrategyId id)
        {
            switch (id)
            {
                case MelodyStrategyId.NearestChordTone: return new NearestChordToneMelodyStrategy();
                case MelodyStrategyId.AscendingClimb: return new AscendingClimbMelodyStrategy();
                case MelodyStrategyId.ScaleFlow:
                default: return new ScaleFlowMelodyStrategy();
            }
        }

        static int WeightedPick(List<WeightedInt> list, System.Random rng, int fallback = 0)
        {
            if (list == null || list.Count == 0) return fallback;
            float sum = 0f; foreach (var w in list) sum += Mathf.Max(0f, w.weight);
            if (sum <= 0f) return list[0].value;
            float t = (float)rng.NextDouble() * sum;
            foreach (var w in list)
            {
                t -= Mathf.Max(0f, w.weight);
                if (t <= 0f) return w.value;
            }
            return list[^1].value;
        }

        static int PcToSemitone(NoteName pc) => (int)pc; // DryWetMIDI NoteName maps to 0..11

        static int AscendingSemis(int fromPc, int toPc)
        {
            int d = (toPc - fromPc);
            if (d < 0) d += 12;
            return d;
        }
        static int DescendingSemis(int fromPc, int toPc)
        {
            int d = (fromPc - toPc);
            if (d < 0) d += 12;
            return d;
        }

        // e.g., steps=2, dir=+1 means: go up two scale degrees from (startPc)
        static int ScaleStepsToSemitones(NoteName[] scaleNames,
                                         Dictionary<NoteName, int> degreeLookup,
                                         NoteName startPc,
                                         int steps,
                                         int dir)
        {
            if (!degreeLookup.TryGetValue(startPc, out var deg))
                return 0; // not expected if your candidate/anchor comes from scale

            int semis = 0;
            int fromPc = PcToSemitone(startPc);

            for (int i = 0; i < steps; i++)
            {
                int nextDeg = (deg + (dir > 0 ? 1 : -1) + 7) % 7;
                int toPc = PcToSemitone(scaleNames[nextDeg]);
                semis += (dir > 0) ? AscendingSemis(fromPc, toPc) : -DescendingSemis(fromPc, toPc);
                deg = nextDeg;
                fromPc = toPc;
            }
            return semis;
        }

        private DryWetMidiNote ApplyIntervalDirective(
            DryWetMidiNote candidate,
            InterPhraseIntervalDirective interval,
            MIDIInstrumentSO instrument,
            TonalityProfileSO profile,
            NoteName[] scaleNames,
            Dictionary<NoteName, int> degreeLookup,
            ref DryWetMidiNote anchor,
            ref bool anchorSet,
            ref DryWetMidiNote lastTarget,
            ref int cumSemisFromAnchor,
            ref int stepIndex,
            int chordIndex,
            System.Random rng)
        {
            if (candidate == null || interval == null || !interval.enabled)
                return candidate;

            // --------------------------------------------------------------------
            // 1. Establish anchor once (first time this part uses the interval)
            // --------------------------------------------------------------------
            if (!anchorSet)
            {
                int dirForAnchor = (interval.baseDirection != 0)
                    ? Math.Sign(interval.baseDirection)
                    : 1;

                switch (interval.anchorStart)
                {
                    case AnchorStartMode.Lowest:
                        anchor = DryWetMidiNote.Get(candidate.NoteName, instrument.octaveMin);
                        break;

                    case AnchorStartMode.Highest:
                        anchor = DryWetMidiNote.Get(candidate.NoteName, instrument.octaveMax);
                        break;

                    case AnchorStartMode.Mid:
                        int mid = (instrument.octaveMin + instrument.octaveMax) / 2;
                        anchor = DryWetMidiNote.Get(candidate.NoteName, mid);
                        break;

                    case AnchorStartMode.Random:
                        {
                            int low = instrument.octaveMin;
                            int high = instrument.octaveMax + 1; // upper bound exclusive
                            int rndOct = (rng != null)
                                ? rng.Next(low, high)
                                : UnityEngine.Random.Range(low, high);
                            anchor = DryWetMidiNote.Get(candidate.NoteName, rndOct);
                            break;
                        }

                    case AnchorStartMode.AutoFromDirection:
                    default:
                        // Old behavior: snap to edge depending on direction
                        anchor = MelodyStrategyCommon.SnapToEdgeOctave(
                            candidate, instrument, dirForAnchor);
                        break;
                }

                anchorSet = true;
                lastTarget = anchor;
                cumSemisFromAnchor = 0;

                // 1.b) Optionally do NOT apply interval on the very first emitted note
                // If we just initialized anchor and lastTarget == anchor, we are about to emit
                // the first note for this interval pattern. Respect authoring choice.
                if (!interval.applyOnFirstNote && lastTarget == anchor)
                {
                    DryWetMidiNote first;
                    if (interval.firstNoteUsesAnchor)
                    {
                        // output exactly the anchor as first note
                        first = anchor;
                    }
                    else
                    {
                        // output the candidate untouched as first note
                        first = candidate;
                    }

                    lastTarget = first;

                    if (_settings?.logGenerator == true)
                    {
                        Debug.Log($"<color=green>[MelodyTrackComposer] First note without interval | " +
                                  $"anchor={anchor} cand={candidate} -> out={first}</color>");
                    }

                    return first;
                }

                if (_settings?.logGenerator == true)
                {
                    Debug.Log($"<color=green>[MelodyTrackComposer] Interval anchor set → {anchor} " +
                              $"(mode={interval.anchorStart})</color>");
                }
            }

            // 2) Direction for this step (respect base dir; alternate on every APPLIED step)
            int dir = Math.Sign(interval.baseDirection == 0 ? 1 : interval.baseDirection);
            if (interval.alternateDirection && (stepIndex % 2 == 1)) dir = -dir;

            // --------------------------------------------------------------------
            // 3. Decide base note for this step (Anchor vs Previous)
            // --------------------------------------------------------------------
            var baseNote = (interval.relativeMode == RelativeMode.Anchor)
                ? anchor
                : (lastTarget ?? anchor);

            int stepSemis = 0;
            int chosenSteps = 0;

            switch (interval.mode)
            {
                case IntervalMode.FixedSemitones:
                    stepSemis = interval.semitonesPerPhrase * dir;
                    break;

                case IntervalMode.PerDirectionSemitones:
                    {
                        int semis = (dir > 0)
                            ? WeightedPick(interval.upSemitones, rng, 12)
                            : WeightedPick(interval.downSemitones, rng, 12);
                        stepSemis = semis * dir;
                        break;
                    }

                case IntervalMode.PerDirectionScaleSteps:
                    {
                        int steps = (dir > 0)
                            ? WeightedPick(interval.upScaleSteps, rng, 1)
                            : WeightedPick(interval.downScaleSteps, rng, 1);

                        // Use pitch-class of base note as starting degree
                        chosenSteps = steps;
                        var startPc = baseNote.NoteName;
                        int semis = ScaleStepsToSemitones(
                            scaleNames, degreeLookup, startPc, steps, dir);
                        stepSemis = semis; // sign already applied by helper
                        break;
                    }
            }

            // --------------------------------------------------------------------
            // 4. Apply interval using TransposePreservingPitchClass
            // --------------------------------------------------------------------
            /*
            DryWetMidiNote target;

            if (interval.lockPitchClassToAnchor)
            {
                // Keep anchor pitch-class, accumulate semis from anchor
                cumSemisFromAnchor += stepSemis;
                target = MelodyStrategyCommon.TransposePreservingPitchClass(
                    anchor, cumSemisFromAnchor, instrument);
            }
            else
            {
                // Keep candidate pitch-class, but use register defined by baseNote + stepSemis
                var regNote = MelodyStrategyCommon.TransposePreservingPitchClass(
                    baseNote, stepSemis, instrument);
                if (regNote != null)
                    target = DryWetMidiNote.Get(candidate.NoteName, regNote.Octave);
                else
                    target = null;
            }*/
            // 4) Apply interval using TransposePreservingPitchClass to compute the REGISTER
            var regNote = MelodyStrategyCommon.TransposePreservingPitchClass(
                              baseNote, stepSemis, instrument);

            // Choose pitch-class according to the authoring switch
            NoteName finalPc;
            switch (interval.pitchClassSource)
            {
                case PitchClassSource.Anchor:
                    finalPc = anchor.NoteName;
                    break;
                case PitchClassSource.ComputedRegister:
                    finalPc = regNote.NoteName;
                    break;
                case PitchClassSource.Candidate:
                default:
                    finalPc = candidate.NoteName;
                    break;
            }

            // Build final target at the computed register
            DryWetMidiNote target = (regNote != null)
                ? DryWetMidiNote.Get(finalPc, regNote.Octave)
                : null;

            // Clamp to instrument range if requested
            if (target != null && interval.clampToRange)
            {
                int clamped = Mathf.Clamp(target.Octave, instrument.octaveMin, instrument.octaveMax);
                target = DryWetMidiNote.Get(target.NoteName, clamped);
            }

            lastTarget = target ?? candidate;

            if (_settings?.logGenerator == true)
            {
                Debug.Log(
                    $"<color=green>[MelodyTrackComposer] Interval step | chordIdx={chordIndex} " +
                    $"mode={interval.mode} rel={interval.relativeMode} " +
                    $"dir={(dir > 0 ? "Up" : "Down")} " +
                    (interval.mode == IntervalMode.PerDirectionScaleSteps ? $"steps={chosenSteps} " : "") +
                    $"stepSemis={stepSemis} anchor={anchor} base={baseNote} " +
                    $"cand={candidate} -> target={target}</color>");
            }

            // count only actual applications (not the first-note shortcut)
            stepIndex++;

            return target ?? candidate;
        }


    }
}