using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Composing;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Interaction;
using Melanchall.DryWetMidi.MusicTheory;
using Melanchall.DryWetMidi.Standards;
using MidiGenPlay.Composition;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static MidiGenPlay.Composition.BasslineCardConfigSO;
using static MidiGenPlay.MusicTheory.MusicTheory;
using NoteTheory = Melanchall.DryWetMidi.MusicTheory.Note;

namespace MidiGenPlay.Composition
{
    /// Minimal bass composer: an articulated monophonic line, one selected note
    /// per chord event. Mode: root-only (default) or random chord tone
    /// (constructor flag).
    ///
    /// CA-F2 (D-PRIO=A Feature 2): consumes the shared Tier-1 articulation
    /// engine (IChordArticulator, SD-F2-1=A) with a 1-note voicing per event.
    /// Block / no BasslineCardConfigSO is bit-identical to the legacy
    /// MoveToTime+Note pair (test-pinned). The note-selection loop — including
    /// its per-event ctx.rng draw sequence — is deliberately unchanged; only the
    /// emission pair was replaced. See runtime/SSoT_Composer_Bass_Track.md.
    /// CA-V1: the bass now owns the Random roll too (D6 lifted) and carries the
    /// seeded velocity jitter. Both run on seed-derived substreams; ctx.rng and
    /// the note-selection draw order are untouched.
    /// MGP-ALWTTT-BASS-POCKET-1: opt-in SlapPocket coupling to the Rhythm
    /// track's published onsets (kick→slap on the selected note, snare→pop one
    /// octave up, drum-step velocity, short gate). Per-event SUBSTITUTION of
    /// the figure when onsets exist in the window; decoupled fallback
    /// otherwise. The emission body is restructured into a per-event segment
    /// list consumed by ONE unconditional Emit call site (the SD-F2-1
    /// anti-divergence discipline, now over segments). ZERO new ctx.rng draws:
    /// the pocket branch runs after both §2 selection draws and reads no rng;
    /// the CA-V1 roller keeps rolling per event whether or not its result is
    /// used, so source availability can never shift the roll stream — which is
    /// what makes pocket-on-without-source byte-identical to pocket-off.
    /// MGP-ALWTTT-BASS-POCKET-2: card-level pocket shaping. D-PKT-VEL2=B —
    /// additive pocketSlapBoost/pocketPopBoost over the drum-step velocity,
    /// pre-clamp 1..127, default 0 (byte-identical). D-PKT-LANES2=C —
    /// optional custom slap/pop lane lists replacing the v1 families
    /// (pocketCustomLanes off = v1 families exactly; empty list = class
    /// disabled; a lane in both lists is pop). All shaping lives inside
    /// BuildPocketPlan — the degrade path and the rng discipline are
    /// untouched by construction.
    /// MGP-ALWTTT-BASS-SLAPFIG-1 (D-SFIG-SURF=A): pocketMode=SelfPocket — an
    /// AUTONOMOUS slap/pop figure over the shared progression. The card's own
    /// cycled Slap/Pop/Rest pattern (meter-anchored grid) is the hit source;
    /// planning is a pure function (BuildSelfPocketPlan: zero rng, zero
    /// cross-track reads — never wakes the ALWTTT boundary §8.4 hash duty).
    /// Rendering reuses the ENTIRE SlapPocket pipeline downstream of the plan:
    /// PocketHit segments, pop +12 with the D-REG-2=B ceiling fold, the
    /// D-PKT-GATE=A gate, per-hit jitter refold. Velocity base is the chord
    /// EVENT's authored velocity (vs the drum step's in SlapPocket) with the
    /// same additive boosts. Off and SlapPocket are byte-identical to
    /// pre-SLAPFIG output by construction (entry-branch only).
    /// MGP-ALWTTT-BASS-SLAPFIG-2 (D-SF2-VOCAB=C / D-SF2-PITCH=A / D-SF2-VEL=B
    /// / D-SF2-GATE=B / D-SF2-SWING=A): the SelfPocket articulation vocabulary.
    /// SelfPocketStep gains Ghost / GhostPop / HammerOn / PullOff (append-only;
    /// v1-only patterns render byte-identical). The plan stays PITCH-FREE:
    /// PocketHit carries an articulation CLASS, and every class's pitch is a
    /// pure call-site law — Slap/Ghost on the selected note, Pop/GhostPop
    /// through ResolvePopNote, HammerOn/PullOff at selected + card-declared
    /// semitone offset through ResolveOffsetNote (ceiling/floor folded).
    /// Velocity (D-SF2-VEL=B): Slap/Pop keep the v1 additive-boost law
    /// verbatim; new classes are a fixed multiplicative FACTOR of the event
    /// velocity (no boosts) so dynamics separate by proportion instead of
    /// flattening against the 127 clamp. Gate (D-SF2-GATE=B): ghost classes
    /// get a card-authored click-length ceiling; everything else keeps
    /// PocketMaxGateBeats. Swing (D-SF2-SWING=A): doctrine pinned — if it ever
    /// exists it is a CARD field, never read from the drummer — implementation
    /// deferred. Zero new ctx.rng draws; the planner stays pure; SlapPocket
    /// and Off are byte-identical to pre-SLAPFIG-2 output by construction.
    /// B3 BASS-REG-1 (D-REG-1=C / D-REG-2=B / D-REG-3=B / D-REG-4=B): the bass
    /// now honours MIDIInstrumentSO.octaveMax. The §2 band narrows to TWO
    /// octaves (authored octaveMin..octaveMin+1; the -1 in code is the
    /// authored→DryWetMidi octave conversion, same as chord/melody) and is
    /// ceiling-capped; a walk voicing whose top exceeds the ceiling folds down
    /// a WHOLE octave (shape, intervals and strict ascent preserved); a pop
    /// folds back onto the selected note when +12 does not fit (pop IDENTITY —
    /// class, boost, pop-wins, gate — untouched). The §2 draw count/order and
    /// every substream are intact; only the octave draw's RANGE and the
    /// emitted pitches change. Declared render-affecting batch.
    /// B3 WALK-2 (D-W2-VOCAB=B / D-W2-LAST=A / D-W2-HOME=A / D-W2-SURF=A /
    /// D-W2-RNG=B / D-W2-POCKET=A): opt-in improvised walking bass,
    /// arpeggioToneMode = ImprovisedWalk. The composer plans PITCHES only
    /// (BuildWalkLine: event-root anchor, chord-tone middles chosen near the
    /// previous note, a chromatic/whole-step approach into the NEXT event's
    /// root, wrapping to the first event); rhythm and dynamics come from the
    /// engine's own arpeggio plan (PlanHits, called composer-side with the
    /// event jitter), re-emitted as one 1-note Block segment per hit through
    /// the SAME single unconditional Emit — Block's plan is a velocity
    /// passthrough, so accents and jitter are exactly the arpeggio's.
    /// Variation is a PURE MIX of (walk substream seed, eventIndex, hitIndex)
    /// — the VelocityJitter idiom — so no stream exists that a toggle could
    /// shift. ZERO ctx.rng draws; pocketed events still bypass the walk
    /// (§3.7 verbatim); every planned note folds -12 while above the
    /// D-REG-1=C ceiling (per-note adaptation of D-REG-3=B).
    /// MGP-ALWTTT-BASS-BEND-1 (D-BEND-GEST=A / D-BEND-EMIT=B / D-BEND-DEG=A
    /// / D-BEND-ANCHOR=A / D-BEND-RESET=A / D-BEND-RANGE=A): TRUE legato for
    /// HammerOn/PullOff. A legato hit no longer strikes a note: the nearest
    /// preceding note-emitting hit becomes its CARRIER (BuildLegatoCarrierMap,
    /// a pure coalescing pass -- the PLAN is untouched byte-for-byte), the
    /// carrier's gate extends through its legato tail
    /// (ResolveLegatoGroupEndBeats, the declared gate-law change), and each
    /// tail hit becomes a STEP pitch bend gesture at its tick -- interval in
    /// SCALE DEGREES resolved from the pitch the chain has reached
    /// (ResolveLegatoDeltaSemitones; card fields hammerOffsetDegrees /
    /// pullOffsetDegrees, default +1/-1), cumulative detune for chains,
    /// reset at the carrier's note-off. Gestures are applied as POST-BUILD
    /// surgery via PitchBendWriter (ticks converted with the same
    /// beatSpan/tempoMap the notes use), before ForceAllChannel /
    /// StampBankAndPatch. An ORPHAN legato hit (opening its event window)
    /// degrades to an attacked note at the degree-resolved interval (warn
    /// once per Compose). Plans without legato classes take a carrier map of
    /// all -1 and an empty gesture list: the emission loop is line-for-line
    /// SLAPFIG-2 and the writer never runs -- structural byte-identity,
    /// pinned by the Ghost-vocabulary render canary. ZERO new ctx.rng draws.
    /// MGP-ALWTTT-BASS-PHRASE-1 (D-PH-SURF=D / D-PH-LEN=A / D-PH-ANCHOR=A
    /// / D-PH-FILL=C / D-PH-SCOPE=A / D-PH-BYTE=A / D-PH-SEAM=A /
    /// D-PH-INDEX=A / SD-PH-1..3=A): phrase-aware SelfPocket. The card gains
    /// an authored phrase length and a bar-substitution table (slot ->
    /// pattern variants); bar = floor(part beat / beatsPerBar) — METER
    /// absolute — slot = bar % phraseLength, phraseIndex = bar /
    /// phraseLength. A substituted slot plays one of its variants
    /// (SeededMix: pure integer mix of (phrase seed, phraseIndex, slot),
    /// the WalkMix01 idiom with its own duplicated constants; RoundRobin:
    /// phraseIndex % count); with the phrase ACTIVE every pattern — body
    /// included — indexes from its bar start (D-PH-INDEX=A). The extended
    /// BuildSelfPocketPlan overload carries it all as ARGUMENTS (still a
    /// pure static function: zero rng, zero cross-track reads — the §8.4
    /// autonomy pin holds); the legacy 8-arg signature delegates with a
    /// null table and is line-for-line the SLAPFIG-2b planner. The single
    /// OFF gate is the table being empty (D-PH-BYTE=A) — phrase length and
    /// the selection toggle are inert without it, so pre-PHRASE cards and
    /// SlapPocket/Off render byte-identical by construction. Table-defect
    /// degradation is LOCAL (SD-PH-1=A: duplicate slot -> last wins;
    /// out-of-range / empty variants -> inert), warned once per Compose.
    /// The phrase seed derives via SongOrchestrator.StableHash32
    /// ("|selfphrase") composer-side — a recorded deviation from the
    /// Resolve*-in-orchestrator convention to hold this batch's touched
    /// files to the verified-fresh pair; relocation is a no-render-change
    /// refactor candidate. ZERO new ctx.rng draws.
    public sealed class BassTrackComposer : ITrackComposer
    {
        private readonly MidiGenPlayConfig _settings;
        private readonly bool _randomChordTone;

        // CA-F2: shared Tier-1 articulation seam (the SAME engine the
        // ChordTrackComposer uses, D-PRIO=A). Stateless and RNG-free by
        // contract — it never consumes ctx.rng, so the bass's own per-event
        // draw sequence below is unaffected — hence a single shared instance.
        private static readonly IChordArticulator _articulator = new ChordArticulator();

        public BassTrackComposer(MidiGenPlayConfig settings, bool randomChordTone = false)
        {
            _settings = settings;
            _randomChordTone = randomChordTone;
        }

        public MidiFile Compose(
            SongConfig.PartConfig part,
            SongConfig.PartConfig.TrackConfig cfg,
            int bpm,
            int channel,
            MidiGenerator.GenContext ctx)
        {
            var inst = (MIDIInstrumentSO)cfg.Instrument;

            // MGP-ALWTTT-DBG-3 (Ask C): a patternOverride targeting Bassline is
            // warn + ignore in v1. The bass owns no pattern channel — it renders
            // the per-part SHARED progression — so honoring an override here
            // would create a second mutation path into shared state. Override
            // the Backing track instead (its override IS shared, by design).
            if (ctx?.patternOverride != null)
            {
                Debug.LogWarning(
                    $"[BassTrackComposer] patternOverride targeting Bassline is not " +
                    $"supported in v1 (got '{ctx.patternOverride.name}'). The bass " +
                    $"renders the shared progression; override the Backing track " +
                    $"instead. Ignoring.");
            }

            // MGP-ALWTTT-DBG-1 (Ask A): source-tracked resolution — same
            // precedence as before (shared cache, else TrackParameters).
            var sharedProg = ctx?.GetProgressionForPart?.Invoke(part);
            var prog = sharedProg ?? (cfg.Parameters?.Pattern as ChordProgressionData);

            if (prog == null || prog.events == null || prog.events.Count == 0)
            {
                // Ask A: nothing rendered.
                ctx?.ReportResolved?.Invoke(new ResolvedTrackChoice
                {
                    source = ResolvedSource.None,
                    usesSharedProgression = false,
                });
                return new MidiFile();
            }

            // Ask A: the corrected bass payload — flag + shared progression
            // identity (roman formatted exactly like the backing readback).
            var resolvedChoice = new ResolvedTrackChoice
            {
                source = sharedProg != null
                    ? ResolvedSource.SharedProgression
                    : ResolvedSource.TrackParameters,
                usesSharedProgression = sharedProg != null,
                sourceAssetName = prog.name,
                progressionRoman = ChordTrackComposer.RomanSequence(prog),
            };
            ctx?.ReportResolved?.Invoke(resolvedChoice);

            // CA-F2 (SD-F2-4=A / SD-F2-5=A / D-EXP1=A): persistent card-level
            // articulation selection, resolved once at entry from the track's
            // Style slot. No card (or a non-bass bundle) => Block, independent
            // of the backing card. No snapshot-and-clear: the §6/§7 transient
            // lifecycle does not apply.
            // MGP-BASS-PALETTE-1 (D-BASS-PALETTE=A): a card with a palette
            // plays ONE variant, resolved here before anything reads the card.
            // Level -1 = every level = one draw per song (D-BASS-DRAW). No
            // palette => the card itself, byte-identical.
            var bassStyle = cfg?.Parameters?.Style as BasslineCardConfigSO;
            int trackSeed = ctx != null ? ctx.trackSeed : 0;
            if (bassStyle?.variants != null && bassStyle.variants.Count > 0)
            {
                bassStyle = ResolveBassVariant(bassStyle, -1,
                    ctx != null ? ctx.songSeed : 0, trackSeed,
                    out var paletteVariant, out bool palettePerSong);
                if (paletteVariant != null)
                {
                    resolvedChoice.paletteVariant = string.IsNullOrEmpty(paletteVariant.label)
                        ? paletteVariant.config.name : paletteVariant.label;
                    resolvedChoice.paletteLevel = (int)paletteVariant.level;
                    resolvedChoice.palettePerSong = palettePerSong;
                }
            }
            var (chordExpression, arpeggioRate) = bassStyle != null
                ? (bassStyle.chordExpression, bassStyle.arpeggioRate)
                : (ChordExpressionType.Block, ArpeggioRate.Eighth);   // = ResolveArticulation(cfg)

            // CA-V1 (D-V1-BASS=B): the ARTIC-1 D6 limitation is LIFTED — the bass
            // now rolls its own figures/rates instead of degrading Random to
            // Block. Its substreams derive from the BASS trackSeed, which already
            // folds in role + musicianId (ResolveTrackSeed*), so backing and bass
            // on the same part never share a roll sequence.
            //
            // Critical: none of this touches ctx.rng. The note-selection loop
            // below keeps its exact per-event draw count and order (1 draw root
            // mode, 2 chord-tone mode) — the determinism surface of section 2 of
            // the Bass SSoT.
            var toneMode = bassStyle != null
                ? bassStyle.arpeggioToneMode : BassArpeggioToneMode.RepeatedNote;

            RandomArticulationRoller articRoller = null;
            // MGP-ARTIC-SCHED-3 (D-SCHED-BASS=B): the bass reads the same
            // bar-plan schedule as the backing (PerEvent default = the CA-V1
            // roller, byte-identical); the Random sentinel resolves here.
            var bassCardSchedule = bassStyle != null ? bassStyle.articulationSchedule
                                                     : ArticulationSchedule.PerEvent;
            var bassSchedule = ChordTrackComposer.ResolveSchedule(bassCardSchedule, trackSeed);
            if (chordExpression == ChordExpressionType.Random ||
                arpeggioRate == ArpeggioRate.Random)
            {
                articRoller = new RandomArticulationRoller(
                    new System.Random(SongOrchestrator.ResolveArticulationSeed(trackSeed)),
                    bassStyle != null ? bassStyle.randomRerollChance : 1f,
                    bassStyle != null ? bassStyle.randomFigureWeights : null,
                    new System.Random(SongOrchestrator.ResolveArticulationRateSeed(trackSeed)),
                    bassSchedule,
                    bassStyle != null ? bassStyle.articulationPhraseBars : 4,
                    bassStyle != null ? bassStyle.articulationAlternateEvery : 1);
            }

            var velocityJitter = new VelocityJitter(
                bassStyle != null ? bassStyle.velocityJitter : 0,
                SongOrchestrator.ResolveVelocityJitterSeed(trackSeed));

            // MGP-ALWTTT-BASS-POCKET-1 (D-PKT-EXPR=A): resolve the pocket
            // source ONCE at entry. `pocketOnsets != null` is the sole gate
            // the per-event branch consults; when it stays null the loop body
            // is draw-for-draw AND value-for-value the decoupled path — the
            // degrade contract (warn max, never error, never silence) and the
            // pocket-on-without-source ≡ pocket-off byte-identity both hang on
            // this. Fetching draws no rng.
            // MGP-ALWTTT-BASS-POCKET-2: card-level pocket shaping, resolved
            // once at entry. Defaults (0 / 0 / custom-lanes off => null lists)
            // make BuildPocketPlan byte-identical to POCKET-1; when custom
            // lanes are ON, a missing list is defensively treated as empty
            // (= class disabled), never as "fall back to the family".
            int pocketSlapBoost = 0, pocketPopBoost = 0;
            IReadOnlyList<GeneralMidiPercussion> pocketSlapLanes = null;
            IReadOnlyList<GeneralMidiPercussion> pocketPopLanes = null;

            // MGP-ALWTTT-BASS-SLAPFIG-1 (D-SFIG-SURF=A): SelfPocket source —
            // resolved once at entry, exactly the SlapPocket discipline. The
            // plan is a pure function of card + meter + progression event:
            // ZERO rng draws, ZERO cross-track reads (this mode never calls
            // GetRhythmOnsetsForPart, so it cannot wake the ALWTTT boundary
            // §8.4 consumer-side hash duty — the explicit design win of the
            // ask). SlapPocket and SelfPocket are mutually exclusive by the
            // enum; the per-event branch keys on which source field is
            // non-null, so Off keeps both null and the loop body stays
            // draw-for-draw AND value-for-value the decoupled path.
            IReadOnlyList<SelfPocketStep> selfPocketPattern = null;
            var selfPocketSubdivision = SelfPocketSubdivision.Beat;

            // SLAPFIG-2 (D-SF2-PITCH=A): card-declared semitone offsets for
            // the HammerOn/PullOff pitch law. Read only when SelfPocket is
            // requested; consumed only by hits of those classes.
            // BEND-1 (D-BEND-DEG=A) re-laws these: the offsets are now
            // SCALE DEGREES (default +1/-1 -- the scale neighbour; the Part
            // tonality decides each step's semitone size).
            int hammerOffsetDegrees = 1;
            int pullOffsetDegrees = -1;

            // SLAPFIG-2b: per-class velocity factors and ghost gate ceiling,
            // authored on the card. Defaults to the shipped tuning when no
            // card is present.
            var selfPocketTuning = SelfPocketTuning.Default;

            List<MidiGenerator.RhythmOnset> pocketOnsets = null;
            var pocketMode = bassStyle != null
                ? bassStyle.pocketMode : PocketCouplingMode.Off;
            bool pocketRequested = pocketMode == PocketCouplingMode.SlapPocket;
            bool selfPocketRequested = pocketMode == PocketCouplingMode.SelfPocket;
            if (selfPocketRequested)
            {
                pocketSlapBoost = bassStyle.pocketSlapBoost;
                pocketPopBoost = bassStyle.pocketPopBoost;
                selfPocketSubdivision = bassStyle.selfPocketSubdivision;
                hammerOffsetDegrees = bassStyle.hammerOffsetDegrees;
                pullOffsetDegrees = bassStyle.pullOffsetDegrees;
                selfPocketTuning = SelfPocketTuning.FromCard(bassStyle);

                var pat = bassStyle.selfPocketPattern;
                bool hasHit = false;
                if (pat != null)
                {
                    for (int k = 0; k < pat.Count; k++)
                    {
                        if (pat[k] != SelfPocketStep.Rest) { hasHit = true; break; }
                    }
                }

                if (hasHit)
                {
                    selfPocketPattern = pat;
                }
                else
                {
                    Debug.LogWarning(
                        $"[BassTrackComposer] pocketMode=SelfPocket but " +
                        $"selfPocketPattern is empty or all-Rest on card " +
                        $"'{bassStyle.name}'. Rendering the decoupled figure.");
                }
            }

            // MGP-ALWTTT-BASS-PHRASE-1: phrase surface, resolved once at
            // entry. The SINGLE gate is the substitution table (D-PH-BYTE=A):
            // null/empty table => every local below stays at its inert
            // default and the planner call degenerates to the SLAPFIG-2b
            // path, byte-identical by construction. Table validation is the
            // pure seam ResolvePhraseSubstitutions (SD-PH-1=A: local
            // degradation, last-wins duplicates, inert out-of-range); its
            // warnings are batched into ONE LogWarning per Compose. The
            // phrase seed is a dedicated derived substream key consumed only
            // by the pure variant mix — never a stream, never ctx.rng.
            IReadOnlyDictionary<int, IReadOnlyList<IReadOnlyList<SelfPocketStep>>>
                phraseSubstitutions = null;
            int phraseLengthBars = 0;
            var phraseVariantSelection =
                BasslineCardConfigSO.SelfPocketVariantSelection.SeededMix;
            int phraseSeed = 0;
            if (selfPocketPattern != null &&
                bassStyle.selfPocketBarSubstitutions != null &&
                bassStyle.selfPocketBarSubstitutions.Count > 0)
            {
                var phraseWarnings = new List<string>();
                phraseSubstitutions = ResolvePhraseSubstitutions(
                    bassStyle.selfPocketBarSubstitutions,
                    bassStyle.selfPocketPhraseLengthBars,
                    phraseWarnings);
                if (phraseWarnings.Count > 0)
                {
                    Debug.LogWarning(
                        $"[BassTrackComposer] PHRASE-1 on card " +
                        $"'{bassStyle.name}': " +
                        string.Join(" ", phraseWarnings));
                }
                if (phraseSubstitutions != null)
                {
                    phraseLengthBars = bassStyle.selfPocketPhraseLengthBars;
                    phraseVariantSelection = bassStyle.selfPocketVariantSelection;
                    phraseSeed = ResolvePhraseSeed(trackSeed);
                }
            }
            if (pocketRequested)
            {
                pocketSlapBoost = bassStyle.pocketSlapBoost;
                pocketPopBoost = bassStyle.pocketPopBoost;
                if (bassStyle.pocketCustomLanes)
                {
                    pocketSlapLanes = (IReadOnlyList<GeneralMidiPercussion>)
                        bassStyle.pocketSlapLanes
                        ?? System.Array.Empty<GeneralMidiPercussion>();
                    pocketPopLanes = (IReadOnlyList<GeneralMidiPercussion>)
                        bassStyle.pocketPopLanes
                        ?? System.Array.Empty<GeneralMidiPercussion>();
                }

                pocketOnsets = ctx?.GetRhythmOnsetsForPart?.Invoke(part);
                if (pocketOnsets == null || pocketOnsets.Count == 0)
                {
                    pocketOnsets = null;
                    Debug.LogWarning(
                        $"[BassTrackComposer] pocketMode=SlapPocket but no rhythm " +
                        $"onsets are published for part '{part?.Name}'. Causes: no " +
                        $"Rhythm track in the part, the Rhythm track composes AFTER " +
                        $"the bass (track-list order — put Rhythm before Bassline), " +
                        $"or the rhythm resolved to a procedural/legacy path (grid " +
                        $"patterns only publish in v1). Rendering the decoupled " +
                        $"figure.");
                }
            }

            // MGP-BASS-ACCENT-1 (D2=B / D5=A): accent-follow source, resolved
            // ONCE at entry like the pocket sources. `followAccents != null`
            // is the sole gate the emission stage consults; Off, or no
            // published accents, keep it null and the per-event body is the
            // pre-batch body verbatim (byte-identity). Reads no rng.
            var accentSettings = BassAccentFollow.Settings.FromCard(bassStyle);
            // MGP-BAND-CONNECTION-3: the block the part's connection level rules
            // (ByCards = the card's own block, same object = byte-identical).
            var accentLevelBlock = ctx != null
                ? BandConnectionTable.AccentAt(bassStyle?.accentFollowSettings, true, ctx.connection, ctx.connectionTable)
                : bassStyle?.accentFollowSettings;
            bool accentFromLevel = accentLevelBlock != null && !ReferenceEquals(accentLevelBlock, bassStyle?.accentFollowSettings);
            if (accentFromLevel) accentSettings = BassAccentFollow.Settings.FromBlock(accentLevelBlock);
            // MGP-COMP-ACCENT-2 (D11=A): Random resolves from the track seed
            // (hash, no rng draw); any other mode keeps the card block itself.
            var accentCardBlock = AccentFollowPlanner.ResolveRandom(
                accentLevelBlock, trackSeed, out bool accentFromRandom);
            if (accentFromRandom) accentSettings.mode = accentCardBlock.mode;
            List<MidiGenerator.AccentPoint> followAccents = null;

            // MGP-BASS-PHRASE-1 (D13=A): Phrases replaces the per-event
            // emission entirely. The per-event loop still runs (every ctx.rng
            // draw and substream keeps its count and order, D10=A) but emits
            // nothing; BassPhrasePlanner renders the part after the loop from
            // the published drum onsets and accents. Neither missing onsets
            // nor missing accents degrade it: chord starts are anchors anyway.
            bool phrasesMode = accentSettings.mode == AccentFollowMode.Phrases;
            List<MidiGenerator.RhythmOnset> phraseOnsets = null;
            List<MidiGenerator.AccentPoint> phraseAccents = null;
            var phraseEvents = phrasesMode ? new List<BassPhrasePlanner.ChordEv>() : null;
            if (phrasesMode)
            {
                phraseOnsets = ctx?.GetRhythmOnsetsForPart?.Invoke(part);
                phraseAccents = ctx?.GetAccentsForPart?.Invoke(part, TrackRole.Rhythm);
                if (phraseOnsets == null || phraseOnsets.Count == 0)
                    Debug.LogWarning(
                        $"[BassTrackComposer] accentFollow=Phrases but no rhythm " +
                        $"onsets are published for part '{part?.Name}' (no Rhythm " +
                        $"track, or a procedural/legacy rhythm). Phrases anchor on " +
                        $"chord starts only.");
                if (chordExpression != ChordExpressionType.Block || pocketMode != PocketCouplingMode.Off ||
                    toneMode != BassArpeggioToneMode.RepeatedNote)
                    Debug.LogWarning(
                        $"[BassTrackComposer] accentFollow=Phrases on card " +
                        $"'{bassStyle?.name}' replaces the figure, walk and pocket " +
                        $"(expr={chordExpression}, tone={toneMode}, pocket={pocketMode}); " +
                        $"they are ignored.");
            }
            else if (accentSettings.mode != AccentFollowMode.Off)
            {
                followAccents = ctx?.GetAccentsForPart?.Invoke(part, TrackRole.Rhythm);
                if (followAccents == null || followAccents.Count == 0)
                {
                    followAccents = null;
                    // a level that asks a part without drums to follow them is not a card error.
                    if (!accentFromLevel)
                    Debug.LogWarning(
                        $"[BassTrackComposer] accentFollow={accentSettings.mode} but no " +
                        $"accents are published for part '{part?.Name}'. Causes: no " +
                        $"Rhythm track in the part, or the rhythm resolved to a " +
                        $"procedural/legacy path (grid patterns only publish). " +
                        $"Rendering as accentFollow=Off.");
                }
            }
            // MGP-COMP-ACCENT-1 (V4): the shared block drives the planner. Lanes
            // (D8=B) re-derive the accents from the kept drum lanes (All =
            // the published list itself). Forced fill entry / close beats come
            // from the unfiltered list. Claims (D10): the beats the Backing
            // already struck with new hits (it composes earlier), skipped when
            // avoidClaimedAccents. All of it reads no rng; with the V4 options
            // at their defaults and no Backing claims the plan is ACCENT-1's.
            AccentFollowSettings accentBlock = null;
            List<double> accentForced = null, accentClaimed = null;
            var accentClaims = new List<AccentFollowPlanner.Atom>();
            if (followAccents != null)
            {
                accentBlock = ClampedBlock(accentCardBlock);
                var published = followAccents;
                if ((accentBlock.lanes & AccentLanes.All) != AccentLanes.All)
                    followAccents = AccentFollowPlanner.FilterByLanes(published,
                        ctx?.GetRhythmOnsetsForPart?.Invoke(part), accentBlock.lanes);
                accentForced = AccentFollowPlanner.ForcedBeats(published, accentBlock);
                followAccents = AccentFollowPlanner.WithForced(followAccents, published, accentForced);
                accentClaimed = AccentFollowPlanner.ClaimedBeats(ctx?.GetAccentsForPart,
                    part, TrackRole.Backing);
            }
            var accentBarBudget = new Dictionary<int, int>();
            int accentAttacks = 0, accentReinforced = 0;

            // CA-F2 (SD-F2-3=B): meter authority — derive the beat grid from the
            // Part TS, mirroring ChordTrackComposer. NOTE the recorded deviation:
            // legacy bass emitted on MusicalTimeSpan.Quarter unconditionally, so
            // in beat-unit != 4 meters (e.g. 6/8) it was desynced from the
            // backing track. Output is bit-identical in every beat-unit == 4
            // meter; in others this is a deliberate, test-pinned sync fix.
            var tsInfo = GetTimeSignatureDetails(part.TimeSignature, bpm);
            int beatsPerBar = tsInfo.BeatsPerMeasure;

            // V7x (MGP-BASS-ANSWER-1): the bass answers the voice. Resolved ONCE
            // at entry; `answerChords != null` is the sole gate. No melody that
            // leaves turns (ctx.melodyTurns null), the block Off or a meter other
            // than 4/4 keep it null and everything below is the previous code,
            // byte-identical. Reads no rng; the per-event loop keeps every draw.
            var answerBlock = bassStyle != null ? bassStyle.answer : null;
            if (answerBlock == null) answerBlock = new BassAnswerSettings();
            // MGP-BAND-CONNECTION-1; slice 4 (R4-4): in a slow song the level's answer
            // does not rest in the fill (AnswerAt = At + the tempo rule).
            if (ctx != null) answerBlock = BandConnectionTable.AnswerAt(answerBlock, ctx.connection, bpm, ctx.connectionTable);

            // MGP-BAND-CONNECTION-4 (R4-1): the unison gesture. In the unison bars
            // the bass strikes exactly where the chords struck (their claims,
            // forced) instead of its own hits. ByCards = no unison = untouched.
            int unisonCopied = 0;
            if (followAccents != null && ctx != null)
            {
                var unison = BandConnectionTable.UnisonAt(bassStyle?.accentFollowSettings, ctx.connection, ctx.connectionTable);
                if (unison != null)
                    followAccents = AccentFollowPlanner.CopyClaimsInUnisonBars(followAccents,
                        ctx.GetAccentsForPart?.Invoke(part, TrackRole.Backing),
                        unison.IsUnisonBar, beatsPerBar,
                        BandConnectionTable.UnisonKeepsOwnHits(bassStyle?.accentFollowSettings, ctx.connection),
                        accentForced, accentBarBudget, out unisonCopied);
            }
            var answerTurns = ctx != null ? ctx.melodyTurns : null;
            bool answerOn = answerTurns.HasValue && answerBlock.IsActive && beatsPerBar == 4;
            var answerOptions = answerOn ? answerBlock.ToOptions(answerTurns.Value) : default;
            if (answerOn && phrasesMode && answerOptions.phrase == BassAnswerPlanner.Phrase.Phrases)
                answerOn = false;   // the card already plays Phrases everywhere
            var answerChords = answerOn ? new List<BassAnswerPlanner.Chord>() : null;
            var answerPhraseEvents = answerOn && answerOptions.phrase == BassAnswerPlanner.Phrase.Phrases
                ? new List<BassPhrasePlanner.ChordEv>() : null;

            // PHRASE-1 (D-PH-INDEX=A): non-divisor advisory — a pattern
            // whose length does not divide the bar's grid steps restarts
            // mid-cycle every bar under the within-bar law. Legal (the
            // restart IS the law), but usually a typo, so it warns once
            // per Compose. Informative only; never alters the plan.
            if (phraseSubstitutions != null)
            {
                double phStep =
                    selfPocketSubdivision ==
                        SelfPocketSubdivision.QuarterBeat ? 0.25 :
                    selfPocketSubdivision ==
                        SelfPocketSubdivision.HalfBeat ? 0.5 : 1.0;
                int stepsPerBar = (int)Math.Round(beatsPerBar / phStep);
                var offenders = new List<string>();
                if (selfPocketPattern.Count > 0 &&
                    stepsPerBar % selfPocketPattern.Count != 0)
                    offenders.Add($"body({selfPocketPattern.Count})");
                foreach (var kv in phraseSubstitutions)
                    for (int v = 0; v < kv.Value.Count; v++)
                        if (kv.Value[v].Count > 0 &&
                            stepsPerBar % kv.Value[v].Count != 0)
                            offenders.Add(
                                $"bar{kv.Key}.variant{v}({kv.Value[v].Count})");
                if (offenders.Count > 0)
                {
                    Debug.LogWarning(
                        $"[BassTrackComposer] PHRASE-1 on card " +
                        $"'{bassStyle.name}': pattern length(s) do not " +
                        $"divide the bar's {stepsPerBar} grid steps — " +
                        $"{string.Join(", ", offenders)}. They restart at " +
                        $"every bar (the within-bar law); if the phase " +
                        $"carry-over of v1 was intended, author the full " +
                        $"bar. (Warned once per render.)");
                }
            }
            var beatSpan = GetBeatSpan(part.TimeSignature);

            var tempoMap = TempoMap.Create(Tempo.FromBeatsPerMinute(bpm));
            var pb = new PatternBuilder();

            // scale → degree root names (for fast lookup)
            var scale = GetScaleFromTonality(part.Tonality, part.RootNote);
            var scaleNames = GetNotesFromScale(scale, part.RootNote, 4, 7).Select(n => n.NoteName).ToArray();

            int stepsPerBeat = Mathf.Max(1, prog.subdivisions);

            // bass register: favor lower region.
            // B3 BASS-REG-1 (D-REG-4=B / D-REG-1=C): two-octave low band,
            // ceiling-capped — see ResolveOctaveBand. The draw below keeps its
            // per-event count and order; only its RANGE changed (3→2 octaves),
            // which remaps same-seed draws — the batch's declared render change.
            var (minOct, maxOct) = ResolveOctaveBand(inst.octaveMin, inst.octaveMax);

            // B3 (D-REG-1=C): hard emission ceiling — top of the declared
            // register (B at authored octaveMax, i.e. DryWetMidi octaveMax-1).
            // Everything emitted above the drawn note (walk tops, pops) is
            // guaranteed <= ceiling; the ceiling wins over the band floor
            // (low is safe on a bass).
            int registerCeiling = ResolveRegisterCeiling(inst.octaveMax);

            // F-TON-WALK-DRIFT-1 (D-W2-FLOOR=B): the walk's lower bound — one
            // octave BELOW the §2 band floor. The octave of slack preserves
            // the documented allowance that an approach note may dip under the
            // band (B3 acta, "low is safe on a bass"); what it stops is the
            // CUMULATIVE drift of a long event window bottoming out at MIDI 0.
            int registerFloor = NoteTheory.Get(NoteName.C, minOct).NoteNumber - 12;


            // MGP-D-W2-DRIFT (D-W2-PULL): the §2 band's edges, as note
            // numbers. The walk's restoring force is expressed against THESE
            // rather than a constant, so it follows the authored band and a
            // re-authored octaveMin/octaveMax moves the pull with it.
            int bandLow = NoteTheory.Get(NoteName.C, minOct).NoteNumber;
            int bandHigh = NoteTheory.Get(NoteName.B, maxOct).NoteNumber;

            // MGP-D-W2-DRIFT (D-LOWSCOPE=C): the instrument's PHYSICAL low
            // limit. Applied at the single emission site to every bass note,
            // whatever produced it. 0 (the sentinel) => hard no-op =>
            // byte-identity for every existing asset.
            int playableFloor = inst != null ? inst.lowestNote : 0;

            var rng = ctx?.rng ?? new System.Random();

            // POCKET-1: per-Compose segment buffer (local — no composer state).
            var _segments = new List<EmitSegment>(4);

            // BEND-1 (D-BEND-EMIT=B): per-Compose legato gesture buffer, in
            // TICKS. The converter uses the SAME beatSpan/tempoMap the notes
            // go through, so gestures and note-ons share one rounding and
            // can never drift apart. Empty list => the writer is a hard
            // no-op (byte-identity for every render without legato tails).
            // Warn latch: the orphan degrade warns once per Compose.
            var legatoGestures = new List<PitchBendWriter.StepGesture>(4);
            bool warnedOrphanLegato = false;
            long BeatsToTicks(double beats) =>
                TimeConverter.ConvertFrom(beatSpan.Multiply(beats), tempoMap);

            // B3 WALK-2 (D-W2-VOCAB=B): the improvised walk needs the NEXT
            // event's root (approach-note target), so the ordered enumeration
            // is materialized. OrderBy is stable and ToList preserves its
            // sequence: iteration order — and with it the §2 draw order — is
            // IDENTICAL to the previous foreach. walkSeed is a pure hash,
            // computed unconditionally and read only by the ImprovisedWalk
            // branch (byte-inert for every other mode).
            var orderedEvents = prog.events.OrderBy(e => e.startStep).ToList();

            // MGP-BASS-TILE-1 (Claudio, 2026-11-20): a progression shorter than
            // the part repeats until the part ends, exactly like the chords
            // (ChordTrackComposer numRepeats). Before, the bass played one pass
            // and fell silent (a 2-bar progression in an 8-bar part = 2 notes).
            // A progression that already covers the part is untouched (same
            // list, same draws, same bytes). Events are cloned: the shared
            // progression is never written.
            int tilePatternSteps = Mathf.Max(1, prog.Measures) * beatsPerBar * stepsPerBeat;
            int tilePartSteps = Mathf.Max(1, part.Measures) * beatsPerBar * stepsPerBeat;
            if (orderedEvents.Count > 0 && tilePatternSteps < tilePartSteps)
            {
                var onePass = orderedEvents;
                orderedEvents = new List<ChordProgressionData.ChordEvent>();
                for (int rep = 0; rep * tilePatternSteps < tilePartSteps; rep++)
                    foreach (var e in onePass)
                    {
                        int st = e.startStep + rep * tilePatternSteps;
                        if (st >= tilePartSteps) break;
                        var c = rep == 0 ? e
                            : JsonUtility.FromJson<ChordProgressionData.ChordEvent>(JsonUtility.ToJson(e));
                        c.startStep = st;
                        orderedEvents.Add(c);
                    }
                if (_settings?.logGenerator == true)
                    Debug.Log($"[BassTrackComposer] BASS-TILE-1 '{prog.name}' {prog.Measures} bar(s) " +
                              $"repeated over {part.Measures} bar(s): {orderedEvents.Count} events.");
            }

            // WH-1b (D1=B / D2=A): the harmonic-rhythm plan the Backing card
            // published, recomputed here from the same events (pure, same
            // result as the chords). Card Off or nothing published => null and
            // every path below is the previous code, byte-identical.
            Dictionary<long, HarmonicRhythmPlanner.Entry> hrIndex = null;
            List<HarmonicRhythmPlanner.Entry> hrPlanList = null; // WH-1d: lead-ins
            bool followsPush = bassStyle == null || bassStyle.followHarmonicRhythm;
            if (ctx != null)   // MGP-BAND-CONNECTION-3 (ByCards = the card)
                followsPush = BandConnectionTable.BassFollowsPushAt(followsPush, ctx.connection, ctx.connectionTable);
            var hrOptions = followsPush ? ctx?.harmonicRhythm : null;
            if (hrOptions != null && prog.events.Count > 0)
            {
                var hrEvents = HarmonicRhythmPlanner.BuildEvents(
                    prog.events.Select(hrEv => (hrEv.startStep, hrEv.lengthSteps)),
                    stepsPerBeat, tilePatternSteps, tilePartSteps);
                var hrPlan = HarmonicRhythmPlanner.Plan(hrEvents, beatsPerBar,
                    hrOptions.Value, prog.events.Count);
                hrIndex = HarmonicRhythmPlanner.Index(hrPlan);
                hrPlanList = hrPlan;
                bool notYet = pocketOnsets != null || selfPocketPattern != null ||
                              toneMode == BassArpeggioToneMode.ImprovisedWalk ||
                              toneMode == BassArpeggioToneMode.DegreeCycle;
                if (notYet)
                    Debug.LogWarning($"[BassTrackComposer] WH-1b: part '{part?.Name}' has a " +
                        $"harmonic-rhythm plan, but Pocket / Self Pocket / the walks do not " +
                        $"read it yet (WH-1c/d): those events stay on the beat.");
                if (_settings?.logGenerator == true)
                    Debug.Log($"<color=#c9f>[BassTrackComposer]</color> WH-1b follows the harmonic " +
                              $"rhythm: pushed={hrPlan.Count(hrP => hrP.ant > 0)}/{hrPlan.Count} " +
                              $"restrikes={hrPlan.Sum(hrP => hrP.restrikes.Count)} phrases={phrasesMode}");
            }

            // MGP-BASS-PHRASE-1 (D10=A / D12=A): the phrase root floor (E1 = 28,
            // or higher if the band or the instrument start higher), the real
            // scale of the part and the part end.
            int phraseFloor = Math.Max(BassPhrasePlanner.DefaultFloorMidi,
                Math.Max(bandLow, playableFloor));
            int[] phraseScale = phrasesMode
                ? scaleNames.Select(n => (int)n).Distinct().ToArray() : null;
            double phraseEnd = 0;
            int[] answerScale = answerPhraseEvents != null
                ? scaleNames.Select(n => (int)n).Distinct().ToArray() : null;
            int walkSeed = SongOrchestrator.ResolveWalkSeed(trackSeed);

            // BAJO-LINEA-1: the line of the whole part, planned once. Card Off (default)
            // => null and every path below is the previous code, byte-identical.
            List<BassLinePlanner.Step> bassLine = null;
            int lineHome = -1;   // root to settle on halfway through the last chord, or -1
            if (bassStyle != null && bassStyle.lineMode == BasslineCardConfigSO.BassLineMode.Line &&
                orderedEvents.Count > 0)
            {
                bassLine = BassLinePlanner.Plan(orderedEvents.Select(e =>
                {
                    var pcs = GetChordNoteNames(
                        TransposeNoteName(scaleNames[(int)e.degree], e.degreeAccidental), e.quality);
                    return new BassLinePlanner.Chord
                    {
                        root = (int)pcs[0],
                        tones = pcs.Select(p => (((int)p - (int)pcs[0]) % 12 + 12) % 12).ToArray(),
                        lasting = e.lengthSteps >= beatsPerBar * stepsPerBeat,
                    };
                }).ToList(), phraseFloor);
                var lastEv = orderedEvents[orderedEvents.Count - 1];
                int lastMidi = bassLine[bassLine.Count - 1].midi;
                int lastRoot = (int)TransposeNoteName(scaleNames[(int)lastEv.degree], lastEv.degreeAccidental);
                // both endings were liked the same: the song's seed picks one (a hash, no rng draw)
                if (((lastMidi - lastRoot) % 12 + 12) % 12 == 7 && lastEv.lengthSteps >= 2 * stepsPerBeat &&
                    (BassPhrasePlanner.H3((uint)walkSeed, 0, 11) & 1u) == 0u)
                    lineHome = BassLinePlanner.HomeRoot(lastMidi, phraseFloor);
                if (_settings?.logGenerator == true)
                    Debug.Log($"<color=#c9f>[BassTrackComposer]</color> BAJO-LINEA-1 line=" +
                              $"{string.Join(",", bassLine.Select(s => s.midi))} home={lineHome} part='{part?.Name}'");
            }

            for (int eventIndex = 0; eventIndex < orderedEvents.Count; eventIndex++)
            {
                var ce = orderedEvents[eventIndex];
                // MGP-TONALITY-1 D-TON10 (F-TON-ACC-1): the authored
                // accidental is part of the chord's identity — bII is Db in
                // C, not D. ChordTrackComposer has always applied it; the
                // bass did not, so on accidental-bearing progressions the
                // two tracks played DIFFERENT chords a semitone apart
                // (confirmed in runtime on Prog_Min_Napolitana_bII).
                // Inert (identity) for every event with degreeAccidental==0.
                var degreeRoot = TransposeNoteName(
                    scaleNames[(int)ce.degree], ce.degreeAccidental);
                var chordPcs = GetChordNoteNames(degreeRoot, ce.quality);

                // choose pitch class: root or random chord tone
                var pc = _randomChordTone
                    ? chordPcs[rng.Next(0, chordPcs.Length)]
                    : chordPcs[0]; // root is first

                // pick octave in a narrow low band
                int oct = rng.Next(minOct, maxOct + 1);
                var note = NoteTheory.Get(pc, oct);
                // BAJO-LINEA-1: after both draws, so the stream never shifts. The walks and
                // the answer keep pc / oct (they build on the root).
                var notePc = pc; int noteOct = oct;
                if (bassLine != null)
                {
                    int lm = bassLine[eventIndex].midi;
                    while (lm > registerCeiling && lm - 12 >= 0) lm -= 12;
                    note = NoteTheory.Get((SevenBitNumber)lm);
                    notePc = note.NoteName; noteOct = note.Octave;
                }

                // timings
                double startBeats = ce.startStep / (double)stepsPerBeat;
                double lenBeats = Math.Max(1, ce.lengthSteps) / (double)stepsPerBeat;

                // V7x: the chord as the answer reads it — where it is written, its
                // root in the octave this event drew (Phrases: the phrase floor),
                // third and fifth as semitones. Collection only; no rng.
                if (answerChords != null)
                {
                    int ansRootPc = (int)chordPcs[0];
                    int ansFloorRoot = phraseFloor + ((ansRootPc - phraseFloor % 12) % 12 + 12) % 12;
                    answerChords.Add(new BassAnswerPlanner.Chord
                    {
                        start = startBeats,
                        root = phrasesMode ? ansFloorRoot : (int)NoteTheory.Get(chordPcs[0], oct).NoteNumber,
                        third = chordPcs.Length > 1 ? (((int)chordPcs[1] - ansRootPc) % 12 + 12) % 12 : 4,
                        fifth = chordPcs.Length > 2 ? (((int)chordPcs[2] - ansRootPc) % 12 + 12) % 12 : 7,
                        pc = ansRootPc,
                    });
                    if (answerPhraseEvents != null)
                    {
                        var hrAns = HarmonicRhythmPlanner.Find(hrIndex, startBeats);
                        answerPhraseEvents.Add(new BassPhrasePlanner.ChordEv
                        {
                            start = hrAns != null ? hrAns.at : startBeats,
                            planned = hrAns != null && hrAns.ant > 0,
                            velocity = ce.velocity,
                            rootMidi = ansFloorRoot,
                            quality = (int)ce.quality,
                            scale = answerScale,
                        });
                    }
                }

                // CA-F2: the bass's single emission site — one unconditional
                // articulator call (same anti-divergence discipline as the two
                // chord sites), replacing the legacy MoveToTime+Note pair.
                // SD-F2-1=A: a 1-note voicing through Emit; Block's 1-note
                // pb.Chord is byte-identical to the legacy pb.Note (test-pinned;
                // contingency on record: an EmitMono translator sharing PlanHits).
                // SD-F2-2=A: figures apply to the selected note; arpeggios become
                // a repeated-note pulse. Velocity note: Block clamps 0..127 where
                // legacy raw-cast threw out-of-range — byte-identical for valid
                // 0..127 data, strictly more robust otherwise.
                // CA-V1 roll — ALWAYS executes, used or not (POCKET-1,
                // D-PKT-EXPR=A): keeping the roller's per-event consumption
                // unconditional means toggling pocket / source availability can
                // never shift the roll stream of later events.
                // MGP-ARTIC-SCHED-3: same segment resolution as the backing.
                // PerEvent / fixed figure => one segment and exactly the CA-V1
                // NextFigure() call (NextFigure(bar) ignores the bar there).
                var figureSegments = ChordTrackComposer.ResolveFigureSegments(
                    articRoller, chordExpression, startBeats, lenBeats, beatsPerBar);
                var effectiveExpression = figureSegments[0].figure;
                var effectiveRate =
                    articRoller != null &&
                    arpeggioRate == ArpeggioRate.Random
                        ? articRoller.NextRate() : arpeggioRate;

                var evJitter = velocityJitter.ForEvent(eventIndex);
                bool hrWalk = false;   // WH-1b: set by the walk branches below

                // MGP-ALWTTT-BASS-POCKET-1: per-event segment plan. Decoupled
                // (or window without onsets) => ONE segment carrying exactly
                // the pre-batch arguments; pocketed => N Block segments, one
                // per planned slap/pop hit. Runs AFTER both §2 selection draws
                // and reads no rng (same structural argument as D-WALK-RNG=A).
                _segments.Clear();

                // SLAPFIG-1: the SelfPocket plan is the SlapPocket plan with
                // an internal source — same PocketHit list, same emission
                // branch, same jitter refold, same ResolvePopNote fold. Runs
                // AFTER both §2 selection draws and reads no rng, exactly the
                // POCKET-1 structural argument.
                List<PocketHit> pocketPlan = pocketOnsets != null
                    ? BuildPocketPlan(pocketOnsets, startBeats, lenBeats,
                        pocketSlapBoost, pocketPopBoost,
                        pocketSlapLanes, pocketPopLanes)
                    : selfPocketPattern != null
                        ? BuildSelfPocketPlan(startBeats, lenBeats,
                            selfPocketSubdivision, selfPocketPattern,
                            ce.velocity, pocketSlapBoost, pocketPopBoost,
                            selfPocketTuning,
                            // PHRASE-1: inert quintet while the table is
                            // null — the overload reduces to SLAPFIG-2b.
                            beatsPerBar, phraseLengthBars,
                            phraseSubstitutions, phraseVariantSelection,
                            phraseSeed)
                        : null;

                if (pocketPlan != null && pocketPlan.Count > 0)
                {
                    // D-PKT-WHAT=SlapPocket: kick→slap on the selected note,
                    // snare→pop one octave up (+12, D-PKT-POP-PITCH=A);
                    // drum-step velocity (D-PKT-VEL=A); short percussive gate
                    // (D-PKT-GATE=A, planned in BuildPocketPlan). Jitter scope:
                    // the event jitter refolded per pocket hit (ForEvent
                    // chaining is a pure avalanche), so pocket hits don't all
                    // share one delta; the decoupled path keeps the pre-batch
                    // evJitter verbatim.
                    // B3 (D-REG-2=B): +12 when it fits the ceiling, folded
                    // back onto the selected note otherwise. Pop identity
                    // (classification, popBoost, pop-wins, gate) untouched —
                    // BuildPocketPlan never sees the fold.
                    // SLAPFIG-2 (D-SF2-PITCH=A): every class's pitch is a pure
                    // call-site law. Slap/Ghost sound on the SELECTED note;
                    // Pop/GhostPop in the pop domain (ResolvePopNote, fold
                    // intact). BEND-1 (D-BEND-GEST=A): HammerOn/PullOff are
                    // no longer notes - a hit with a carrier becomes a STEP
                    // BEND GESTURE on it; only the ORPHAN case (opening its
                    // event window) still resolves a pitch and attacks.
                    // SlapPocket plans only Slap/Pop, so its pitch mapping is
                    // byte-identical to the pre-SLAPFIG-2 pop ternary.
                    var popNote = ResolvePopNote(notePc, noteOct, registerCeiling);

                    // BEND-1: pure coalescing pass. For a plan without legato
                    // classes every entry is -1 and the loop below is
                    // line-for-line the SLAPFIG-2 loop - same segment count,
                    // same arguments, same ForEvent(k) jitter derivations
                    // (ForEvent is a pure per-index avalanche, not a stream)
                    // - structural byte-identity.
                    var carrierMap = BuildLegatoCarrierMap(pocketPlan);

                    // MGP-BASS-JAZZ-1 J10 (jazz-funk): the jazz planner picks
                    // the PITCHES of the pocket's note-emitting Slap hits; the
                    // pocket keeps the rhythm, velocities and gates. null (the
                    // default rhythmSource = Grid) = the lines below unchanged.
                    int[] jazzPitch = null;
                    var jazzFunk = bassStyle?.jazzWalk;
                    if (jazzFunk != null && jazzFunk.enabled &&
                        jazzFunk.rhythmSource == JazzWalkSettings.RhythmSource.Pocket &&
                        chordPcs.Length >= 2)
                    {
                        var mainIdx = new List<int>();
                        var jgrid = new List<ChordArticulator.Hit>();
                        for (int k = 0; k < pocketPlan.Count; k++)
                            if (carrierMap[k] < 0 && pocketPlan[k].articulation == SelfPocketStep.Slap)
                            {
                                mainIdx.Add(k);
                                jgrid.Add(new ChordArticulator.Hit(pocketPlan[k].startBeats,
                                    pocketPlan[k].lenBeats, pocketPlan[k].velocity, 0));
                            }
                        if (jgrid.Count > 0)
                        {
                            var js = jazzFunk.Clone();
                            js.twoFeelBars = 0; js.skips = 0f; js.jazzDynamics = false;
                            js.turnFill = JazzWalkSettings.TurnFill.Off;
                            var nextCe = orderedEvents[(eventIndex + 1) % orderedEvents.Count];
                            var nextRootPc = TransposeNoteName(
                                scaleNames[(int)nextCe.degree], nextCe.degreeAccidental);
                            var planned = JazzWalkPlanner.Plan(js, jgrid, chordPcs, nextRootPc,
                                scaleNames, oct, registerCeiling, registerFloor, bandLow, bandHigh,
                                beatsPerBar, bassStyle.articulationPhraseBars, walkSeed, eventIndex,
                                approachesNext: true);
                            jazzPitch = new int[pocketPlan.Count];
                            for (int k = 0; k < jazzPitch.Length; k++) jazzPitch[k] = -1;
                            for (int j = 0; j < mainIdx.Count && j < planned.Count; j++)
                                jazzPitch[mainIdx[j]] = planned[j].Pitch;
                        }
                    }
                    int jazzSounding = -1;   // the last jazz pitch struck (ghosts and pops follow it)

                    // Legato chain state (D-BEND-ANCHOR=A): reset at every
                    // note-emitting hit. carrierMap[0] is always -1, so the
                    // state is always seeded before any tail reads it.
                    int chainPitch = 0;
                    double chainDetune = 0;
                    double chainGroupEndBeats = 0;

                    for (int k = 0; k < pocketPlan.Count; k++)
                    {
                        var h = pocketPlan[k];

                        if (carrierMap[k] >= 0)
                        {
                            // Legato TAIL: no note-on. Interval in scale
                            // degrees from the pitch the chain has reached
                            // (D-BEND-DEG=A); cumulative detune so chains
                            // pass the writer an absolute target; reset at
                            // the carrier group's end (D-BEND-RESET=A - the
                            // writer coalesces mid-chain resets away).
                            int degOff =
                                h.articulation == SelfPocketStep.HammerOn
                                    ? hammerOffsetDegrees : pullOffsetDegrees;
                            int delta = ResolveLegatoDeltaSemitones(
                                chainPitch, degOff, scaleNames);
                            chainDetune += delta;
                            chainPitch += delta;
                            legatoGestures.Add(new PitchBendWriter.StepGesture(
                                BeatsToTicks(h.startBeats),
                                chainDetune,
                                BeatsToTicks(chainGroupEndBeats)));
                            continue;
                        }

                        NoteTheory hitNote;
                        switch (h.articulation)
                        {
                            case SelfPocketStep.Pop:
                            case SelfPocketStep.GhostPop:
                                hitNote = popNote;
                                break;
                            case SelfPocketStep.HammerOn:
                            case SelfPocketStep.PullOff:
                                // ORPHAN legato (first hit of the event
                                // window): nothing sounds yet, nothing to
                                // bend. Degrade to an attacked note at the
                                // degree-resolved interval from the SELECTED
                                // note - SLAPFIG-2 behavior with the interval
                                // law upgraded to degrees.
                                if (!warnedOrphanLegato)
                                {
                                    warnedOrphanLegato = true;
                                    Debug.LogWarning(
                                        $"[BassTrackComposer] BEND-1: a " +
                                        $"{h.articulation} step opens a " +
                                        $"chord-event window (first at beat " +
                                        $"{h.startBeats:0.##}) with no " +
                                        $"previous hit to bend from; " +
                                        $"emitting attacked note(s). Put a " +
                                        $"sounding step before it in " +
                                        $"selfPocketPattern for true legato. " +
                                        $"(Warned once per render.)");
                                }
                                hitNote = ResolveOffsetNote(
                                    notePc, noteOct,
                                    ResolveLegatoDeltaSemitones(
                                        note.NoteNumber,
                                        h.articulation ==
                                            SelfPocketStep.HammerOn
                                            ? hammerOffsetDegrees
                                            : pullOffsetDegrees,
                                        scaleNames),
                                    registerCeiling);
                                break;
                            default: // Slap, Ghost
                                hitNote = note;
                                break;
                        }

                        // J10: jazz pitches on the slaps; ghosts are dead notes
                        // on the sounding jazz pitch, pops its octave (folded).
                        if (jazzPitch != null)
                        {
                            if (jazzPitch[k] >= 0) jazzSounding = jazzPitch[k];
                            else if (jazzSounding < 0)
                            {   // before the first slap: the line's first note
                                for (int q = k + 1; q < jazzPitch.Length; q++)
                                    if (jazzPitch[q] >= 0) { jazzSounding = jazzPitch[q]; break; }
                            }
                            if (jazzSounding >= 0)
                            {
                                switch (h.articulation)
                                {
                                    case SelfPocketStep.Slap:
                                    case SelfPocketStep.Ghost:
                                        hitNote = NoteTheory.Get((SevenBitNumber)jazzSounding);
                                        break;
                                    case SelfPocketStep.Pop:
                                    case SelfPocketStep.GhostPop:
                                        int up = jazzSounding + 12;
                                        hitNote = NoteTheory.Get((SevenBitNumber)(
                                            up > registerCeiling || up > 127 ? jazzSounding : up));
                                        break;
                                }
                            }
                        }

                        // Note-emitting hit => new chain anchor.
                        chainPitch = hitNote.NoteNumber;
                        chainDetune = 0;

                        // BEND-1 carrier gate (declared law change): a hit
                        // followed by legato tails spans THROUGH them; its
                        // planned len applies verbatim otherwise (identity
                        // for tail-less plans).
                        double segLen = h.lenBeats;
                        double groupEnd = ResolveLegatoGroupEndBeats(
                            pocketPlan, carrierMap, k);
                        if (groupEnd > h.startBeats + h.lenBeats)
                            segLen = groupEnd - h.startBeats;
                        chainGroupEndBeats = groupEnd;

                        _segments.Add(new EmitSegment(
                            new[] { hitNote },
                            h.startBeats, segLen,
                            ChordExpressionType.Block, effectiveRate,
                            h.velocity, evJitter.ForEvent(k)));
                    }
                }
                else
                {
                    // MGP-ARTIC-SCHED-4 (D-SCHED-WALK=B): the ImprovisedWalk branch
                    // now lives INSIDE the figure-segment loop, so a bar plan that
                    // turns mid-chord re-articulates the walk too (F-SCHED-2). One
                    // segment (PerEvent, fixed figure, no turn inside the event) =>
                    // fsStart/fsLen/fs == startBeats/lenBeats/0: the exact pre-batch
                    // call sequence, byte-identical.
                    for (int fs = 0; fs < figureSegments.Count; fs++)
                    {
                        var (fsStart, fsLen, fsFigure) = figureSegments[fs];
                        var fsJitter = fs == 0 ? evJitter : evJitter.ForEvent(fs);
                        if (toneMode == BassArpeggioToneMode.ImprovisedWalk &&
                                 (fsFigure == ChordExpressionType.ArpeggioUp ||
                                  fsFigure == ChordExpressionType.ArpeggioDown) &&
                                 chordPcs.Length >= 2 &&
                                 ChordArticulator.ArpeggioFits(fsLen, effectiveRate))
                        {
                            // B3 WALK-2 (D-W2-HOME=A): the engine still owns rhythm and
                            // dynamics — PlanHits (public, pure) plans the arpeggio
                            // grid with the event velocity, accent curve and the SAME
                            // event jitter an arpeggio would get (noteCount: 1; the
                            // returned NoteIndex is ignored). The composer owns only
                            // the PITCHES: BuildWalkLine plans one note per grid hit,
                            // and each hit re-enters the single unconditional Emit as
                            // a 1-note Block segment with jitter OFF — BlockPlan is
                            // Clamp(base, 0..127) with no accent curve and
                            // ApplyJitter(default) is a no-op, so the planned velocity
                            // passes through verbatim (no double shaping).
                            // D-W2-RNG=B: variation is a pure mix keyed on
                            // (walkSeed, eventIndex, hitIndex); no stream exists, so
                            // no draw-count discipline is needed and pocket toggling
                            // cannot shift anything.
                            // D-W2-LAST=A: the last event approaches the FIRST
                            // event's root (loop-friendly wrap). The next-root lookup
                            // mirrors the loop's own degree lookup exactly (including
                            // its accidental-blindness, on record).
                            // D-W2-POCKET=A: structurally unreachable for pocketed
                            // events — this branch sits behind the pocket
                            // substitution, §3.7 verbatim.
                            hrWalk = true;   // WH-1b: the walks do not read the plan yet
                            var nextCe = orderedEvents[(eventIndex + 1) % orderedEvents.Count];
                            // D-TON10: the approach target must be the REAL next
                            // root (D-W2-LAST's recorded accidental-blindness is
                            // hereby retired, together with the main lookup above).
                            var nextRootPc = TransposeNoteName(
                                scaleNames[(int)nextCe.degree], nextCe.degreeAccidental);

                            var grid = ChordArticulator.PlanHits(
                                fsFigure, effectiveRate, fsStart, fsLen,
                                beatsPerBar, 1, ce.velocity, fsJitter);
                            // MGP-BASS-JAZZ-1: the jazz vocabulary replaces the
                            // PITCH and NOTE plan of this segment (same grid, same
                            // single Emit). Off (default) = the WALK-2 call below.
                            var jazz = bassStyle?.jazzWalk;
                            if (jazz != null && jazz.enabled)
                            {
                                var notes = JazzWalkPlanner.Plan(
                                    jazz, grid, chordPcs, nextRootPc, scaleNames,
                                    oct, registerCeiling, registerFloor, bandLow, bandHigh,
                                    beatsPerBar, bassStyle.articulationPhraseBars,
                                    walkSeed, fs == 0 ? eventIndex : unchecked(eventIndex ^ (fs << 20)),
                                    approachesNext: fs == figureSegments.Count - 1);
                                foreach (var jn in notes)
                                    _segments.Add(new EmitSegment(
                                        new[] { NoteTheory.Get((SevenBitNumber)jn.Pitch) },
                                        jn.Start, jn.Dur,
                                        ChordExpressionType.Block, effectiveRate,
                                        jn.Velocity, default));
                                continue;
                            }
                            // SCHED-4: later segments get their own variation key
                            // (fs == 0 keeps eventIndex, so one segment is unchanged).
                            var line = BuildWalkLine(
                                chordPcs, nextRootPc, oct, registerCeiling, grid.Count,
                                fsFigure == ChordExpressionType.ArpeggioDown,
                                walkSeed, fs == 0 ? eventIndex : unchecked(eventIndex ^ (fs << 20)),
                                registerFloor, bandLow, bandHigh);

                            for (int k = 0; k < grid.Count; k++)
                            {
                                _segments.Add(new EmitSegment(
                                    new[] { line[k] },
                                    grid[k].StartBeats, grid[k].DurBeats,
                                    ChordExpressionType.Block, effectiveRate,
                                    grid[k].Velocity, default));
                            }
                        }
                        else if (toneMode == BassArpeggioToneMode.DegreeCycle &&
                                 (fsFigure == ChordExpressionType.ArpeggioUp ||
                                  fsFigure == ChordExpressionType.ArpeggioDown) &&
                                 ChordArticulator.ArpeggioFits(fsLen, effectiveRate))
                        {
                            // MGP-BASS-DEGREES-1 (D-BASS-CARDS=B): the WALK-2
                            // emission shape — the engine plans the rhythm
                            // (PlanHits), the card's degree list gives one
                            // pitch per hit; 1-note Block segments, jitter off.
                            // No rng: the line is a pure function of the chord.
                            hrWalk = true;   // WH-1b: the walks do not read the plan yet
                            var nextCe = orderedEvents[(eventIndex + 1) % orderedEvents.Count];
                            var nextRootPc = TransposeNoteName(
                                scaleNames[(int)nextCe.degree], nextCe.degreeAccidental);
                            bool sameNext = nextRootPc == chordPcs[0] && nextCe.quality == ce.quality;
                            var grid = ChordArticulator.PlanHits(
                                fsFigure, effectiveRate, fsStart, fsLen,
                                beatsPerBar, 1, ce.velocity, fsJitter);
                            var line = BuildDegreeCycleLine(
                                chordPcs, nextRootPc, oct, registerCeiling, grid.Count,
                                bassStyle?.degreeCycle,
                                bassStyle != null && bassStyle.degreeCycleApproach && !sameNext &&
                                fs == figureSegments.Count - 1);
                            for (int k = 0; k < grid.Count; k++)
                            {
                                _segments.Add(new EmitSegment(
                                    new[] { line[k] },
                                    grid[k].StartBeats, grid[k].DurBeats,
                                    ChordExpressionType.Block, effectiveRate,
                                    grid[k].Velocity, default));
                            }
                        }
                        else
                        {
                            // BASS-WALK-1 (D-WALK-HOME=A / D-WALK-RNG=A): when the resolved figure is
                            // an arpeggio and walk mode is on, hand the SAME Emit a root-anchored
                            // triad and let the existing k % noteCount cycling do the walk. Zero new
                            // ctx.rng draws: 3rd/5th are deterministic from chordPcs, stacked above
                            // the already-drawn root octave. ArpeggioFits guards the degrade path so
                            // a too-short event never emits a 3-note chord (mono invariant).
                            // MGP-ARTIC-SCHED-3: one EmitSegment per figure segment
                            // (one, with the pre-batch arguments, unless a bar plan
                            // turns inside the event — D-SCHED-SPLIT for the bass).
                            {
                                NoteTheory[] playable;
                                // BAJO-NIVELES-1: on a chord the harmonic level added, the walk
                                // keeps the root and the triad tones in the scale (Em7♭5 → E G,
                                // A7 → A E in E minor). Every other chord: chordPcs itself.
                                var walkPcs = ce.levelAdded ? InScaleWalkTones(chordPcs, scaleNames) : chordPcs;
                                if (toneMode == BassArpeggioToneMode.ChordToneWalk &&
                                    (fsFigure == ChordExpressionType.ArpeggioUp ||
                                     fsFigure == ChordExpressionType.ArpeggioDown) &&
                                    walkPcs.Length >= 2 &&
                                    ChordArticulator.ArpeggioFits(fsLen, effectiveRate))
                                {
                                    // B3 (D-REG-3=B): ceiling-aware overload — folds the
                                    // WHOLE voicing down an octave when its top exceeds
                                    // the ceiling. Shape and strict ascent preserved.
                                    playable = BuildWalkVoicing(walkPcs, oct, registerCeiling);
                                }
                                else
                                {
                                    playable = new[] { note };
                                }

                                // BAJO-LINEA-1: the last chord reached on its fifth settles
                                // on the root halfway (one held note that no plan has moved).
                                if (lineHome >= 0 && eventIndex == orderedEvents.Count - 1 &&
                                    playable.Length == 1 && figureSegments.Count == 1 &&
                                    fsFigure == ChordExpressionType.Block &&
                                    HarmonicRhythmPlanner.Find(hrIndex, startBeats) == null)
                                {
                                    int hm = lineHome;
                                    while (hm > registerCeiling && hm - 12 >= 0) hm -= 12;
                                    _segments.Add(new EmitSegment(playable, fsStart, fsLen / 2,
                                        fsFigure, effectiveRate, ce.velocity, fsJitter, canAttack: true));
                                    _segments.Add(new EmitSegment(
                                        new[] { NoteTheory.Get((SevenBitNumber)hm) },
                                        fsStart + fsLen / 2, fsLen / 2,
                                        fsFigure, effectiveRate, ce.velocity, fsJitter.ForEvent(1), canAttack: true));
                                    continue;
                                }

                                _segments.Add(new EmitSegment(
                                    playable, fsStart, fsLen,
                                    fsFigure, effectiveRate,
                                    ce.velocity, fsJitter,
                                    canAttack: playable.Length == 1));
                            }
                        }
                    }
                }

                // MGP-BASS-ACCENT-1: expand the event's segments into atomic
                // hits and let the pure planner reinforce / re-strike them.
                // Not even entered when followAccents is null.
                if (followAccents != null)
                {
                    var planned = ExpandForAccents(_segments, followAccents,
                        accentBlock, new AccentFollowPlanner.EventInfo
                        {
                            from = startBeats, end = startBeats + lenBeats,
                            baseVelocity = ce.velocity,
                            forced = accentForced, claimed = accentClaimed,
                            keepAtomOrder = true,
                        },
                        beatsPerBar, accentBarBudget, accentClaims,
                        ref accentAttacks, ref accentReinforced);
                    _segments.Clear();
                    _segments.AddRange(planned);
                }

                // MGP-BASS-PHRASE-1: collect the event for the planner and emit
                // nothing here. Root in the lowest octave of the band (D10=A).
                if (phrasesMode)
                {
                    int rootPc = (int)chordPcs[0];
                    // WH-1b (D2=A): the change anchor moves to the plan's point;
                    // a change the plan already pushed is not re-anticipated by
                    // the kick. No plan => start = startBeats, planned = false.
                    var hrPhrase = HarmonicRhythmPlanner.Find(hrIndex, startBeats);
                    phraseEvents.Add(new BassPhrasePlanner.ChordEv
                    {
                        start = hrPhrase != null ? hrPhrase.at : startBeats,
                        planned = hrPhrase != null && hrPhrase.ant > 0,
                        velocity = ce.velocity,
                        rootMidi = bassLine != null ? bassLine[eventIndex].midi
                            : phraseFloor + ((rootPc - phraseFloor % 12) % 12 + 12) % 12,
                        quality = (int)ce.quality,
                        scale = phraseScale,
                        hold = bassLine != null && bassLine[eventIndex].hold,
                    });
                    if (lineHome >= 0 && eventIndex == orderedEvents.Count - 1)   // BAJO-LINEA-1
                        phraseEvents.Add(new BassPhrasePlanner.ChordEv
                        {
                            start = startBeats + lenBeats / 2,
                            velocity = ce.velocity,
                            rootMidi = lineHome,
                            quality = (int)ce.quality,
                            scale = phraseScale,
                            hold = true,
                        });
                    phraseEnd = Math.Max(phraseEnd, startBeats + lenBeats);
                    continue;
                }

                // WH-1b (D2=A / D5): the plan entry of this event when the bass
                // follows it in a normal figure (not pocket, not a walk).
                var hrEntry = (pocketPlan != null && pocketPlan.Count > 0) || hrWalk
                    ? null : HarmonicRhythmPlanner.Find(hrIndex, startBeats);

                // The bass's single emission site (SD-F2-1 discipline over
                // segments): one unconditional articulator call site.
                foreach (var seg in _segments)
                {
                    // MGP-D-W2-DRIFT (D-LOWSCOPE=C): the instrument floor
                    // applies to EVERY bass note — walk line, walk voicing,
                    // repeated note, pocket, block. One site, so no figure can
                    // escape it, and it runs BEFORE the audit so TonalityAudit
                    // reports what actually sounds. Sentinel 0 => identity.
                    if (playableFloor > 0)
                        for (int ai = 0; ai < seg.playable.Length; ai++)
                            seg.playable[ai] = LiftToPlayable(
                                seg.playable[ai], playableFloor, registerCeiling);

                    // MGP-TONALITY-1 Task 2 (log-only): audit every note-on
                    // this segment will strike. chordPcs is the event's own
                    // harmonic context, accidental-blind as the bass computes
                    // it today (F-TON-ACC-1).
                    for (int ai = 0; ai < seg.playable.Length; ai++)
                        Diagnostics.TonalityAudit.Check(
                            "Bass", seg.playable[ai], scaleNames, chordPcs,
                            seg.startBeats, beatsPerBar,
                            part.Tonality, part.RootNote,
                            "bass-segment", seg.expression.ToString(),
                            _settings == null || _settings.tonalityAuditShowInfo);

                    if (hrEntry != null)
                    {
                        // WH-1b: Emit = PlanHits + EmitHits, the plan in between.
                        var hrHits = ChordArticulator.PlanHits(seg.expression, seg.rate,
                            seg.startBeats, seg.lenBeats, beatsPerBar, seg.playable.Length,
                            seg.velocity, seg.jitter);
                        var hrOut = HarmonicRhythmPlanner.Apply(hrHits, hrEntry, seg.velocity, seg.startBeats);
                        // WH-1d (D5): the dead note before the NEXT push, when
                        // it falls in this segment (no lead-in => same hits).
                        hrOut = HarmonicRhythmPlanner.ApplyLeadIns(hrOut, hrPlanList, seg.startBeats,
                            Math.Min(seg.startBeats + seg.lenBeats, hrEntry.winEnd));
                        ChordArticulator.EmitHits(pb, seg.playable, beatSpan, seg.expression, hrOut);
                        continue;
                    }
                    _articulator.Emit(pb, seg.playable, seg.startBeats, seg.lenBeats,
                                      beatSpan, beatsPerBar, seg.velocity, stepsPerBeat,
                                      seg.expression, seg.rate, seg.jitter);
                }
            }

            // MGP-ARTIC-SCHED-3: bass figure readback (the backing has had it
            // since DBG-1; the bass reported none). Logging-only surface.
            if (articRoller != null && chordExpression == ChordExpressionType.Random)
            {
                resolvedChoice.resolvedFigures = ChordTrackComposer.SnapshotRolls(articRoller);
                resolvedChoice.articulationSchedule = bassSchedule;
                resolvedChoice.articulationScheduleFromRandom =
                    bassCardSchedule == ArticulationSchedule.Random;
            }

            int phraseNotes = 0, phraseDead = 0, phraseAnchors = 0;
            int phrasePops = 0, phraseGhosts = 0;   // PHRASE-SLAP-1
            if (phrasesMode)
            {
                legatoGestures.Clear();   // nothing of the skipped figure survives
                if (part.Measures > 0)
                    phraseEnd = Math.Min(phraseEnd, part.Measures * (double)beatsPerBar);
                var onsetsIn = new List<BassPhrasePlanner.DrumOnset>();
                if (phraseOnsets != null)
                    foreach (var o in phraseOnsets)
                        onsetsIn.Add(new BassPhrasePlanner.DrumOnset
                        { beat = o.beat, gm = (int)o.instrument, velocity = o.velocity });
                var ps = new BassPhrasePlanner.Settings
                {
                    style = bassStyle.phraseStyle,
                    seed = BassPhrasePlanner.ResolveSeed(trackSeed, bassStyle.phraseSeed),
                    threshold = bassStyle.accentThreshold,
                    fillMode = bassStyle.accentFillMode,
                    followSnare = bassStyle.phraseFollowSnare,
                    deadNotes = bassStyle.phraseDeadNotes == PhraseDeadNotes.Snare,
                    anticipation = bassStyle.phraseAnticipation,
                    floorMidi = phraseFloor,
                };
                var planned = BassPhrasePlanner.Render(onsetsIn, phraseAccents, phraseEvents,
                    ps, beatsPerBar, phraseEnd, out var phraseAnchorList);
                phraseAnchors = phraseAnchorList.Count;
                // MGP-BASS-PHRASE-SLAP-1 (D-SLAP-VAR=C): Fingered = untouched.
                if (bassStyle.phraseTechnique == BasslineCardConfigSO.PhraseTechnique.Slap)
                    planned = RealizeSlapPhrase(planned, ps.seed,
                        SelfPocketTuning.FromCard(bassStyle),
                        bassStyle.pocketSlapBoost, bassStyle.pocketPopBoost,
                        out phrasePops, out phraseGhosts);
                foreach (var n in planned)
                {
                    int midi = n.midi;
                    while (midi > registerCeiling && midi - 12 >= 0) midi -= 12;   // D10=A ceiling fold
                    var note = NoteTheory.Get((SevenBitNumber)midi);
                    if (playableFloor > 0) note = LiftToPlayable(note, playableFloor, registerCeiling);
                    if (n.dead) phraseDead++; else phraseNotes++;
                    _articulator.Emit(pb, new[] { note }, n.start, n.dur, beatSpan, beatsPerBar,
                        n.velocity, stepsPerBeat, ChordExpressionType.Block, ArpeggioRate.Eighth, default);
                }
            }

            // MGP-BASS-RULE-1: null = this bass does not follow a voice's rule (or nobody sang one).
            var ruleSung = ctx?.ruleSung != null && BassRulePlanner.Follows(part, cfg) ? ctx.ruleSung : null;
            bool ruleCanon = ruleSung != null && BassRulePlanner.FollowOf(cfg) == BassRuleFollow.Canon;

            // MGP-COMP-ACCENT-1 (D10): publish the bass's new hits as its claims
            // (role Bassline) for the tracks that compose later (melody, 2c).
            // Publication only; nothing composed so far reads it.
            if (accentClaims.Count > 0 && !ruleCanon)   // a canon plays none of those hits
                ctx?.SetAccentsForPartMusician?.Invoke(part, TrackRole.Bassline,
                    cfg.MusicianId, AccentFollowPlanner.ClaimsOf(accentClaims, followAccents));

            var file = pb.Build().ToFile(tempoMap);

            // V7x (MGP-BASS-ANSWER-1): the answer, as post-build surgery over the
            // notes the card composed (BassAnswerPlanner, pure). Not entered when
            // nobody leaves turns: the file above is the file of before.
            int answerNotes = 0, answerWindows = 0;
            if (answerChords != null && answerChords.Count > 0)
            {
                double ansLen = part.Measures > 0
                    ? part.Measures * (double)beatsPerBar
                    : orderedEvents.Max(e => (e.startStep + Math.Max(1, e.lengthSteps)) / (double)stepsPerBeat);
                var ansCtx = new BassAnswerPlanner.Context { bpb = beatsPerBar, len = ansLen, chords = answerChords };
                if (hrPlanList != null)
                    foreach (var p in hrPlanList)
                        if (p != null)
                            ansCtx.plan.Add(new BassAnswerPlanner.Step { nominal = p.nominal, at = p.at, ant = p.ant });
                var ansAccents = ctx?.GetAccentsForPart?.Invoke(part, TrackRole.Rhythm);
                if (answerOptions.phrase == BassAnswerPlanner.Phrase.Echo && ctx?.melodyCall != null)
                    ansCtx.call.AddRange(ctx.melodyCall);   // none (the bass composed first) = the arch
                if (answerOptions.fill != BassAnswerPlanner.FillMode.Play && ansAccents != null)
                {
                    // a fill = from its first stroke to the end of the bar of its last (as the melody hears it)
                    var fillIn = new List<double>();
                    var fillOut = new List<double>();
                    AccentFollowPlanner.FillEdges(ansAccents, fillIn, fillOut);
                    for (int i = 0; i < fillIn.Count && i < fillOut.Count; i++)
                        ansCtx.fills.Add(new BassAnswerPlanner.Fill
                        {
                            s = fillIn[i],
                            e = (AccentFollowPlanner.BarOf(fillOut[i], beatsPerBar) + 1) * (double)beatsPerBar,
                        });
                }
                if (answerPhraseEvents != null)
                {
                    var ansOnsets = new List<BassPhrasePlanner.DrumOnset>();
                    var pubOnsets = ctx?.GetRhythmOnsetsForPart?.Invoke(part);
                    if (pubOnsets != null)
                        foreach (var o in pubOnsets)
                            ansOnsets.Add(new BassPhrasePlanner.DrumOnset
                            { beat = o.beat, gm = (int)o.instrument, velocity = o.velocity });
                    var ansPs = new BassPhrasePlanner.Settings
                    {
                        style = bassStyle != null ? bassStyle.phraseStyle : PhraseStyle.Rock,
                        seed = BassPhrasePlanner.ResolveSeed(trackSeed, bassStyle != null ? bassStyle.phraseSeed : 0),
                        threshold = bassStyle != null ? bassStyle.accentThreshold : 0.6f,
                        fillMode = bassStyle != null ? bassStyle.accentFillMode : AccentFillMode.Gap,
                        followSnare = bassStyle != null && bassStyle.phraseFollowSnare,
                        deadNotes = bassStyle != null && bassStyle.phraseDeadNotes == PhraseDeadNotes.Snare,
                        anticipation = bassStyle != null && bassStyle.phraseAnticipation,
                        floorMidi = phraseFloor,
                    };
                    var ansPlanned = BassPhrasePlanner.Render(ansOnsets, ansAccents, answerPhraseEvents,
                                 ansPs, beatsPerBar, ansLen, out _);
                    // the card's phrase technique reaches the answer too (slap: pops and ghosts)
                    if (bassStyle != null && bassStyle.phraseTechnique == BasslineCardConfigSO.PhraseTechnique.Slap)
                        ansPlanned = RealizeSlapPhrase(ansPlanned, ansPs.seed, SelfPocketTuning.FromCard(bassStyle),
                            bassStyle.pocketSlapBoost, bassStyle.pocketPopBoost, out _, out _);
                    foreach (var n in ansPlanned)
                        ansCtx.phr.Add(new BassAnswerPlanner.BNote
                        { s = n.start, d = n.dur, m = n.midi, v = n.velocity, dead = n.dead });
                }

                var ansWindows = BassAnswerPlanner.Windows(beatsPerBar, ansLen, answerOptions);
                answerWindows = ansWindows.Count;
                double ticksPerBeat = BeatsToTicks(1.0);
                var ansChunk = file.GetTrackChunks().FirstOrDefault();
                if (ansChunk != null && ticksPerBeat > 0)
                {
                    using (var ansNotes = ansChunk.ManageNotes())
                    {
                        var composed = ansNotes.Objects.OrderBy(n => n.Time).ToList();
                        var baseNotes = new List<BassAnswerPlanner.BNote>(composed.Count);
                        for (int i = 0; i < composed.Count; i++)
                            baseNotes.Add(new BassAnswerPlanner.BNote
                            {
                                s = composed[i].Time / ticksPerBeat, d = composed[i].Length / ticksPerBeat,
                                m = composed[i].NoteNumber, v = composed[i].Velocity, src = i,
                            });
                        var answered = BassAnswerPlanner.Answer(baseNotes, ansCtx, answerOptions);
                        // Slice 4 (R4-3): an echo in the card's style is slapped when the
                        // card's phrases are (the level's echo no longer drops the slap).
                        if (answerOptions.phrase == BassAnswerPlanner.Phrase.Echo &&
                            answerBlock.echoStyle == BassAnswerSettings.EchoStyle.CardStyle &&
                            bassStyle != null && bassStyle.phraseTechnique == BasslineCardConfigSO.PhraseTechnique.Slap)
                            answered = SlapTheEcho(answered, answerChords, beatsPerBar,
                                BassPhrasePlanner.ResolveSeed(trackSeed, bassStyle.phraseSeed), bassStyle);
                        // Slice 4 (R4-2): what the answer plays, for the drums' fill.
                        if (ctx != null)
                        {
                            ctx.bassAnswerOnsets ??= new List<double>();
                            foreach (var n in answered)
                                if (n.src < 0 && !n.dead) ctx.bassAnswerOnsets.Add(n.s);
                        }
                        // the card's notes: the ones the window took go, the cut ones get their new length
                        var kept = new HashSet<int>();
                        foreach (var n in answered)
                        {
                            if (n.src < 0) continue;
                            kept.Add(n.src);
                            if (n.cut) composed[n.src].Length = Math.Max(1L, (long)Math.Round(n.d * ticksPerBeat));
                        }
                        for (int i = 0; i < composed.Count; i++)
                            if (!kept.Contains(i)) ansNotes.Objects.Remove(composed[i]);
                        // the answer: folded under the register ceiling, lifted to the instrument floor
                        foreach (var n in answered)
                        {
                            if (n.src >= 0) continue;
                            int midi = Mathf.Clamp(n.m, 0, 127);
                            while (midi > registerCeiling && midi - 12 >= 0) midi -= 12;
                            var lifted = NoteTheory.Get((SevenBitNumber)midi);
                            if (playableFloor > 0) lifted = LiftToPlayable(lifted, playableFloor, registerCeiling);
                            ansNotes.Objects.Add(new Melanchall.DryWetMidi.Interaction.Note(
                                lifted.NoteNumber,
                                Math.Max(1L, (long)Math.Round(n.d * ticksPerBeat)),
                                (long)Math.Round(n.s * ticksPerBeat))
                            { Velocity = (SevenBitNumber)Mathf.Clamp(n.v, 1, 127) });
                            answerNotes++;
                        }
                    }
                    // no legato gesture of the card survives inside a window
                    legatoGestures.RemoveAll(g => ansWindows.Any(w =>
                        g.bendTick >= w.start * ticksPerBeat - 0.5 && g.bendTick < w.end * ticksPerBeat - 0.5));
                }
                if (_settings?.logGenerator == true)
                    Debug.Log($"<color=#c9f>[BassTrackComposer]</color> V7x answers the voice: " +
                              $"phrase={answerOptions.phrase} windows={answerWindows} notes={answerNotes} " +
                              $"bars={answerOptions.bars} octave={answerOptions.octave}@{answerOptions.octaveFrom} fill={answerOptions.fill} " +
                              $"call={ansCtx.call.Count} echoStyle={answerBlock.echoStyle} " +
                              $"part='{part?.Name}'");
            }

            if (ruleSung != null)
                FollowTheRule(file, part, cfg, ctx, ruleSung, ruleCanon, orderedEvents, hrIndex, scaleNames,
                    stepsPerBeat, BeatsToTicks(1.0), phraseFloor, registerCeiling, legatoGestures);

            // BEND-1 (D-BEND-EMIT=B): apply the planned legato gestures as
            // post-build surgery -- BEFORE ForceAllChannel (which stamps the
            // bend events like any channel event) and BEFORE
            // StampBankAndPatch (whose program-change tick shift then
            // applies to bends and notes alike, keeping them aligned).
            // Empty list = hard no-op = the byte-identity guarantee for
            // every render without legato.
            PitchBendWriter.ApplyStepGestures(file, legatoGestures);

            if (_settings?.logGenerator == true)
            {
                var all = file.GetNotes().OrderBy(n => n.Time).ToList();
                Debug.Log($"[BASS-WALK probe2] notes={all.Count} " +
                          $"distinctPitches={all.Select(n => (int)n.NoteNumber).Distinct().Count()} " +
                          $"first12={string.Join(",", all.Take(12).Select(n => (int)n.NoteNumber))}");
            }

            // channel + program (match other composers)
            ForceAllChannel(file, channel);
            StampBankAndPatch(file, inst, channel);

            // MGP-COMP-ACCENT-2 (D12): what the follow did (Phrases has its own log).
            if (accentSettings.mode != AccentFollowMode.Off && !phrasesMode)
                resolvedChoice.accentFollow = new AccentFollowReadback
                {
                    settings = accentBlock ?? ClampedBlock(accentCardBlock),
                    fromRandom = accentFromRandom,
                    heard = followAccents != null,
                    accents = followAccents?.Count ?? 0,
                    reinforced = accentReinforced,
                    attacks = accentAttacks,
                    forced = accentForced?.Count ?? 0,
                    claimed = accentClaimed?.Count ?? 0,
                };

            if (_settings?.logGenerator == true)
            {
                var notes = file.GetNotes().Count();
                var lastTick = file.GetTrackChunks().SelectMany(c => c.GetTimedEvents())
                                   .Select(te => te.Time).DefaultIfEmpty(0).Max();
                Debug.Log($"[BassTrackComposer] notes={notes} lastTick={lastTick} " +
                          $"expr={chordExpression} rate={arpeggioRate} " +
                          $"jitter={velocityJitter.Amount}" +
                          (accentSettings.mode != AccentFollowMode.Off
                              ? $" | ACCENT-1 follow={accentSettings.mode} source=" +
                                (followAccents != null
                                    ? $"published({followAccents.Count})" : "NONE(off)") +
                                $" thr={accentSettings.threshold:0.##} reinforced={accentReinforced}" +
                                $" attacks={accentAttacks} fill={accentSettings.fillMode}" +
                                (accentBlock != null
                                    ? $" | V4 lanes={accentBlock.lanes} stab={accentBlock.stabBeats:0.##}" +
                                      $" forced={accentForced?.Count ?? 0} claimed={accentClaimed?.Count ?? 0} unison={unisonCopied}"
                                    : "")
                              : "") +
                          (phrasesMode
                              ? $" | PHRASE-2a-bis style={bassStyle.phraseStyle} anchors={phraseAnchors}" +
                                $" notes={phraseNotes} dead={phraseDead} onsets={(phraseOnsets?.Count ?? 0)}" +
                                (bassStyle.phraseTechnique == BasslineCardConfigSO.PhraseTechnique.Slap
                                    ? $" technique=Slap pops={phrasePops} ghosts={phraseGhosts}" : "")
                              : "") +
                          (articRoller != null
                              ? $" | CA-V1 roll {articRoller.DescribeRolls()}"
                              : "") +
                          (pocketRequested
                              ? $" | POCKET-1 SlapPocket source=" +
                                (pocketOnsets != null
                                    ? $"published({pocketOnsets.Count} onsets)"
                                    : "NONE(decoupled)") +
                                $" | POCKET-2 boosts=({pocketSlapBoost:+0;-0;0}," +
                                $"{pocketPopBoost:+0;-0;0}) lanes=" +
                                (pocketSlapLanes != null
                                    ? $"custom(slap:{pocketSlapLanes.Count}," +
                                      $"pop:{pocketPopLanes.Count})"
                                    : "v1-families")
                              : "") +
                          (selfPocketRequested
                              ? $" | SLAPFIG-1 SelfPocket pattern=" +
                                (selfPocketPattern != null
                                    ? $"{selfPocketPattern.Count} steps " +
                                      $"({selfPocketSubdivision})"
                                    : "EMPTY(decoupled)") +
                                $" boosts=({pocketSlapBoost:+0;-0;0}," +
                                $"{pocketPopBoost:+0;-0;0})" +
                                $" | SLAPFIG-2/BEND-1 degOffsets=" +
                                $"(H{hammerOffsetDegrees:+0;-0;0}," +
                                $"P{pullOffsetDegrees:+0;-0;0})" +
                                $" legatoGestures={legatoGestures.Count}" +
                                (phraseSubstitutions != null
                                    ? $" | PHRASE-1 len={phraseLengthBars}" +
                                      $" slots={phraseSubstitutions.Count}" +
                                      $" sel={phraseVariantSelection}"
                                    : "")
                              : ""));
            }

            return file;
        }

        /// <summary>
        /// MGP-BASS-RULE-1: post-build surgery over the notes the card composed, like the
        /// V7x answer. Canon: they all leave and the voice's line comes in later.
        /// Answer: a burst in the breaths (<see cref="BassRulePlanner"/>). No rng.
        /// </summary>
        private void FollowTheRule(MidiFile file, SongConfig.PartConfig part, SongConfig.PartConfig.TrackConfig cfg,
            MidiGenerator.GenContext ctx, List<BassAnswerPlanner.BNote> sung, bool canon,
            List<ChordProgressionData.ChordEvent> chords, Dictionary<long, HarmonicRhythmPlanner.Entry> plan,
            NoteName[] scaleNames, int stepsPerBeat, double ticksPerBeat, int floor, int ceiling,
            List<PitchBendWriter.StepGesture> legato)
        {
            var chunk = file.GetTrackChunks().FirstOrDefault();
            if (chunk == null || ticksPerBeat <= 0 || chords.Count == 0) return;
            var card = cfg.Parameters?.Style as BasslineCardConfigSO;
            double len = Mathf.Max(1, part.Measures) * (double)MelodyFigurePlanner.BeatsPerBar;

            int RootPc(ChordProgressionData.ChordEvent e) =>
                (int)TransposeNoteName(scaleNames[(int)e.degree], e.degreeAccidental);
            double Starts(ChordProgressionData.ChordEvent e)   // a pushed chord comes in early
            {
                double at = e.startStep / (double)stepsPerBeat;
                return HarmonicRhythmPlanner.Find(plan, at)?.at ?? at;
            }
            ChordProgressionData.ChordEvent ChordAt(double beat)   // the chord that sounds
            {
                var c = chords[0];
                foreach (var e in chords) if (Starts(e) <= beat + 1e-6) c = e;
                return c;
            }
            int RootPcAt(double beat) => RootPc(ChordAt(beat));
            BassRulePlanner.Harmony HarmonyAt(double beat)
            {
                var e = ChordAt(beat);
                int root = RootPc(e);
                var pcs = GetChordNoteNames(TransposeNoteName(scaleNames[(int)e.degree], e.degreeAccidental), e.quality)
                    .Select(n => (int)n).Distinct().ToList();
                if (!pcs.Contains(root)) pcs.Add(root);
                if (pcs.Count <= 2)   // a power chord: the scale's own third is a note of it too
                    foreach (var n in scaleNames)
                    {
                        int i = (((int)n - root) % 12 + 12) % 12;
                        if (i == 3 || i == 4) { pcs.Add((int)n); break; }
                    }
                return new BassRulePlanner.Harmony(root, pcs);
            }
            double delay = canon ? BassRulePlanner.BassDelay(part, card) : 0;

            var bars = canon ? null : BassRulePlanner.AnswerBars(BassRulePlanner.FollowOf(cfg),
                DrumRulePlanner.StopBarsOf(part), part.Connection, part.ConnectionTable);
            if (!canon && bars.Count == 0) return;

            using (var notes = chunk.ManageNotes())
            {
                var composed = notes.Objects.OrderBy(n => n.Time).ToList();
                List<BassAnswerPlanner.BNote> result;
                if (canon)
                    result = BassRulePlanner.Canon(sung, len, delay, HarmonyAt, floor, ceiling,
                        card != null && card.canonOctaveUp, card != null && card.canonAvoidClashes, chords.Select(Starts).ToList());
                else
                {
                    int tonic = (int)scaleNames[0];
                    result = BassRulePlanner.Answer(composed.Select((n, i) => new BassAnswerPlanner.BNote
                        {
                            s = n.Time / ticksPerBeat, d = n.Length / ticksPerBeat,
                            m = n.NoteNumber, v = n.Velocity, src = i,
                        }).ToList(), bars, len, tonic,
                        ctx.ruleScale ?? scaleNames.Select(n => (((int)n - tonic) % 12 + 12) % 12).ToArray(),
                        ctx.ruleStep, RootPcAt, floor, ceiling);
                }

                var kept = new HashSet<int>();
                foreach (var n in result)
                {
                    if (n.src < 0) continue;
                    kept.Add(n.src);
                    if (!n.cut) continue;
                    composed[n.src].Time = (long)Math.Round(n.s * ticksPerBeat);
                    composed[n.src].Length = Math.Max(1L, (long)Math.Round(n.d * ticksPerBeat));
                }
                for (int i = 0; i < composed.Count; i++)
                    if (!kept.Contains(i)) notes.Objects.Remove(composed[i]);
                foreach (var n in result)
                    if (n.src < 0)
                        notes.Objects.Add(new Melanchall.DryWetMidi.Interaction.Note(
                            (SevenBitNumber)Mathf.Clamp(n.m, 0, 127),
                            Math.Max(1L, (long)Math.Round(n.d * ticksPerBeat)),
                            (long)Math.Round(n.s * ticksPerBeat))
                        { Velocity = (SevenBitNumber)Mathf.Clamp(n.v, 1, 127) });
            }

            if (canon) legato.Clear();
            else legato.RemoveAll(g => bars.Any(b =>
                g.bendTick >= (b * MelodyFigurePlanner.BeatsPerBar + MelodyFigurePlanner.RuleStopBeats) * ticksPerBeat - 0.5 &&
                g.bendTick < (b + 1) * MelodyFigurePlanner.BeatsPerBar * ticksPerBeat - 0.5));

            if (_settings?.logGenerator == true)
                Debug.Log($"<color=#c9f>[BassTrackComposer]</color> CANON-1 part='{part.Name}' mus='{cfg.MusicianId}' " +
                          (canon ? $"canon {delay} beats after the voice, up={card != null && card.canonOctaveUp} avoidClashes={card != null && card.canonAvoidClashes}"
                                 : $"answers in the breath of bars {string.Join(",", bars.Select(b => b + 1))} (connection={part.Connection})"));
        }

        /// <summary>
        /// MGP-BASS-ACCENT-1: expands segments into atomic hits through the
        /// SAME planning seam Emit uses (PlanHits, jitter included), runs the
        /// pure <see cref="BassAccentFollow.PlanEvent"/>, and returns 1-hit
        /// Block segments with jitter OFF (the planned velocity passes through
        /// verbatim - the WALK-2 emission discipline).
        /// </summary>
        private static List<EmitSegment> ExpandForAccents(
            List<EmitSegment> segments,
            IReadOnlyList<MidiGenerator.AccentPoint> accents,
            AccentFollowSettings settings,
            AccentFollowPlanner.EventInfo ev,
            int beatsPerBar,
            Dictionary<int, int> barBudget,
            List<AccentFollowPlanner.Atom> claims,
            ref int attacks, ref int reinforced)
        {
            var atoms = new List<AccentFollowPlanner.Atom>();
            var notesBySource = new List<NoteTheory[]>();
            NoteTheory[] gapNotes = null;
            foreach (var seg in segments)
            {
                if (gapNotes == null && seg.playable != null && seg.playable.Length > 0)
                    gapNotes = seg.playable; // gap hits strike the event's first sounding notes
                var hits = ChordArticulator.PlanHits(seg.expression, seg.rate,
                    seg.startBeats, seg.lenBeats, beatsPerBar,
                    seg.playable.Length, seg.velocity, seg.jitter);
                foreach (var h in hits)
                {
                    atoms.Add(new AccentFollowPlanner.Atom
                    {
                        start = h.StartBeats, dur = h.DurBeats, velocity = h.Velocity,
                        source = notesBySource.Count, canAttack = seg.canAttack,
                        noteIndex = AccentFollowPlanner.FullChord,
                    });
                    notesBySource.Add(ResolveHitNotes(seg.playable, seg.expression, h.NoteIndex));
                }
            }
            // Stable sort by onset (OrderBy is stable; List.Sort is not).
            atoms = atoms.OrderBy(a => a.start).ToList();
            var planned = AccentFollowPlanner.PlanEvent(atoms, accents, settings, ev,
                beatsPerBar, barBudget);

            var result = new List<EmitSegment>(planned.Count);
            foreach (var a in planned)
            {
                if (a.isAttack) { attacks++; claims.Add(a); }
                else if (a.onAccent) reinforced++;
                var notes = a.source >= 0 ? notesBySource[a.source] : gapNotes;
                if (a.source < 0 && (notes == null || notes.Length == 0)) continue;
                result.Add(new EmitSegment(
                    (NoteTheory[])notes.Clone(),
                    a.start, a.dur, ChordExpressionType.Block, ArpeggioRate.Eighth,
                    a.velocity, default));
            }
            return result;
        }

        /// <summary>MGP-COMP-ACCENT-1: a copy of the card block with the
        /// numeric fields clamped the way ACCENT-1's Settings.FromCard did.</summary>
        internal static AccentFollowSettings ClampedBlock(AccentFollowSettings b)
        {
            var c = (b ?? new AccentFollowSettings()).Clone();
            c.maxAttacksPerBar = Mathf.Max(0, c.maxAttacksPerBar);
            c.velocityBoost = Mathf.Max(0, c.velocityBoost);
            c.offVelocityCut = Mathf.Max(0, c.offVelocityCut);
            c.fullChordBoost = Mathf.Max(0, c.fullChordBoost);
            c.stabBeats = Mathf.Max(0f, c.stabBeats);
            return c;
        }

        /// <summary>MGP-BASS-ACCENT-1: the notes one planned hit strikes -
        /// the same selection <see cref="ChordArticulator.Emit"/> makes
        /// (arpeggio / register-selective hits index a pitch-sorted copy;
        /// -2 = the voices above the lowest; other negatives = all).</summary>
        private static NoteTheory[] ResolveHitNotes(
            NoteTheory[] playable, ChordExpressionType expression, int noteIndex)
        {
            if (playable == null || playable.Length == 0) return Array.Empty<NoteTheory>();
            bool registerSel =
                expression == ChordExpressionType.BassUpperSplit ||
                expression == ChordExpressionType.Bossa;
            bool sortedFig = registerSel ||
                expression == ChordExpressionType.ArpeggioUp ||
                expression == ChordExpressionType.ArpeggioDown;
            if (!sortedFig || noteIndex == -1 || noteIndex < -2) return playable;
            var sorted = playable.OrderBy(n => n.NoteNumber).ToList();
            if (expression == ChordExpressionType.ArpeggioDown) sorted.Reverse();
            if (noteIndex == -2)
            {
                if (!registerSel) return playable;
                int lowest = sorted.Min(n => n.NoteNumber);
                var up = playable.Where(n => n.NoteNumber > lowest).ToArray();
                return up.Length > 0 ? up : playable;
            }
            return new[] { sorted[noteIndex % sorted.Count] };
        }

        /// <summary>
        /// POCKET-1: one planned emission segment. The per-event body builds a
        /// list of these (1 decoupled segment, or N pocket segments) and a
        /// single unconditional call site drains it — the SD-F2-1
        /// anti-divergence discipline, restructured over segments.
        /// </summary>
        private readonly struct EmitSegment
        {
            public readonly NoteTheory[] playable;
            public readonly double startBeats;
            public readonly double lenBeats;
            public readonly ChordExpressionType expression;
            public readonly ArpeggioRate rate;
            public readonly int velocity;
            public readonly VelocityJitter jitter;
            /// <summary>MGP-BASS-ACCENT-1: the decoupled single-note figure
            /// (long note / pulse) - the only segments Attacks may re-strike.</summary>
            public readonly bool canAttack;

            public EmitSegment(NoteTheory[] playable, double startBeats,
                double lenBeats, ChordExpressionType expression,
                ArpeggioRate rate, int velocity, VelocityJitter jitter,
                bool canAttack = false)
            {
                this.canAttack = canAttack;
                this.playable = playable;
                this.startBeats = startBeats;
                this.lenBeats = lenBeats;
                this.expression = expression;
                this.rate = rate;
                this.velocity = velocity;
                this.jitter = jitter;
            }
        }

        /// <summary>
        /// POCKET-1 (D-PKT-WHAT=SlapPocket): one planned slap/pop hit inside a
        /// chord-event window. <c>pop</c> = snare-driven (pitch +12 at the
        /// call site); velocity is the DRUM step's resolved velocity
        /// (D-PKT-VEL=A).
        /// </summary>
        public readonly struct PocketHit
        {
            public readonly double startBeats;
            public readonly double lenBeats;
            public readonly int velocity;

            /// <summary>True when this hit sounds in the POP PITCH DOMAIN
            /// (+12 with the D-REG-2=B ceiling fold): Pop and — since
            /// SLAPFIG-2 — GhostPop. Kept for the SlapPocket pins and for
            /// pitch-domain queries; the emission branch itself keys on
            /// <see cref="articulation"/>.</summary>
            public readonly bool pop;

            /// <summary>SLAPFIG-2 (D-SF2-VOCAB=C): the articulation class of
            /// this hit. SlapPocket only ever produces Slap/Pop (the 4-arg
            /// constructor); SelfPocket may produce any non-Rest member.
            /// Never Rest.</summary>
            public readonly BasslineCardConfigSO.SelfPocketStep articulation;

            /// <summary>v1 constructor (SlapPocket, and the pre-SLAPFIG-2
            /// test surface): maps the pop flag onto the Slap/Pop classes.
            /// Byte-compatible with every existing call site.</summary>
            public PocketHit(double startBeats, double lenBeats,
                int velocity, bool pop)
                : this(startBeats, lenBeats, velocity,
                       pop ? BasslineCardConfigSO.SelfPocketStep.Pop
                           : BasslineCardConfigSO.SelfPocketStep.Slap)
            {
            }

            /// <summary>SLAPFIG-2 constructor: full articulation class. The
            /// pop flag derives from the class's pitch domain (Pop and
            /// GhostPop sound +12-folded).</summary>
            public PocketHit(double startBeats, double lenBeats,
                int velocity, BasslineCardConfigSO.SelfPocketStep articulation)
            {
                this.startBeats = startBeats;
                this.lenBeats = lenBeats;
                this.velocity = velocity;
                this.articulation = articulation;
                this.pop =
                    articulation == BasslineCardConfigSO.SelfPocketStep.Pop ||
                    articulation == BasslineCardConfigSO.SelfPocketStep.GhostPop;
            }
        }

        /// <summary>POCKET-1 (D-PKT-GATE=A): percussive gate ceiling, in Part
        /// beats. Hit length = min(gap to next planned hit, remaining event
        /// window, this ceiling).</summary>
        public const double PocketMaxGateBeats = 0.5;

        /// <summary>
        /// SLAPFIG-2b: the per-class NUMBERS for the SelfPocket articulation
        /// laws, fed from the card (<see cref="BasslineCardConfigSO"/>) and
        /// defaulted to the shipped tuning. The LAWS themselves do not move:
        /// D-SF2-VEL=B stays "a factor of the event velocity, never an
        /// additive boost", D-SF2-GATE=B stays "ghosts get a click ceiling,
        /// everything else keeps PocketMaxGateBeats". Only the constants are
        /// authorable — the ear at the gig, not the catalogue, gets the last
        /// word on how loud a ghost is.
        ///
        /// Slap and Pop have no entry on purpose: they keep the v1 additive
        /// boost law verbatim, which is what makes v1-only patterns
        /// byte-identical to SLAPFIG-1.
        /// </summary>
        public readonly struct SelfPocketTuning
        {
            public readonly float ghost;
            public readonly float ghostPop;
            public readonly float hammerOn;
            public readonly float pullOff;
            public readonly double ghostGateBeats;

            public SelfPocketTuning(float ghost, float ghostPop,
                float hammerOn, float pullOff, double ghostGateBeats)
            {
                this.ghost = ghost;
                this.ghostPop = ghostPop;
                this.hammerOn = hammerOn;
                this.pullOff = pullOff;
                this.ghostGateBeats = ghostGateBeats;
            }

            /// <summary>Shipped tuning — mirrors the card field defaults.
            /// Used when no card is supplied (tests, and any future call site
            /// that plans without a card).</summary>
            public static SelfPocketTuning Default =>
                new SelfPocketTuning(0.60f, 0.50f, 0.60f, 0.55f, 0.10);

            public static SelfPocketTuning FromCard(BasslineCardConfigSO card)
                => card == null
                    ? Default
                    : new SelfPocketTuning(
                        card.ghostVelocityFactor,
                        card.ghostPopVelocityFactor,
                        card.hammerOnVelocityFactor,
                        card.pullOffVelocityFactor,
                        card.ghostGateBeats);
        }

        /// <summary>
        /// SLAPFIG-2 (D-SF2-VEL=B): the SelfPocket per-class velocity law, as
        /// a pure seam. Slap/Pop: clamp(eventVelocity + class boost, 1..127)
        /// — the D-SFIG-VEL=A law verbatim (byte-identity for v1 patterns).
        /// Ghost/GhostPop/HammerOn/PullOff: clamp(round(eventVelocity *
        /// class factor), 1..127) — no boosts, proportions preserved under
        /// hot-authored events (the gig's (+64,+64) saturation finding).
        /// Rest (never planned) and unknown future members fall through to
        /// the slap law defensively.
        /// </summary>
        public static int ResolveSelfPocketVelocity(
            BasslineCardConfigSO.SelfPocketStep step,
            int eventVelocity, int slapBoost, int popBoost,
            SelfPocketTuning tuning)
        {
            switch (step)
            {
                case BasslineCardConfigSO.SelfPocketStep.Pop:
                    return Mathf.Clamp(eventVelocity + popBoost, 1, 127);
                case BasslineCardConfigSO.SelfPocketStep.Ghost:
                    return Mathf.Clamp(
                        Mathf.RoundToInt(eventVelocity * tuning.ghost), 1, 127);
                case BasslineCardConfigSO.SelfPocketStep.GhostPop:
                    return Mathf.Clamp(
                        Mathf.RoundToInt(eventVelocity * tuning.ghostPop), 1, 127);
                case BasslineCardConfigSO.SelfPocketStep.HammerOn:
                    return Mathf.Clamp(
                        Mathf.RoundToInt(eventVelocity * tuning.hammerOn), 1, 127);
                case BasslineCardConfigSO.SelfPocketStep.PullOff:
                    return Mathf.Clamp(
                        Mathf.RoundToInt(eventVelocity * tuning.pullOff), 1, 127);
                default: // Slap, and any defensive fall-through
                    return Mathf.Clamp(eventVelocity + slapBoost, 1, 127);
            }
        }

        /// <summary>SLAPFIG-2 (D-SF2-GATE=B): the per-class gate ceiling, as
        /// a pure seam. Ghost classes get the click ceiling; everything else
        /// keeps the POCKET-1 ceiling (byte-identity for v1 patterns).</summary>
        public static double ResolveSelfPocketGateCeiling(
            BasslineCardConfigSO.SelfPocketStep step, SelfPocketTuning tuning)
            => step == BasslineCardConfigSO.SelfPocketStep.Ghost ||
               step == BasslineCardConfigSO.SelfPocketStep.GhostPop
                ? tuning.ghostGateBeats
                : PocketMaxGateBeats;

        /// <summary>
        /// SLAPFIG-2 (D-SF2-PITCH=A): offset-note resolution for HammerOn /
        /// PullOff, as a pure seam (the ResolvePopNote idiom). The hit sounds
        /// at the SELECTED note + a card-declared semitone offset — the plan
        /// stays pitch-free and memoryless; relative-to-previous-hit fidelity
        /// is a declared loss (catalogue §B.5), revisit by ear. Register: -12
        /// while above the ceiling (the D-W2-REG per-note fold); a result
        /// below the MIDI floor folds UP an octave (never clamp-distorts the
        /// interval), then hard-clamps as a last resort.
        /// </summary>
        public static NoteTheory ResolveOffsetNote(
            NoteName pc, int oct, int offsetSemitones, int ceiling)
        {
            int n = NoteTheory.Get(pc, oct).NoteNumber + offsetSemitones;
            while (n > ceiling && n - 12 >= 0) n -= 12;
            if (n < 0) n += 12;
            if (n < 0) n = 0;
            if (n > 127) n = 127;
            return NoteTheory.Get((SevenBitNumber)n);
        }

        /// <summary>
        /// BEND-1 (D-BEND-GEST=A): pure coalescing pass over a pocket plan.
        /// One entry per hit: the plan index of the hit's legato CARRIER when
        /// the hit is a HammerOn/PullOff with something to bend from (the
        /// nearest preceding hit that emits its own note-on; chains collapse
        /// onto the chain's root carrier), or -1 when the hit emits its own
        /// note-on - every non-legato class, and an ORPHAN legato hit at
        /// index 0 of the event window. The PLAN itself is never modified:
        /// BuildSelfPocketPlan and all its pins are untouched byte-for-byte;
        /// the reinterpretation lives entirely in this map. Plans without
        /// legato classes map to all -1 - the consuming loop is then
        /// line-for-line the SLAPFIG-2 loop (structural byte-identity).
        /// Pure, deterministic, no rng.
        /// </summary>
        public static int[] BuildLegatoCarrierMap(
            IReadOnlyList<PocketHit> plan)
        {
            var map = new int[plan?.Count ?? 0];
            for (int k = 0; k < map.Length; k++)
            {
                var a = plan[k].articulation;
                bool legato =
                    a == BasslineCardConfigSO.SelfPocketStep.HammerOn ||
                    a == BasslineCardConfigSO.SelfPocketStep.PullOff;
                map[k] = legato && k > 0
                    ? (map[k - 1] == -1 ? k - 1 : map[k - 1])
                    : -1;
            }
            return map;
        }

        /// <summary>
        /// BEND-1 (D-BEND-GEST=A): the end, in Part beats, of the legato
        /// group anchored at <paramref name="carrierIndex"/> - the end of its
        /// LAST tail hit, or the carrier's own planned end when no tails
        /// follow (the identity case). Tails of one carrier are consecutive
        /// by construction of the carrier map, and plan hits are time-sorted
        /// with positive lengths, so the last tail's end is the group
        /// maximum. Pure.
        /// </summary>
        public static double ResolveLegatoGroupEndBeats(
            IReadOnlyList<PocketHit> plan, int[] carrierMap, int carrierIndex)
        {
            double end = plan[carrierIndex].startBeats
                       + plan[carrierIndex].lenBeats;
            for (int j = carrierIndex + 1;
                 j < plan.Count && carrierMap[j] == carrierIndex; j++)
                end = plan[j].startBeats + plan[j].lenBeats;
            return end;
        }

        /// <summary>
        /// BEND-1 (D-BEND-DEG=A): resolves a legato interval declared in
        /// SCALE DEGREES to a signed semitone delta from
        /// <paramref name="fromNoteNumber"/>. Walks the scale one degree at a
        /// time (any |offset|, octave crossings for free; the tonality
        /// decides each step's size - a harmonic-minor augmented second is a
        /// legitimate 3-semitone step, clamped later to the GM range by the
        /// writer, declared degradation). If the starting pitch class is NOT
        /// a scale member (borrowed/requalified chord tone), falls back to
        /// whole tones - offsetDegrees * 2 semitones, the SLAPFIG-2 chromatic
        /// law per degree; silent by design (a data-dependent per-hit
        /// condition, not a config degrade - deviation from warn-max on
        /// record). Pure, deterministic, no rng.
        /// </summary>
        public static int ResolveLegatoDeltaSemitones(
            int fromNoteNumber, int offsetDegrees, NoteName[] scaleNames)
        {
            if (offsetDegrees == 0) return 0;
            if (scaleNames == null || scaleNames.Length == 0)
                return offsetDegrees * 2;

            int pc = ((fromNoteNumber % 12) + 12) % 12;
            int idx = -1;
            for (int i = 0; i < scaleNames.Length; i++)
                if ((int)scaleNames[i] == pc) { idx = i; break; }
            if (idx < 0) return offsetDegrees * 2; // off-scale fallback

            int len = scaleNames.Length;
            int dir = Math.Sign(offsetDegrees);
            int steps = Math.Abs(offsetDegrees);
            int cur = pc;
            int delta = 0;
            for (int s = 0; s < steps; s++)
            {
                int next = ((idx + dir) % len + len) % len;
                int nextPc = (int)scaleNames[next];
                int step = dir > 0
                    ? ((nextPc - cur) % 12 + 12) % 12
                    : -(((cur - nextPc) % 12 + 12) % 12);
                if (step == 0) step = dir * 12; // duplicate-pc guard
                delta += step;
                cur = nextPc;
                idx = next;
            }
            return delta;
        }

        /// <summary>Kick family for SlapPocket classification (semantic lane,
        /// pre kit resolution).</summary>
        public static bool IsPocketKick(GeneralMidiPercussion i)
            => i == GeneralMidiPercussion.AcousticBassDrum
            || i == GeneralMidiPercussion.BassDrum1;

        /// <summary>Snare family for SlapPocket classification. Side stick is
        /// deliberately excluded in v1 (a rim click is not a backbeat pop).
        /// POCKET-2 (D-PKT-LANES2=C): this stays the DEFAULT — custom lane
        /// lists on the card replace it only when opted in.</summary>
        public static bool IsPocketSnare(GeneralMidiPercussion i)
            => i == GeneralMidiPercussion.AcousticSnare
            || i == GeneralMidiPercussion.ElectricSnare;

        /// <summary>POCKET-2: allocation-free membership test for the custom
        /// lane lists (semantic lanes, small lists — linear scan).</summary>
        private static bool LaneListContains(
            IReadOnlyList<GeneralMidiPercussion> lanes, GeneralMidiPercussion i)
        {
            for (int k = 0; k < lanes.Count; k++)
                if (lanes[k] == i) return true;
            return false;
        }

        /// <summary>
        /// POCKET-1: pure per-event pocket planner (test seam, same idiom as
        /// <see cref="BuildWalkVoicing"/> — deterministic, no rng, no state).
        ///
        /// Filters the published onsets to the event window
        /// <c>[eventStart, eventStart + eventLen)</c>, keeps kick/snare
        /// families only, and dedupes per beat position: on the SAME beat, pop
        /// (snare) wins over slap (kick) outright — flag AND velocity, the
        /// backbeat-cuts-through funk gesture, test-pinned — and within one
        /// class the max velocity wins (two kick-family lanes on one step).
        /// Beat equality is exact: all onsets of one publication share one
        /// integer step grid, so equal steps produce identical doubles.
        ///
        /// Lengths (D-PKT-GATE=A): min(gap to next hit, remaining window,
        /// <see cref="PocketMaxGateBeats"/>). Empty result = "figure applies"
        /// (the caller's per-event fallback, D-PKT-EXPR=A).
        ///
        /// MGP-ALWTTT-BASS-POCKET-2 extensions (all defaults = byte-identical
        /// POCKET-1 behavior):
        /// - D-PKT-VEL2=B: <c>slapBoost</c>/<c>popBoost</c> are additive
        ///   per-class offsets over the drum step's resolved velocity, clamped
        ///   1..127 (published onsets already arrive 1..127, so boost 0 is an
        ///   exact identity). Applied at classification time; observationally
        ///   equivalent to post-dedupe application because the boost is
        ///   uniform within a class (max-velocity dedupe is invariant under a
        ///   monotone per-class transform) and the same-beat pop-wins rule is
        ///   unconditional (never compares velocities across classes).
        /// - D-PKT-LANES2=C: <c>slapLanes</c>/<c>popLanes</c> null = the v1
        ///   built-in family (<see cref="IsPocketKick"/> /
        ///   <see cref="IsPocketSnare"/>); non-null = the list REPLACES the
        ///   family (empty list = class disabled). A lane in both lists
        ///   classifies as pop — the pop check runs first, consistent with
        ///   the pop-wins ethos. Matching is on the SEMANTIC lane, as v1.
        /// </summary>
        public static List<PocketHit> BuildPocketPlan(
            IReadOnlyList<MidiGenerator.RhythmOnset> onsets,
            double eventStartBeats,
            double eventLenBeats,
            int slapBoost = 0,
            int popBoost = 0,
            IReadOnlyList<GeneralMidiPercussion> slapLanes = null,
            IReadOnlyList<GeneralMidiPercussion> popLanes = null)
        {
            var hits = new List<PocketHit>();
            if (onsets == null || onsets.Count == 0 || eventLenBeats <= 0)
                return hits;

            double end = eventStartBeats + eventLenBeats;

            // classify + dedupe
            var acc = new List<(double beat, bool pop, int vel)>();
            for (int i = 0; i < onsets.Count; i++)
            {
                var o = onsets[i];
                if (o.beat < eventStartBeats || o.beat >= end) continue;

                // POCKET-2 (D-PKT-LANES2=C): pop first (both-lists => pop),
                // null list = v1 family, non-null list replaces it outright.
                bool pop;
                bool isPop = popLanes != null
                    ? LaneListContains(popLanes, o.instrument)
                    : IsPocketSnare(o.instrument);
                if (isPop) pop = true;
                else
                {
                    bool isSlap = slapLanes != null
                        ? LaneListContains(slapLanes, o.instrument)
                        : IsPocketKick(o.instrument);
                    if (isSlap) pop = false;
                    else continue;
                }

                // POCKET-2 (D-PKT-VEL2=B): additive per-class boost, clamped
                // 1..127. boost 0 is exact identity (input already 1..127).
                int vel = Mathf.Clamp(
                    o.velocity + (pop ? popBoost : slapBoost), 1, 127);

                int idx = acc.FindIndex(a => a.beat == o.beat);
                if (idx < 0)
                {
                    acc.Add((o.beat, pop, vel));
                }
                else if (pop != acc[idx].pop)
                {
                    if (pop) acc[idx] = (o.beat, true, vel); // pop wins
                }
                else if (vel > acc[idx].vel)
                {
                    acc[idx] = (acc[idx].beat, acc[idx].pop, vel);
                }
            }

            if (acc.Count == 0) return hits;
            acc.Sort((a, b) => a.beat.CompareTo(b.beat));

            for (int i = 0; i < acc.Count; i++)
            {
                double gapEnd = (i + 1 < acc.Count) ? acc[i + 1].beat : end;
                double len = Math.Min(
                    Math.Min(gapEnd - acc[i].beat, end - acc[i].beat),
                    PocketMaxGateBeats);
                hits.Add(new PocketHit(acc[i].beat, len, acc[i].vel, acc[i].pop));
            }
            return hits;
        }

        /// <summary>
        /// MGP-ALWTTT-BASS-SLAPFIG-1 (D-SFIG-SURF=A / D-SFIG-PAT=A /
        /// D-SFIG-VEL=A): pure per-event SELF pocket planner — the autonomous
        /// counterpart of <see cref="BuildPocketPlan"/>. Deterministic by
        /// construction: zero rng, zero cross-track reads.
        ///
        /// Grid (D-SFIG-PAT=A): candidate hits at multiples of the
        /// subdivision step (Beat = 1.0, HalfBeat = 0.5) in PART beats,
        /// anchored to the METER (part beat 0) and intersected with the event
        /// window [eventStart, eventStart + eventLen) — inclusive start,
        /// exclusive end, the BuildPocketPlan convention. The cycled pattern
        /// is indexed by the ABSOLUTE grid index (% pattern length), so the
        /// figure keeps phase across chord changes — the same absolute-beat
        /// footing SlapPocket's published onsets stand on. Rest = skip.
        /// The small epsilons absorb FP noise from non-power-of-two
        /// subdivision grids (e.g. triplet stepsPerBeat), where the event's
        /// beat bounds are not exactly representable.
        ///
        /// Velocity (D-SFIG-VEL=A, extended by SLAPFIG-2 D-SF2-VEL=B): base
        /// is the chord EVENT's authored velocity (the decoupled path's
        /// base). Slap/Pop: + slapBoost / popBoost, clamped 1..127 — the v1
        /// additive law verbatim. Ghost/GhostPop/HammerOn/PullOff: a fixed
        /// per-class FACTOR of the event velocity, no boosts (see
        /// <see cref="ResolveSelfPocketVelocity"/>).
        ///
        /// Lengths: min(gap to next planned hit, remaining window, per-class
        /// ceiling) — <see cref="PocketMaxGateBeats"/> for everything except
        /// the ghost classes, which take the card's ghostGateBeats
        /// (SLAPFIG-2 D-SF2-GATE=B; v1 patterns keep D-PKT-GATE=A exactly).
        ///
        /// Empty result (window shorter than one grid step, or the cycle
        /// lands only on Rest inside the window) = "figure applies" — the
        /// caller's per-event fallback, identical to an empty SlapPocket
        /// plan. Pop pitch (+12) and the D-REG-2=B ceiling fold stay at the
        /// call site (ResolvePopNote), untouched.
        /// </summary>
        public static List<PocketHit> BuildSelfPocketPlan(
            double eventStartBeats,
            double eventLenBeats,
            SelfPocketSubdivision subdivision,
            IReadOnlyList<SelfPocketStep> pattern,
            int eventVelocity,
            int slapBoost = 0,
            int popBoost = 0,
            SelfPocketTuning? tuning = null)
            // PHRASE-1 (D-PH-SEAM=A): the pre-PHRASE signature delegates
            // with a null table — the extended body's null-table branch is
            // the v1 lookup verbatim, so every existing pin runs against
            // identical behaviour (structural byte-identity by delegation).
            => BuildSelfPocketPlan(eventStartBeats, eventLenBeats,
                subdivision, pattern, eventVelocity, slapBoost, popBoost,
                tuning, beatsPerBar: 0, phraseLengthBars: 0,
                barSubstitutions: null,
                variantSelection:
                    BasslineCardConfigSO.SelfPocketVariantSelection.SeededMix,
                phraseSeed: 0);

        /// <summary>
        /// MGP-ALWTTT-BASS-PHRASE-1 (D-PH-SEAM=A): the phrase-aware
        /// overload. Still a PURE function of its arguments — zero rng,
        /// zero cross-track reads (the SLAPFIG-1 autonomy pin's ground).
        /// <paramref name="barSubstitutions"/> null => the per-index lookup
        /// is <c>pattern[g % Count]</c>, the SLAPFIG-2b law verbatim.
        /// Non-null => ResolvePhraseStep decides each grid index's step:
        /// meter-absolute bar (D-PH-ANCHOR=A), slot = bar % phrase length,
        /// variant per the selection law (SD-PH-2/3=A), and WITHIN-BAR
        /// indexing for every pattern (D-PH-INDEX=A). Everything downstream
        /// of the step lookup — velocity law, gate law, accumulator,
        /// epsilons — is shared and untouched.
        /// </summary>
        public static List<PocketHit> BuildSelfPocketPlan(
            double eventStartBeats,
            double eventLenBeats,
            SelfPocketSubdivision subdivision,
            IReadOnlyList<SelfPocketStep> pattern,
            int eventVelocity,
            int slapBoost,
            int popBoost,
            SelfPocketTuning? tuning,
            double beatsPerBar,
            int phraseLengthBars,
            IReadOnlyDictionary<int, IReadOnlyList<IReadOnlyList<SelfPocketStep>>>
                barSubstitutions,
            BasslineCardConfigSO.SelfPocketVariantSelection variantSelection,
            int phraseSeed)
        {
            var hits = new List<PocketHit>();
            if (pattern == null || pattern.Count == 0 || eventLenBeats <= 0)
                return hits;

            var tun = tuning ?? SelfPocketTuning.Default;

            // SLAPFIG-2b: QuarterBeat = sixteenths. Unknown future members
            // fall through to Beat rather than throwing.
            double step =
                subdivision == SelfPocketSubdivision.QuarterBeat ? 0.25 :
                subdivision == SelfPocketSubdivision.HalfBeat ? 0.5 : 1.0;
            double end = eventStartBeats + eventLenBeats;

            // First absolute grid index at or after the event start.
            int g = (int)Math.Ceiling(eventStartBeats / step - 1e-9);
            if (g < 0) g = 0;

            // SLAPFIG-2: the accumulator carries the articulation CLASS; the
            // velocity is the per-class law (Slap/Pop = v1 additive boosts
            // verbatim; new classes = fixed factor, no boosts — D-SF2-VEL=B).
            var acc = new List<(double beat, SelfPocketStep art, int vel)>();
            for (; ; g++)
            {
                double beat = g * step;
                if (beat >= end - 1e-9) break; // exclusive end

                // PHRASE-1: null table = the v1 lookup verbatim (the
                // delegation path); otherwise the phrase law decides.
                var s = barSubstitutions == null
                    ? pattern[g % pattern.Count]
                    : ResolvePhraseStep(beat, step, pattern, beatsPerBar,
                        phraseLengthBars, barSubstitutions,
                        variantSelection, phraseSeed);
                if (s == SelfPocketStep.Rest) continue;

                int vel = ResolveSelfPocketVelocity(
                    s, eventVelocity, slapBoost, popBoost, tun);
                acc.Add((beat, s, vel));
            }

            for (int i = 0; i < acc.Count; i++)
            {
                double gapEnd = (i + 1 < acc.Count) ? acc[i + 1].beat : end;
                // SLAPFIG-2 (D-SF2-GATE=B): per-class ceiling — ghosts are
                // clicks; everything else keeps the POCKET-1 ceiling. Same
                // min(gap, window, ceiling) law otherwise.
                double len = Math.Min(
                    Math.Min(gapEnd - acc[i].beat, end - acc[i].beat),
                    ResolveSelfPocketGateCeiling(acc[i].art, tun));
                hits.Add(new PocketHit(acc[i].beat, len, acc[i].vel, acc[i].art));
            }
            return hits;
        }

        /// <summary>
        /// PHRASE-1 (D-PH-ANCHOR=A / D-PH-INDEX=A / SD-PH-2/3=A): the
        /// per-grid-index step law with the phrase ACTIVE, as a pure seam.
        /// Bar = floor(beat / beatsPerBar + eps) — METER absolute, part
        /// beat 0 anchored, integer bar lengths in part beats (the TS
        /// table's BeatsPerMeasure) though the math stays in doubles with
        /// the planner's own epsilon discipline. Slot = bar % phrase
        /// length; a substituted slot resolves its variant via
        /// <see cref="ResolvePhraseVariantIndex"/>; EVERY effective pattern
        /// (body included) indexes from its bar start — the within-bar law
        /// that keeps fills aligned. A defensive empty effective pattern
        /// yields Rest (unreachable through ResolvePhraseSubstitutions,
        /// which drops empty variants).
        /// </summary>
        public static SelfPocketStep ResolvePhraseStep(
            double beat,
            double step,
            IReadOnlyList<SelfPocketStep> body,
            double beatsPerBar,
            int phraseLengthBars,
            IReadOnlyDictionary<int, IReadOnlyList<IReadOnlyList<SelfPocketStep>>>
                barSubstitutions,
            BasslineCardConfigSO.SelfPocketVariantSelection variantSelection,
            int phraseSeed)
        {
            if (beatsPerBar <= 0 || phraseLengthBars < 1)
                return body[(int)Math.Floor(beat / step + 1e-9) % body.Count];

            int bar = (int)Math.Floor(beat / beatsPerBar + 1e-9);
            int slot = bar % phraseLengthBars;
            int phraseIndex = bar / phraseLengthBars;

            IReadOnlyList<SelfPocketStep> effective = body;
            if (barSubstitutions != null &&
                barSubstitutions.TryGetValue(slot, out var variants) &&
                variants != null && variants.Count > 0)
            {
                effective = variants[ResolvePhraseVariantIndex(
                    variantSelection, phraseSeed, phraseIndex, slot,
                    variants.Count)];
            }

            if (effective == null || effective.Count == 0)
                return SelfPocketStep.Rest;

            // D-PH-INDEX=A: within-bar index — grid points elapsed since
            // the bar started. For meters where beatsPerBar is a multiple
            // of the step (every shipped case: BeatsPerMeasure is an
            // integer and steps are 1 / 0.5 / 0.25) this is exact; the
            // floor+epsilon keeps it total for any future fractional bar.
            double barStartBeat = bar * beatsPerBar;
            int gBar = (int)Math.Floor((beat - barStartBeat) / step + 1e-9);
            if (gBar < 0) gBar = 0;
            return effective[gBar % effective.Count];
        }

        /// <summary>
        /// PHRASE-1 (SD-PH-2=A / SD-PH-3=A): the variant-selection law, as
        /// a pure seam. RoundRobin: phraseIndex % count (negative-safe).
        /// SeededMix: floor(mix01 * count) with mix01 in [0, 1) — the index
        /// is provably in range; the defensive clamp only guards FP edge
        /// noise. One variant short-circuits (both laws agree at 0).
        /// </summary>
        public static int ResolvePhraseVariantIndex(
            BasslineCardConfigSO.SelfPocketVariantSelection selection,
            int phraseSeed, int phraseIndex, int slot, int variantCount)
        {
            if (variantCount <= 1) return 0;
            if (selection ==
                BasslineCardConfigSO.SelfPocketVariantSelection.RoundRobin)
            {
                int r = phraseIndex % variantCount;
                return r < 0 ? r + variantCount : r;
            }
            int idx = (int)(PhraseMix01(phraseSeed, phraseIndex, slot, 0u)
                * variantCount);
            return idx >= variantCount ? variantCount - 1 : idx;
        }

        /// <summary>
        /// PHRASE-1 (SD-PH-1=A): pure table validation — the card's
        /// substitution list to the planner's lookup map. LOCAL
        /// degradation: a duplicate barIndex keeps the LAST entry; an
        /// out-of-range barIndex is inert; a variant with no steps is
        /// dropped; an entry left with zero variants is inert. An all-Rest
        /// variant is LEGAL (a silent break bar). Every defect appends one
        /// message to <paramref name="warnings"/> (the caller logs the
        /// batch once per Compose). Returns null when nothing usable
        /// survives — including phraseLengthBars &lt; 1, the one GLOBAL
        /// degrade (a phrase of no bars addresses no slots) — which is the
        /// caller's OFF signal (D-PH-BYTE=A).
        /// </summary>
        public static IReadOnlyDictionary<int,
                IReadOnlyList<IReadOnlyList<SelfPocketStep>>>
            ResolvePhraseSubstitutions(
                IReadOnlyList<BasslineCardConfigSO.SelfPocketBarSubstitution>
                    table,
                int phraseLengthBars,
                List<string> warnings)
        {
            if (table == null || table.Count == 0) return null;
            if (phraseLengthBars < 1)
            {
                warnings?.Add(
                    $"selfPocketPhraseLengthBars={phraseLengthBars} is " +
                    $"invalid (< 1); phrase substitutions disabled.");
                return null;
            }

            var map = new Dictionary<int,
                IReadOnlyList<IReadOnlyList<SelfPocketStep>>>();
            for (int i = 0; i < table.Count; i++)
            {
                var entry = table[i];
                if (entry == null) continue;
                if (entry.barIndex < 0 ||
                    entry.barIndex >= phraseLengthBars)
                {
                    warnings?.Add(
                        $"substitution[{i}] barIndex={entry.barIndex} is " +
                        $"outside 0..{phraseLengthBars - 1}; entry ignored.");
                    continue;
                }

                var variants = new List<IReadOnlyList<SelfPocketStep>>();
                if (entry.variants != null)
                {
                    for (int v = 0; v < entry.variants.Count; v++)
                    {
                        var steps = entry.variants[v]?.steps;
                        if (steps == null || steps.Count == 0)
                        {
                            warnings?.Add(
                                $"substitution[{i}] (bar {entry.barIndex}) " +
                                $"variant[{v}] has no steps; variant " +
                                $"dropped.");
                            continue;
                        }
                        variants.Add(steps);
                    }
                }
                if (variants.Count == 0)
                {
                    warnings?.Add(
                        $"substitution[{i}] (bar {entry.barIndex}) has no " +
                        $"usable variants; entry ignored.");
                    continue;
                }
                if (map.ContainsKey(entry.barIndex))
                {
                    warnings?.Add(
                        $"duplicate substitution for bar {entry.barIndex}; " +
                        $"the LAST entry wins.");
                }
                map[entry.barIndex] = variants;
            }
            return map.Count > 0 ? map : null;
        }

        /// <summary>
        /// PHRASE-1: dedicated phrase-substream seed. Consumed only as the
        /// KEY of the pure variant mix (PhraseMix01) — never a stream.
        /// Derivation lives composer-side this batch (calling the SAME
        /// public StableHash32) as a recorded deviation from the
        /// Resolve*-in-SongOrchestrator convention, to hold the touched
        /// file set to the verified-fresh pair; relocating it is a
        /// no-render-change refactor candidate (same string, same hash).
        /// </summary>
        public static int ResolvePhraseSeed(int trackSeed)
            => SongOrchestrator.StableHash32($"{trackSeed}|selfphrase");

        // PHRASE-1 (SD-PH-3=A): pure integer mix for variant selection —
        // the WalkMix01 idiom, deliberately DUPLICATED (avalanche and all)
        // with its own fold constants so the (phraseIndex, slot) matrix is
        // asymmetric and no other seam's byte-identity radius grows.
        private const uint PhraseIndexFold = 0xC2B2AE35u; // murmur3 fin #2
        private const uint PhraseSlotFold = 0x27D4EB2Fu;  // xxh32 prime #5

        /// <summary>Uniform double in [0, 1) for (phraseIndex, slot, salt)
        /// under the phrase substream seed. Pure, allocation-free,
        /// integer-only mixing — exactly pinnable goldens. PUBLIC per the
        /// §5.6 named-seam convention (the F-IVT-STALE record: the
        /// InternalsVisibleTo escape hatch is not relied upon).</summary>
        public static double PhraseMix01(
            int phraseSeed, int phraseIndex, int slot, uint salt)
        {
            unchecked
            {
                uint x = PhraseAvalanche((uint)phraseSeed
                    ^ ((uint)phraseIndex * PhraseIndexFold));
                x = PhraseAvalanche(x ^ ((uint)slot * PhraseSlotFold) ^ salt);
                return x / 4294967296.0; // [0, 1)
            }
        }

        // lowbias32 finalizer — the VelocityJitter/Walk constants, verbatim
        // (the idiom is shared; the instance is duplicated on purpose).
        private static uint PhraseAvalanche(uint x)
        {
            unchecked
            {
                x ^= x >> 16;
                x *= 0x7FEB352Du;
                x ^= x >> 15;
                x *= 0x846CA68Bu;
                x ^= x >> 16;
                return x;
            }
        }

        /// <summary>
        /// BASS-WALK-1: root/3rd/5th (first Min(3, chordPcs.Length) tones) stacked
        /// strictly ascending from the drawn root octave — each tone placed in the
        /// nearest octave above the previous note. Deterministic; no rng.
        /// This 2-arg form is ceiling-free (byte-identical to pre-B3 behavior;
        /// the existing WALK-1 pins run against it).
        /// </summary>
        public static NoteTheory[] BuildWalkVoicing(NoteName[] chordPcs, int rootOct)
            => BuildWalkVoicing(chordPcs, rootOct, int.MaxValue);

        /// <summary>
        /// BAJO-NIVELES-1 (Claudio, 2026-12-20: "algunas notas del bajo se escapan" with
        /// harmonic level 3): the walk tones of a chord the level ADDED. The root always
        /// stays (a chromatic passing root is the point of the ornament); of the triad's
        /// 3rd and 5th, only those in the scale. The keys carry the colour, the bass stays
        /// in the key the voice sings. Pure, no rng.
        /// </summary>
        public static NoteName[] InScaleWalkTones(NoteName[] chordPcs, NoteName[] scaleNames)
        {
            if (chordPcs == null || chordPcs.Length == 0 || scaleNames == null || scaleNames.Length == 0)
                return chordPcs;
            var scale = new HashSet<int>(scaleNames.Select(n => ((int)n) % 12));
            var kept = new List<NoteName> { chordPcs[0] };
            for (int i = 1; i < Math.Min(3, chordPcs.Length); i++)
                if (scale.Contains(((int)chordPcs[i]) % 12)) kept.Add(chordPcs[i]);
            return kept.ToArray();
        }

        /// <summary>
        /// B3 BASS-REG-1 (D-REG-3=B): ceiling-aware walk voicing. Builds the
        /// WALK-1 stack, then — while its TOP note exceeds <paramref name="ceiling"/>
        /// — rebuilds the whole stack one octave lower. A whole-voicing fold:
        /// shape, intervals, pitch-class order and strict ascent are preserved
        /// (the stacker is octave-invariant). The ceiling wins over the band
        /// floor; the only stop is the MIDI floor itself (root &gt;= 12 before a
        /// fold, so the folded root never goes below note 0). Deterministic,
        /// pure, no rng — the D-WALK-RNG=A argument is untouched.
        /// </summary>
        public static NoteTheory[] BuildWalkVoicing(
            NoteName[] chordPcs, int rootOct, int ceiling)
        {
            var notes = StackWalkVoicing(chordPcs, rootOct);
            while (notes.Length > 0 &&
                   notes[notes.Length - 1].NoteNumber > ceiling &&
                   notes[0].NoteNumber >= 12)
            {
                rootOct -= 1;
                notes = StackWalkVoicing(chordPcs, rootOct);
            }
            return notes;
        }

        /// <summary>The WALK-1 stacker verbatim (root-anchored, strictly
        /// ascending, wrapping tones lifted one octave).</summary>
        private static NoteTheory[] StackWalkVoicing(NoteName[] chordPcs, int rootOct)
        {
            int count = Math.Min(3, chordPcs.Length);
            var notes = new NoteTheory[count];
            if (count == 0) return notes;
            notes[0] = NoteTheory.Get(chordPcs[0], rootOct);
            for (int i = 1; i < count; i++)
            {
                var n = NoteTheory.Get(chordPcs[i], rootOct);
                if (n.NoteNumber <= notes[i - 1].NoteNumber)
                    n = NoteTheory.Get(chordPcs[i], rootOct + 1);
                notes[i] = n;
            }
            return notes;
        }

        /// <summary>
        /// B3 WALK-2 (D-W2-VOCAB=B / D-W2-LAST=A / D-W2-RNG=B / D-W2-REG):
        /// plans the improvised walking line for one chord event — hitCount
        /// pitches, one per engine arpeggio hit. Deterministic pure function
        /// of its arguments; ZERO rng (the variation source is a pure integer
        /// mix of (walkSeed, eventIndex, hitIndex) — the VelocityJitter
        /// idiom).
        ///
        /// Shape:
        /// - hit 0: the event root at the §2 drawn octave (the WALK-1 anchor);
        /// - middle hits: chord tones placed in the octave NEAREST to the
        ///   previous note (never the same pitch) — usually the closest such
        ///   tone, sometimes the 2nd/3rd closest (the mix decides), with
        ///   ArpeggioDown biasing equal-distance ties downward;
        /// - last hit: a chromatic (±1) or whole-step (±2) approach note into
        ///   <paramref name="nextRootPc"/> placed nearest to the previous
        ///   note — the thing that makes a walk read as a walk. The caller
        ///   passes the NEXT event's root, wrapping to the first event
        ///   (D-W2-LAST=A).
        ///
        /// Register (D-W2-REG): every planned note folds -12 while above
        /// <paramref name="ceiling"/> (per-note adaptation of D-REG-3=B; the
        /// unit here is the note — there is no voicing shape to preserve).
        /// Approach notes may dip below the §2 band floor — accepted, low is
        /// safe on a bass (B3 acta). Under a tight ceiling a fold may land on
        /// the previous pitch; the ceiling wins over variety.
        /// F-TON-WALK-DRIFT-1 (D-W2-FLOOR=B): middle-hit selection is
        /// prev-relative only and carries a negative expected drift, so over
        /// long event windows the line used to descend out of the band to the
        /// MIDI floor. Notes now also fold +12 while below
        /// <paramref name="floor"/> (ceiling wins). This CONTAINS the drift;
        /// the selection asymmetry itself is deferred (D-W2-DRIFT).
        /// </summary>
        public static NoteTheory[] BuildWalkLine(
            NoteName[] chordPcs,
            NoteName nextRootPc,
            int rootOct,
            int ceiling,
            int hitCount,
            bool descendBias,
            int walkSeed,
            int eventIndex,
            int floor = int.MinValue,
            int bandLow = int.MinValue,
            int bandHigh = int.MinValue)
        {
            if (hitCount <= 0 || chordPcs == null || chordPcs.Length == 0)
                return Array.Empty<NoteTheory>();

            var line = new NoteTheory[hitCount];
            line[0] = FoldIntoRegister(
                NoteTheory.Get(chordPcs[0], rootOct).NoteNumber, ceiling, floor);
            if (hitCount == 1) return line;

            // Middle hits: chord tones near the previous note.
            var cands = new List<int>(chordPcs.Length);
            for (int k = 1; k <= hitCount - 2; k++)
            {
                int prev = line[k - 1].NoteNumber;
                cands.Clear();
                for (int i = 0; i < chordPcs.Length; i++)
                {
                    int n = NearestPitch(chordPcs[i], prev);
                    if (n != prev && n >= 0 && n <= 127) cands.Add(n);
                }
                if (cands.Count == 0)
                {
                    // Degenerate voicing (every pc lands on prev): hold.
                    line[k] = line[k - 1];
                    continue;
                }

                bool preferUp = !descendBias;
                cands.Sort((a, b) =>
                {
                    int da = Math.Abs(a - prev), db = Math.Abs(b - prev);
                    if (da != db) return da - db;
                    bool aUp = a > prev, bUp = b > prev;
                    if (aUp != bUp) return aUp == preferUp ? -1 : 1;
                    return a - b; // deterministic total order
                });

                double r = WalkMix01(walkSeed, eventIndex, k, 0u);

                // MGP-D-W2-DRIFT (D-W2-PULL): direction-aware register
                // restoring force. The candidate ORDER is untouched — chord-
                // tone membership, the never-re-strike rule and the distance
                // ordering all stand; only the PROBABILITY of taking the near
                // vs the far candidate shifts, in proportion to how far prev
                // has drifted from the band centre.
                //
                // Why thresholds and NOT the order: with a 2-candidate set the
                // distance sort already puts the near tone first, and the near
                // tone is usually the one heading home — so re-ordering is a
                // measured no-op (61.7% -> 58.3% sub-band time). The drift
                // lives in indices 1 and 2, which COLLAPSE onto the single far
                // candidate — usually the descending one — 45% of the time.
                // That collapse is an unexamined consequence of writing
                // 0.55/0.30/0.15 for 3-candidate chords; this redistributes
                // its weight instead of re-pinning the mix.
                double t0 = 0.55, t1 = 0.85;
                if (WalkPullMax > 0.0 &&
                    bandLow > int.MinValue && bandHigh > bandLow)
                {
                    double centre = (bandLow + bandHigh) * 0.5;
                    double half = (bandHigh - bandLow) * 0.5;
                    double pull = (centre - prev) / half;   // + => home is UP
                    if (pull > 1.0) pull = 1.0;
                    if (pull < -1.0) pull = -1.0;

                    double shift = Math.Abs(pull) * WalkPullMax;
                    bool nearIsUp = cands[0] > prev;
                    if ((pull > 0.0) == nearIsUp)
                    {
                        t0 = Math.Min(0.98, t0 + shift);
                        t1 = Math.Max(t0, Math.Min(0.99, t1 + shift));
                    }
                    else
                    {
                        t0 = Math.Max(0.02, t0 - shift);
                        t1 = Math.Max(t0, t1 - shift);
                    }
                }

                int idx = r < t0 ? 0 : (r < t1 ? 1 : 2);
                if (idx > cands.Count - 1) idx = cands.Count - 1;
                line[k] = FoldIntoRegister(cands[idx], ceiling, floor);
            }

            // Last hit: approach note into the next event's root.
            int prevN = line[hitCount - 2].NoteNumber;
            int target = NearestPitch(nextRootPc, prevN);
            double r2 = WalkMix01(walkSeed, eventIndex, hitCount - 1, 1u);
            int offset = r2 < 0.35 ? -1 : r2 < 0.70 ? +1 : r2 < 0.85 ? -2 : +2;
            int approach = target + offset;
            if (approach == prevN) approach = target - offset; // never re-strike
            if (approach < 0) approach = target + Math.Abs(offset);   // MIDI floor
            if (approach > 127) approach = target - Math.Abs(offset); // MIDI top
            line[hitCount - 1] = FoldIntoRegister(approach, ceiling, floor);
            return line;
        }

        /// <summary>B3 WALK-2: the pitch of class <paramref name="pc"/>
        /// closest to <paramref name="reference"/> (ties break LOW — it is a
        /// bass). Pure; may return a value below 0 for references near the
        /// MIDI floor, which callers filter or clamp.</summary>
        public static int NearestPitch(NoteName pc, int reference)
        {
            int rel = ((reference - (int)pc) % 12 + 12) % 12;
            int below = reference - rel;
            int above = below + 12;
            return (reference - below <= above - reference) ? below : above;
        }

        /// <summary>
        /// B3 WALK-2 (D-W2-REG + D-W2-FLOOR=B): two-sided per-note register
        /// fold. -12 while above <paramref name="ceiling"/> (verbatim WALK-2
        /// behaviour), then +12 while below <paramref name="floor"/> — the
        /// F-TON-WALK-DRIFT-1 containment. Folding is octave-wise, so pitch
        /// class, chord-tone membership and approach intervals are invariant.
        ///
        /// The CEILING WINS: the up-fold never lifts a note above the ceiling,
        /// so a degenerate asset (floor >= ceiling) degrades to the old
        /// ceiling-only behaviour rather than oscillating. floor ==
        /// int.MinValue disables the up-fold entirely (byte-identical to
        /// pre-fix WALK-2 — the default for callers that do not pass one).
        /// Total.
        /// </summary>
        private static NoteTheory FoldIntoRegister(
            int noteNumber, int ceiling, int floor)
        {
            while (noteNumber > ceiling && noteNumber - 12 >= 0) noteNumber -= 12;
            while (noteNumber < floor &&
                   noteNumber + 12 <= 127 &&
                   noteNumber + 12 <= ceiling) noteNumber += 12;
            if (noteNumber < 0) noteNumber = 0;
            if (noteNumber > 127) noteNumber = 127;
            return NoteTheory.Get((SevenBitNumber)noteNumber);
        }


        /// <summary>
        /// MGP-D-W2-DRIFT (D-LOWSCOPE=C): octave-wise lift of a note falling
        /// below the instrument's authored PHYSICAL low limit. Octave-wise, so
        /// pitch class, chord-tone membership and approach intervals are all
        /// invariant. The CEILING WINS, so a degenerate asset
        /// (lowestNote > ceiling) cannot push a note through it. A lowestNote
        /// of 0 or less (the sentinel) is a hard no-op — that is what keeps
        /// every existing asset, and the smoke anchor, byte-stable.
        /// </summary>
        private static NoteTheory LiftToPlayable(
            NoteTheory note, int lowestNote, int ceiling)
        {
            if (lowestNote <= 0) return note;
            int n = note.NoteNumber;
            while (n < lowestNote && n + 12 <= 127 && n + 12 <= ceiling)
                n += 12;
            return n == note.NoteNumber
                ? note
                : NoteTheory.Get((SevenBitNumber)n);
        }

        // B3 WALK-2 (D-W2-RNG=B): pure integer mix, the VelocityJitter idiom
        // (lowbias32 finalizer; distinct odd fold constants so the
        // (event, hit) matrix is not symmetric). Deliberately DUPLICATED
        // rather than exposing VelocityJitter's private helper: the struct's
        // byte-identity radius stays zero.
        private const uint WalkEventFold = 0x9E3779B9u; // golden ratio
        private const uint WalkHitFold = 0x85EBCA6Bu;   // murmur3 finalizer


        /// <summary>MGP-D-W2-DRIFT (D-W2-PULL): maximum threshold shift at the
        /// band edge. 0.0 disables the pull entirely — the kill switch, and
        /// byte-identical to containment-only WALK-2. Tuned against the
        /// Slap Bass 2 / Lydian-C / 6-8 / 48-hit cell: 0.30 removes 92% of the
        /// sub-band time on TRIADS at a cost of ~1 distinct pitch per window;
        /// on SEVENTHS the gain is roughly half that (the wider candidate set
        /// dilutes the shift) — see §3.6bis. Above 0.45 the line flattens
        /// toward a two-note pendulum. Compile-time on purpose: it does not
        /// become an authored knob until a second instrument needs a different
        /// value.</summary>
        private const double WalkPullMax = 0.30;

        /// <summary>Uniform double in [0, 1) for (event, hit, salt) under the
        /// walk substream seed. Pure, allocation-free, runtime-stable
        /// (integer-only mixing — exactly pinnable goldens).</summary>
        internal static double WalkMix01(
            int walkSeed, int eventIndex, int hitIndex, uint salt)
        {
            unchecked
            {
                uint x = WalkAvalanche((uint)walkSeed
                    ^ ((uint)eventIndex * WalkEventFold));
                x = WalkAvalanche(x ^ ((uint)hitIndex * WalkHitFold) ^ salt);
                return x / 4294967296.0; // [0, 1)
            }
        }

        // lowbias32 finalizer (Bret Mulvey / H. Wellons) — the VelocityJitter
        // constants, verbatim.
        private static uint WalkAvalanche(uint x)
        {
            unchecked
            {
                x ^= x >> 16;
                x *= 0x7FEB352Du;
                x ^= x >> 15;
                x *= 0x846CA68Bu;
                x ^= x >> 16;
                return x;
            }
        }

        /// <summary>
        /// B3 BASS-REG-1 (D-REG-4=B / D-REG-1=C): the §2 octave band, as a
        /// pure seam (the ResolveArticulation idiom). Two octaves in DryWetMidi
        /// terms — <c>octaveMin-1 .. min(octaveMin, octaveMax-1)</c> — where
        /// the -1 is the authored→DryWetMidi octave CONVERSION (the same one
        /// behind chord/melody's <c>octaveMin-1 .. octaveMax-1</c>), so in
        /// authored octaves the band reads <c>octaveMin .. octaveMin+1</c>,
        /// ceiling-capped. The outer Max collapses a degenerate asset
        /// (octaveMax &lt;= octaveMin) to a single octave; it never inverts.
        /// </summary>
        public static (int minOct, int maxOct) ResolveOctaveBand(
            int octaveMin, int octaveMax)
        {
            int minOct = Math.Max(0, octaveMin - 1);
            int maxOct = Math.Max(minOct, Math.Min(octaveMin, octaveMax - 1));
            return (minOct, maxOct);
        }

        /// <summary>
        /// B3 (D-REG-1=C): the hard emission ceiling as a MIDI note number —
        /// B at the top of the declared register (authored octave
        /// <paramref name="octaveMax"/> = DryWetMidi octave octaveMax-1, note
        /// number octaveMax*12 + 11), clamped to the MIDI range.
        /// </summary>
        public static int ResolveRegisterCeiling(int octaveMax)
            => Math.Min(127, octaveMax * 12 + 11);

        /// <summary>
        /// MGP-BASS-PALETTE-1: picks the variant a palette card plays, as a pure
        /// seam. Candidates: entries with a config (not the card itself), weight
        /// &gt; 0 and, when <paramref name="level"/> &gt;= 0, that level. level &lt; 0
        /// (every level) draws on the SONG seed — one variant per song; a level
        /// draws on the TRACK seed — one per loop (D-BASS-DRAW). One draw on the
        /// dedicated "|bassvariant" stream; ctx.rng is never touched. No
        /// candidate => the card itself (variant null).
        /// </summary>
        public static BasslineCardConfigSO ResolveBassVariant(
            BasslineCardConfigSO card, int level, int songSeed, int trackSeed,
            out BasslineCardConfigSO.BassVariant picked, out bool perSong)
        {
            picked = null;
            perSong = level < 0;
            if (card?.variants == null || card.variants.Count == 0) return card;
            var pool = card.variants
                .Where(v => v != null && v.config != null && v.config != card && v.weight > 0f &&
                            (level < 0 || (int)v.level == level))
                .ToList();
            if (pool.Count == 0) return card;
            double total = pool.Sum(v => (double)v.weight);
            double r = new System.Random(SongOrchestrator.ResolveBassVariantSeed(
                perSong ? songSeed : trackSeed)).NextDouble() * total;
            foreach (var v in pool)
            {
                r -= v.weight;
                if (r < 0) { picked = v; return v.config; }
            }
            picked = pool[pool.Count - 1];
            return picked.config;
        }

        /// <summary>
        /// MGP-BASS-DEGREES-1 (D-BASS-CARDS=B): the DegreeCycle line, as a
        /// pure seam. Hit k plays cycle[k % n] above the root at rootOct
        /// (Third / Fifth / Seventh from the chord's own tones; Fifth = +7 and
        /// Seventh = +10 when the chord lacks them; Sixth = +9; Octave = +12;
        /// FifthBelow = Fifth - 12). With approach and at least 2 hits, the
        /// last hit is a half step below the next root placed nearest to this
        /// root (above it near the MIDI floor). Every note above the ceiling
        /// folds down an octave. No rng.
        /// </summary>
        public static NoteTheory[] BuildDegreeCycleLine(
            NoteName[] chordPcs, NoteName nextRootPc, int rootOct, int ceiling,
            int hitCount, IReadOnlyList<BassCycleDegree> cycle, bool approach)
        {
            var line = new NoteTheory[Math.Max(0, hitCount)];
            if (hitCount <= 0 || chordPcs == null || chordPcs.Length == 0) return line;
            int root = NoteTheory.Get(chordPcs[0], rootOct).NoteNumber;
            int Iv(int i, int fallback) => i < chordPcs.Length
                ? (((int)chordPcs[i] - (int)chordPcs[0]) % 12 + 12) % 12 : fallback;
            int Off(BassCycleDegree d)
            {
                switch (d)
                {
                    case BassCycleDegree.Third: return Iv(1, 4);
                    case BassCycleDegree.Fifth: return Iv(2, 7);
                    case BassCycleDegree.Octave: return 12;
                    case BassCycleDegree.Sixth: return 9;
                    case BassCycleDegree.Seventh: return Iv(3, 10);
                    case BassCycleDegree.FifthBelow: return Iv(2, 7) - 12;
                    default: return 0;
                }
            }
            int Fit(int m)
            {
                while (m > ceiling && m - 12 >= 0) m -= 12;
                while (m < 0) m += 12;
                return Math.Min(m, 127);
            }
            int count = cycle != null ? cycle.Count : 0;
            for (int k = 0; k < hitCount; k++)
                line[k] = NoteTheory.Get((SevenBitNumber)Fit(root + (count > 0 ? Off(cycle[k % count]) : 0)));
            if (approach && hitCount >= 2)
            {
                int d = (((int)nextRootPc - (int)chordPcs[0]) % 12 + 12) % 12;
                if (d > 6) d -= 12;
                int target = root + d;
                int a = target - 1 >= 12 ? target - 1 : target + 1;
                line[hitCount - 1] = NoteTheory.Get((SevenBitNumber)Fit(a));
            }
            return line;
        }

        /// <summary>
        /// MGP-BAND-CONNECTION-4 (R4-3): the answer's echo notes through
        /// <see cref="RealizeSlapPhrase"/>. The first note of each bar opens a
        /// phrase; a note an octave or more above its chord's root is a pop. The
        /// card's notes (src ≥ 0) pass through. Pure (hashes of the phrase seed).
        /// </summary>
        public static List<BassAnswerPlanner.BNote> SlapTheEcho(
            List<BassAnswerPlanner.BNote> answered, List<BassAnswerPlanner.Chord> chords,
            int beatsPerBar, uint seed, BasslineCardConfigSO card)
        {
            var result = new List<BassAnswerPlanner.BNote>();
            var echo = new List<BassPhrasePlanner.Note>();
            int bpbE = Math.Max(1, beatsPerBar), lastBar = -1;
            foreach (var n in answered.OrderBy(x => x.s))
            {
                if (n.src >= 0) { result.Add(n); continue; }
                int root = n.m;
                if (chords != null)
                    foreach (var c in chords) if (c.start <= n.s + BassAnswerPlanner.Eps) root = c.root;
                int bar = (int)Math.Floor(n.s / bpbE + BassAnswerPlanner.Eps);
                echo.Add(new BassPhrasePlanner.Note
                {
                    start = n.s, dur = n.d, velocity = n.v, midi = n.m, dead = n.dead,
                    first = bar != lastBar,
                    degree = n.m - root >= 12 ? BassPhrasePlanner.Degree.Octave : BassPhrasePlanner.Degree.Root,
                    template = "echo",
                });
                lastBar = bar;
            }
            if (echo.Count == 0) return answered;
            var slapped = RealizeSlapPhrase(echo, seed, SelfPocketTuning.FromCard(card),
                card.pocketSlapBoost, card.pocketPopBoost, out _, out _);
            foreach (var n in slapped)
                result.Add(new BassAnswerPlanner.BNote
                { s = n.start, d = n.dur, m = n.midi, v = n.velocity, dead = n.dead, ans = true });
            return result;
        }

        /// <summary>
        /// MGP-BASS-PHRASE-SLAP-1 (D-SLAP-VAR=C): plays planned phrase notes
        /// with the slap vocabulary, as a pure seam AFTER the planner (which
        /// stays bit-identical to the Music Lab JS). Laws:
        /// <list type="bullet">
        /// <item>Class: Octave / Sixth / Flat7 = POP (velocity + popBoost);
        /// Root / Fifth / Approach = SLAP (+ slapBoost). Both gated at
        /// PocketMaxGateBeats. The planner's dead notes pass through.</item>
        /// <item>Octave pop: an Approach within one beat of its phrase's first
        /// note becomes the octave of that first note with p = 0.6 (the
        /// four-on-the-floor case: every phrase is F3 = root + approach).
        /// A first note followed by at least 3/4 beat of silence gets an
        /// inserted octave pop on +0.5 (or +0.75 on 1 in 4) with p = 0.7.</item>
        /// <item>Ghost: before any octave pop, a 16th earlier, with p = 0.35
        /// (card ghost factor and gate). The slap is cut before the next hit.</item>
        /// </list>
        /// Decisions are pure hashes of (phrase seed, tick, salt): same seed,
        /// same take; no stream is read. The composer's ceiling fold may fold
        /// a pop back onto its root (the ResolvePopNote degrade).
        /// </summary>
        public static List<BassPhrasePlanner.Note> RealizeSlapPhrase(
            IReadOnlyList<BassPhrasePlanner.Note> planned, uint seed,
            SelfPocketTuning tuning, int slapBoost, int popBoost,
            out int pops, out int ghosts)
        {
            int nPops = 0, nGhosts = 0;
            var result = new List<BassPhrasePlanner.Note>();
            if (planned == null) { pops = 0; ghosts = 0; return result; }
            var ordered = planned.OrderBy(n => n.start).ToList();
            int Tk(double t) => (int)Math.Floor(t * 96 + 0.5);
            double U(double t, int salt) => BassPhrasePlanner.H3(seed, Tk(t), salt) / 4294967296.0;
            const double eps = 1e-6;
            int firstIdx = -1;          // index in result of the current phrase's first note
            int firstPlannedVel = 0;

            void AddOctavePop(double at, double dur, string tpl)
            {
                var first = result[firstIdx];
                bool ghost = U(at, 12) < 0.35 && at - 0.25 > first.start + eps;
                double cut = ghost ? at - 0.25 : at;
                if (first.start + first.dur > cut - 0.02)
                {
                    first.dur = Math.Max(0.05, cut - first.start - 0.02);
                    result[firstIdx] = first;
                }
                if (ghost)
                {
                    result.Add(new BassPhrasePlanner.Note
                    {
                        start = at - 0.25, dur = Math.Min(tuning.ghostGateBeats, 0.2),
                        velocity = Mathf.Clamp(Mathf.RoundToInt(firstPlannedVel * tuning.ghost), 1, 127),
                        midi = first.midi, degree = BassPhrasePlanner.Degree.Root,
                        template = tpl + "+g", eventIndex = first.eventIndex, anchor = first.anchor,
                    });
                    nGhosts++;
                }
                result.Add(new BassPhrasePlanner.Note
                {
                    start = at, dur = dur,
                    velocity = Mathf.Clamp(firstPlannedVel - 4 + popBoost, 1, 127),
                    midi = first.midi + 12, degree = BassPhrasePlanner.Degree.Octave,
                    template = tpl + "+p", eventIndex = first.eventIndex, anchor = first.anchor,
                });
                nPops++;
            }

            for (int i = 0; i < ordered.Count; i++)
            {
                var n = ordered[i];
                if (n.dead) { result.Add(n); continue; }

                if (!n.first && firstIdx >= 0 &&
                    n.degree == BassPhrasePlanner.Degree.Approach &&
                    n.start - result[firstIdx].start <= 1.0 + eps &&
                    U(n.start, 14) < 0.6)
                {
                    AddOctavePop(n.start, Math.Min(n.dur, 0.25), n.template);
                    continue;
                }

                bool pop = n.degree == BassPhrasePlanner.Degree.Octave ||
                           n.degree == BassPhrasePlanner.Degree.Sixth ||
                           n.degree == BassPhrasePlanner.Degree.Flat7;
                int plannedVel = n.velocity;
                n.velocity = Mathf.Clamp(n.velocity + (pop ? popBoost : slapBoost), 1, 127);
                n.dur = Math.Min(n.dur, PocketMaxGateBeats);
                if (pop) nPops++;
                result.Add(n);
                if (!n.first) continue;

                firstIdx = result.Count - 1;
                firstPlannedVel = plannedVel;
                if (pop) continue;
                double next = double.MaxValue;
                for (int j = i + 1; j < ordered.Count; j++)
                    if (!ordered[j].dead && ordered[j].start > n.start + eps) { next = ordered[j].start; break; }
                if (next == double.MaxValue) continue;   // never past the part end
                if (next - n.start < 0.75 - eps || U(n.start, 11) >= 0.7) continue;
                double at = n.start + (U(n.start, 13) < 0.25 && next - n.start >= 1.0 - eps ? 0.75 : 0.5);
                double popDur = Math.Min(0.25, next - at - 0.0625);
                if (popDur >= 0.05) AddOctavePop(at, popDur, n.template);
            }
            pops = nPops; ghosts = nGhosts;
            return result.OrderBy(x => x.start).ToList();
        }

        /// <summary>
        /// B3 (D-REG-2=B): pop pitch resolution, as a pure seam. The pop is
        /// the selected note +12 when that fits the ceiling (and the MIDI
        /// range — also closes a latent out-of-range Get for extreme assets);
        /// otherwise it FOLDS back onto the selected note. Only the pitch
        /// folds: pop classification, boosts, pop-wins dedupe and the gate are
        /// decided upstream and untouched.
        /// </summary>
        public static NoteTheory ResolvePopNote(NoteName pc, int oct, int ceiling)
        {
            var selected = NoteTheory.Get(pc, oct);
            int popNumber = selected.NoteNumber + 12;
            return (popNumber > ceiling || popNumber > 127)
                ? selected
                : NoteTheory.Get(pc, oct + 1);
        }

        /// <summary>
        /// CA-F2 articulation resolution (internal test seam, mirroring the
        /// ChordTrackComposer card-resolve pattern). SD-F2-4=A: the selection is
        /// a persistent field on <see cref="BasslineCardConfigSO"/> in the
        /// track's Style slot (D-EXP1=A). SD-F2-5=A: any other bundle type in
        /// the slot (including BackingCardConfigSO) resolves to the defaults, so
        /// an unset bass track is bit-identical regardless of what the backing
        /// track selects.
        /// </summary>
        public static (ChordExpressionType expression, ArpeggioRate rate)
            ResolveArticulation(SongConfig.PartConfig.TrackConfig cfg)
        {
            var style = cfg?.Parameters?.Style as BasslineCardConfigSO;
            return style != null
                ? (style.chordExpression, style.arpeggioRate)
                : (ChordExpressionType.Block, ArpeggioRate.Eighth);
        }

        private static void ForceAllChannel(MidiFile file, int channel)
        {
            foreach (var ev in file.GetTrackChunks().SelectMany(c => c.Events))
                if (ev is ChannelEvent ce) ce.Channel = (FourBitNumber)channel;
        }

        private static void StampBankAndPatch(MidiFile file, MIDIInstrumentSO inst, int channel)
        {
            var chunk = file.GetTrackChunks().FirstOrDefault();
            if (chunk == null)
            {
                chunk = new TrackChunk();
                file.Chunks.Add(chunk);
            }

            if (!int.TryParse(inst.BankName?.Trim(), out var bank))
            {
                Debug.LogWarning($"[BassTrackComposer] Instrument bank is not numeric: '{inst.BankName}', fallback to 0");
                bank = 0;
            }

            chunk.Events.Insert(0, new ControlChangeEvent((SevenBitNumber)0, (SevenBitNumber)bank)
            { Channel = (FourBitNumber)channel, DeltaTime = 0 });

            chunk.Events.Insert(1, new ControlChangeEvent((SevenBitNumber)32, (SevenBitNumber)0)
            { Channel = (FourBitNumber)channel, DeltaTime = 0 });

            chunk.Events.Insert(2, new ProgramChangeEvent((SevenBitNumber)inst.PatchIndex)
            { Channel = (FourBitNumber)channel, DeltaTime = 1 });
        }
    }
}