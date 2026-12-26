using Melanchall.DryWetMidi.Standards;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// Bassline authoring bundle (CA-F2, SD-F2-4=A). Fills the TrackStyleBundles
    /// §4.1 "Bassline (TBD)" row. Resolved by BassTrackComposer from the track's
    /// Style slot, mirroring the ChordTrackComposer / BackingCardConfigSO pattern.
    ///
    /// SD-F2-5=A: the bass articulation is fully independent of the backing
    /// card — a bass track with no BasslineCardConfigSO in its Style slot always
    /// renders Block, regardless of what the backing track selects.
    ///
    /// MGP-ALWTTT-BASS-BEND-1 (D-BEND-DEG=A): the HammerOn/PullOff interval
    /// fields moved from SEMITONES to SCALE DEGREES (hammerOffsetDegrees /
    /// pullOffsetDegrees, defaults +1/-1) — the tonality decides each step's
    /// size. Renamed pre-production with [FormerlySerializedAs]; no shipped
    /// assets carried the old fields.
    ///
    /// See runtime/SSoT_Composer_Bass_Track.md.
    ///
    /// MGP-ALWTTT-BASS-PHRASE-1 (D-PH-SURF=D / D-PH-FILL=C): the SelfPocket
    /// PHRASE surface — an authored phrase length plus a bar-substitution
    /// table (bar slot -> one or more pattern variants) that lets the figure
    /// breathe across bars: body bars cycle selfPocketPattern; substituted
    /// slots (canonically the last bar of the phrase) play their own
    /// pattern. The table being empty is the single OFF gate (D-PH-BYTE=A):
    /// every other phrase field is inert until at least one substitution
    /// exists, so cards serialized before this batch render byte-identical.
    /// </summary>
    [CreateAssetMenu(menuName = "MidiGenPlay/TrackConfigs/BasslineCardConfig")]
    public class BasslineCardConfigSO : TrackStyleBundleSO, ISerializationCallbackReceiver
    {
        [Header("Chord Expression (Tier 1 articulation)")]
        [Tooltip("Rhythmic articulation applied over the bass line for the whole " +
                 "render (CA-F2, D-EXP1=A: persistent card-level selection, not a " +
                 "transient hint). Figures apply to the per-event selected note " +
                 "(SD-F2-2=A): on a monophonic line ArpeggioUp/Down become a " +
                 "repeated-note pulse at the arpeggio rate. Block (default) = one " +
                 "sustained note per chord event, bit-identical to legacy output. " +
                 "See runtime/SSoT_Composer_Bass_Track.md.")]
        public ChordExpressionType chordExpression = ChordExpressionType.Block;

        [Tooltip("Note rate for ArpeggioUp / ArpeggioDown (repeated-note pulse on " +
                 "a monophonic line); ignored by all other expressions. Eighth " +
                 "(default) = two hits per beat, built on the Part's beat span " +
                 "(meter authority), independent of the asset grid.")]
        public ArpeggioRate arpeggioRate = ArpeggioRate.Eighth;

        [Tooltip("CA-V1 (D-V1-BASS=B). Probability of re-rolling the figure and " +
                 "the rate on each chord event when the corresponding Random " +
                 "sentinel is selected. 1 = fresh roll per chord event; 0 = one " +
                 "choice for the whole render (per-loop variety comes from the " +
                 "host's per-render seed). Inert otherwise.")]
        [Range(0f, 1f)]
        public float randomRerollChance = 1f;

        [Tooltip("CA-V1 (D-V1-BASS=B). Optional weighted roll pool, consumed only " +
                 "when Chord Expression = Random. Empty = uniform over the six " +
                 "Tier-1 figures. NOTE for a monophonic line: ArpeggioUp and " +
                 "ArpeggioDown are indistinguishable (SD-F2-2=A), so the uniform " +
                 "pool gives the repeated-note pulse double weight — use this " +
                 "list to rebalance.")]
        public List<ChordExpressionWeight> randomFigureWeights =
            new List<ChordExpressionWeight>();

        [Tooltip("MGP-ARTIC-SCHED-3 (D-SCHED-BASS=B). How the rolled figures are " +
                 "laid over the bars, same semantics and same bar-0 anchor as the " +
                 "backing card: PerEvent (default, byte-identical), HoldThenTurn, " +
                 "AlternateBars, or Random (PerEvent / HoldThenTurn per render). " +
                 "Equal phrase bars on bass and backing = both turn on the same bar. " +
                 "Ignored unless chordExpression = Random; pocketed and Phrases " +
                 "events take the figure of the bar they start in (walks split).")]
        public ArticulationSchedule articulationSchedule = ArticulationSchedule.PerEvent;

        [Tooltip("MGP-ARTIC-SCHED-3. Phrase length in bars for HoldThenTurn (minimum 2).")]
        [Min(2)]
        public int articulationPhraseBars = 4;

        [Tooltip("MGP-ARTIC-SCHED-3. Block length in bars for AlternateBars " +
                 "(1 = ABAB, 2 = AABB). Minimum 1.")]
        [Min(1)]
        public int articulationAlternateEvery = 1;

        [Tooltip("CA-V1 seeded per-hit velocity jitter, in MIDI velocity units " +
                 "(uniform in [-n, +n], clamped 1..127). 0 (default) = exact " +
                 "legacy velocities. Independent of the backing card's value.")]
        [Range(0, 32)]
        public int velocityJitter = 0;

        /// <summary>
        /// BASS-WALK-1 (D-WALK-SURF=A). Bass-only interpretation of the arpeggio
        /// figures. Append-only; values serialized, never renumbered.
        /// </summary>
        public enum BassArpeggioToneMode
        {
            RepeatedNote = 0,   // SD-F2-2=A legacy: pulse on the selected note
            ChordToneWalk = 1,  // BASS-WALK-1: cycle root/3rd/5th
            ImprovisedWalk = 2, // B3 WALK-2: seeded walking line w/ approach notes
            DegreeCycle = 3,    // MGP-BASS-DEGREES-1: the card's degree list, one per hit
        }

        /// <summary>MGP-BASS-DEGREES-1 (D-BASS-CARDS=B): one step of the
        /// DegreeCycle list, relative to the chord root. Append-only.</summary>
        public enum BassCycleDegree
        {
            Root = 0,
            Third = 1,      // the chord's 3rd (major or minor, from its quality)
            Fifth = 2,      // the chord's 5th (perfect 5th if the chord has none)
            Octave = 3,     // root + 12
            Sixth = 4,      // major 6th above the root
            Seventh = 5,    // the chord's 7th, or a minor 7th if it has none
            FifthBelow = 6, // the 5th an octave down (the country / polka bass)
        }

        [Tooltip("BASS-WALK-1 / B3 WALK-2. How ArpeggioUp/Down read a " +
         "monophonic line. RepeatedNote (default) = legacy pulse on the " +
         "selected note, bit-identical to CA-V1 output. ChordToneWalk = " +
         "cycle root/3rd/5th stacked ascending from the drawn bass octave. " +
         "ImprovisedWalk = a seeded walking line with bar-to-bar variation: " +
         "root anchor, chord-tone middles near the previous note, and a " +
         "chromatic/whole-step approach note into the NEXT chord's root " +
         "(wrapping to the first event) — rhythm, accents and jitter are " +
         "exactly the arpeggio's; ArpeggioDown biases contour ties downward. " +
         "Variation comes from a dedicated seed substream (same seed = same " +
         "line). Ignored by all non-arpeggio figures and bypassed on " +
         "pocketed events.")]
        public BassArpeggioToneMode arpeggioToneMode = BassArpeggioToneMode.RepeatedNote;

        [Tooltip("MGP-BASS-DEGREES-1. DegreeCycle only: the degrees played, one " +
                 "per arpeggio hit, cycled from each chord's start (Root Fifth " +
                 "Octave Fifth = the classic root-fifth-octave). Rhythm, accents " +
                 "and jitter are the arpeggio's (figure + Arpeggio Rate). Notes " +
                 "above the register ceiling fold down an octave. Empty = Root.")]
        public List<BassCycleDegree> degreeCycle = new List<BassCycleDegree>
        {
            BassCycleDegree.Root, BassCycleDegree.Fifth,
            BassCycleDegree.Octave, BassCycleDegree.Fifth,
        };

        [Tooltip("MGP-BASS-DEGREES-1. DegreeCycle only: the LAST hit of each " +
                 "chord becomes a half-step approach into the next chord's root " +
                 "(from below; from above near the MIDI floor). Same chord " +
                 "next = no approach.")]
        public bool degreeCycleApproach = false;

        /// <summary>
        /// MGP-ALWTTT-BASS-POCKET-1 (D-PKT-WHAT=SlapPocket). Opt-in coupling of
        /// the bass line to the resolved Rhythm pattern. Append-only; values
        /// serialized, never renumbered.
        /// </summary>
        public enum PocketCouplingMode
        {
            Off = 0,        // decoupled: figures/walk as before, bit-identical
            SlapPocket = 1, // kick→slap (selected note), snare→pop (+12)
            // MGP-ALWTTT-BASS-SLAPFIG-1 (D-SFIG-SURF=A): AUTONOMOUS slap/pop
            // figure over the shared progression — the card's own cycled
            // pattern is the hit source, ZERO reads of the Rhythm track
            // (never wakes the ALWTTT boundary §8.4 consumer-side hash duty).
            SelfPocket = 2,
        }

        [Header("Pocket Coupling (MGP-ALWTTT-BASS-POCKET-1)")]
        [Tooltip("Opt-in coupling to the Rhythm track's resolved pattern. " +
                 "Off (default) = decoupled, bit-identical to previous output. " +
                 "SlapPocket = per chord event, if the drummer's resolved GRID " +
                 "pattern has kick/snare onsets inside the event window, the " +
                 "bass replaces its figure there with slap hits on the kick " +
                 "onsets (the event's selected note) and pop hits on the snare " +
                 "onsets (same note one octave up), at the drum step's " +
                 "velocity, short percussive gate. Windows without onsets — " +
                 "and renders without a published source (no Rhythm track in " +
                 "the part, Rhythm composed AFTER the bass in track-list " +
                 "order, or a procedural/legacy rhythm path) — fall back to " +
                 "the decoupled figure: warn at most, never an error, never " +
                 "silence. The slap/pop TIMBRE comes from the bass patch " +
                 "(e.g. GM Slap Bass 1/2 on the MIDIInstrumentSO) — this mode " +
                 "shapes timing, register and dynamics only. " +
                 "SelfPocket (MGP-ALWTTT-BASS-SLAPFIG-1) = an AUTONOMOUS " +
                 "slap/pop figure that follows the shared progression using " +
                 "the card's own cycled pattern (Self Pocket section below) " +
                 "— no Rhythm track needed, zero cross-track reads, " +
                 "deterministic with no rng; same pop (+12, ceiling-folded), " +
                 "gate and timbre rules as SlapPocket.")]
        public PocketCouplingMode pocketMode = PocketCouplingMode.Off;

        [Tooltip("MGP-ALWTTT-BASS-POCKET-2 (D-PKT-VEL2=B). Additive velocity " +
                 "offset for SLAP hits, applied to the drum step's resolved " +
                 "velocity before the final 1..127 clamp. 0 (default) = exact " +
                 "POCKET-1 dynamics (byte-identical). Use to rebalance the bass " +
                 "against a soft- or hot-authored drum pattern without touching " +
                 "the pattern itself. Inert when pocketMode = Off or when the " +
                 "event window falls back to the decoupled figure.")]
        [Range(-64, 64)]
        public int pocketSlapBoost = 0;

        [Tooltip("MGP-ALWTTT-BASS-POCKET-2 (D-PKT-VEL2=B). Additive velocity " +
                 "offset for POP hits (same clamp rule as pocketSlapBoost). " +
                 "0 (default) = byte-identical to POCKET-1. Independent of the " +
                 "slap boost — pops read weaker than slaps at equal drum " +
                 "velocity, so a positive pop-only boost is the typical fix.")]
        [Range(-64, 64)]
        public int pocketPopBoost = 0;

        [Tooltip("MGP-ALWTTT-BASS-POCKET-2 (D-PKT-LANES2=C). Off (default) = " +
                 "the built-in v1 trigger families (slap: AcousticBassDrum, " +
                 "BassDrum1; pop: AcousticSnare, ElectricSnare; SideStick " +
                 "excluded) — byte-identical to POCKET-1, and the state every " +
                 "pre-POCKET-2 asset deserializes into. On = the two lane " +
                 "lists below REPLACE the families entirely: an empty list " +
                 "disables that trigger class (e.g. pop-only pocket), and a " +
                 "lane present in BOTH lists classifies as pop (consistent " +
                 "with the same-beat pop-wins rule).")]
        public bool pocketCustomLanes = false;

        [Tooltip("MGP-ALWTTT-BASS-POCKET-2. Semantic lanes that trigger SLAP " +
                 "hits when Custom Lanes is on (matched pre kit resolution, " +
                 "immune to PERC-FALLBACK-1 substitutions). Ignored when " +
                 "Custom Lanes is off. Empty + Custom Lanes on = no slap " +
                 "triggers.")]
        public List<GeneralMidiPercussion> pocketSlapLanes =
            new List<GeneralMidiPercussion>();

        [Tooltip("MGP-ALWTTT-BASS-POCKET-2. Semantic lanes that trigger POP " +
                 "hits when Custom Lanes is on. Typical Latin addition: " +
                 "SideStick, so a rim-click backbeat drives the pop. Ignored " +
                 "when Custom Lanes is off. Empty + Custom Lanes on = no pop " +
                 "triggers.")]
        public List<GeneralMidiPercussion> pocketPopLanes =
            new List<GeneralMidiPercussion>();

        /// <summary>
        /// MGP-ALWTTT-BASS-SLAPFIG-1 (D-SFIG-PAT=A): one step of the cycled
        /// SelfPocket pattern. Append-only; values serialized in assets and
        /// never renumbered.
        /// </summary>
        public enum SelfPocketStep
        {
            Slap = 0, // hit on the event's selected note
            Pop = 1,  // hit one octave up (+12, D-REG-2=B ceiling fold — pop identity as SlapPocket)
            Rest = 2, // no hit on this grid position
            // MGP-ALWTTT-BASS-SLAPFIG-2 (D-SF2-VOCAB=C): the slap articulation
            // vocabulary. Append-only over v1; a pattern containing only v1
            // members renders byte-identical to SLAPFIG-1 (test-pinned).
            // "Mute" is deliberately NOT a member: in MIDI a muted note IS a
            // ghost note (minimum-band velocity AND ultra-short gate, both at
            // once — catalogue §B.3 lists ghost/dead/muted as synonyms).
            // LeftHandSlap is deferred: its v1 MIDI parameters are
            // indistinguishable from Ghost (no distinguishing law yet).
            Ghost = 3,    // thumb-side ghost: selected note, low velocity factor, click gate
            GhostPop = 4, // pop-side ghost: pop pitch domain (+12 fold), lowest factor, click gate
            // MGP-ALWTTT-BASS-BEND-1 (D-BEND-GEST=A): TRUE legato — no new
            // attack. The previous sounding hit becomes the CARRIER (its gate
            // extends through the legato step) and a step pitch bend moves
            // the sounding pitch by the degree offset, resolved against the
            // Part scale from the pitch the chain has reached
            // (D-BEND-DEG=A / D-BEND-ANCHOR=A). A legato step that OPENS its
            // event window has nothing to bend and degrades to an attacked
            // note at the same interval (warn).
            HammerOn = 5, // legato: carrier + step bend, +hammerOffsetDegrees in the Part scale
            PullOff = 6,  // legato: carrier + step bend, +pullOffsetDegrees in the Part scale
        }

        /// <summary>
        /// MGP-ALWTTT-BASS-SLAPFIG-1 (D-SFIG-PAT=A): candidate-hit grid for
        /// SelfPocket, in Part beats. Append-only; values serialized.
        /// </summary>
        public enum SelfPocketSubdivision
        {
            Beat = 0,     // one candidate hit per beat
            HalfBeat = 1, // one candidate hit per half beat (eighths)
            // MGP-ALWTTT-BASS-SLAPFIG-2b: sixteenths. The entire classic-funk
            // ghost vocabulary (catalogue §C.2/C.3 — "T . t P", "T t t P")
            // lives on sixteenths; Beat and HalfBeat cannot express it. In
            // 4/4 this is 16 grid slots per bar, so an 16-step pattern is
            // exactly one bar. Append-only; v1 assets are unaffected.
            QuarterBeat = 2,
        }

        [Header("Self Pocket (MGP-ALWTTT-BASS-SLAPFIG-1)")]
        [Tooltip("SelfPocket only: the candidate-hit grid the cycled pattern " +
                 "is laid on, anchored to the METER (part beat 0), not to " +
                 "chord-event starts — the figure keeps phase across chord " +
                 "changes, like SlapPocket's absolute drum onsets do. Ignored " +
                 "by Off and SlapPocket.")]
        public SelfPocketSubdivision selfPocketSubdivision =
            SelfPocketSubdivision.Beat;

        [Tooltip("SelfPocket only: cycled articulation pattern over the grid " +
                 "(step = absolute grid index % pattern length). Default " +
                 "[Slap, Pop] = classic alternation. Empty or all-Rest = the " +
                 "decoupled figure renders (warn at entry — never an error, " +
                 "never silence). Velocity law (SLAPFIG-2, D-SF2-VEL=B): " +
                 "Slap/Pop = the chord event's authored velocity + " +
                 "pocketSlapBoost/pocketPopBoost (additive, clamped 1..127 — " +
                 "exactly v1); Ghost/GhostPop = a fixed per-class FACTOR of " +
                 "the event velocity (no boosts), so classes keep their " +
                 "proportions instead of flattening against the 127 clamp. " +
                 "Legato (BEND-1, D-BEND-GEST=A): HammerOn/PullOff steps do " +
                 "NOT strike a new note — the previous sounding hit becomes " +
                 "the CARRIER: its gate extends through the legato step(s) " +
                 "and a step pitch bend moves the sounding pitch by the " +
                 "card's degree offset (resolved against the Part scale), " +
                 "returning to center at the carrier's note-off. A legato " +
                 "step that OPENS an event window has nothing to bend and " +
                 "degrades to an attacked note (warn once per render). " +
                 "Gate (D-SF2-GATE=B): ghosts get a click-length ceiling; " +
                 "everything else keeps the SlapPocket gate; a carrier " +
                 "followed by legato steps spans through them (BEND-1 " +
                 "declared law change). Register ceiling and timbre rules " +
                 "are exactly SlapPocket's.")]
        public List<SelfPocketStep> selfPocketPattern =
            new List<SelfPocketStep> { SelfPocketStep.Slap, SelfPocketStep.Pop };

        // --- MGP-ALWTTT-BASS-PHRASE-1: phrase-level bar substitutions.
        // D-PH-SURF=D (base pattern + substitution table), D-PH-LEN=A
        // (authored fixed length, purely modular — no part-end lookahead),
        // D-PH-ANCHOR=A (meter-absolute: bar = floor(part beat /
        // beatsPerBar); parts whose first chord event starts late still
        // count the phrase from part beat 0), D-PH-FILL=C (variant LIST per
        // slot; seeded pure-mix selection by default, round-robin as a
        // toggle), D-PH-SCOPE=A (SelfPocket only — SlapPocket takes its grid
        // from the drummer's published onsets), D-PH-INDEX=A (with the
        // phrase active, EVERY pattern — body included — indexes from its
        // bar start; enabling the phrase may re-phase a body whose length
        // does not divide the bar's grid steps, a declared, opt-in change).
        // Unity cannot serialize List<List<T>>, hence the two wrapper
        // classes. Both are plain [Serializable] data — no behaviour.

        /// <summary>One pattern variant for a substituted bar slot. An
        /// all-Rest variant is LEGAL (a silent break bar); an empty steps
        /// list is invalid and dropped with a warning (SD-PH-1=A).</summary>
        [Serializable]
        public class SelfPocketPatternVariant
        {
            [Tooltip("The bar's articulation pattern, same alphabet and " +
                     "same grid as selfPocketPattern. Indexed from the BAR " +
                     "start (D-PH-INDEX=A) and cycled if shorter than the " +
                     "bar. All-Rest = a deliberate silent bar. Empty = " +
                     "invalid, dropped with a warning.")]
            public List<SelfPocketStep> steps = new List<SelfPocketStep>();
        }

        /// <summary>One substituted slot of the phrase. Defect semantics
        /// (SD-PH-1=A): a duplicate barIndex keeps the LAST entry; a
        /// barIndex outside 0..phraseLength-1 is inert; both warn once per
        /// render. Degradation is LOCAL — valid entries survive.</summary>
        [Serializable]
        public class SelfPocketBarSubstitution
        {
            [Tooltip("0-based slot within the phrase this entry replaces. " +
                     "phraseLength-1 is the phrase-closing bar — the " +
                     "'Aeroplane' fill slot. Out of range = entry ignored " +
                     "(warned once per render).")]
            public int barIndex;

            [Tooltip("Pattern variants for this slot. One variant = a fixed " +
                     "fill. Several = the selection law picks one per " +
                     "phrase occurrence (selfPocketVariantSelection). Empty " +
                     "= entry ignored (warned).")]
            public List<SelfPocketPatternVariant> variants =
                new List<SelfPocketPatternVariant>();
        }

        /// <summary>PHRASE-1 variant-selection law. Append-only; values
        /// serialized in assets.</summary>
        public enum SelfPocketVariantSelection
        {
            // SD-PH-2=A: seeded pure mix is the default — deterministic
            // per (phrase seed, phrase index, slot), the WalkMix01 idiom.
            // Same seed => same picks; no ctx.rng stream exists.
            SeededMix = 0,
            // phraseIndex % variant count — mechanical alternation,
            // useful for A/B auditioning and fully seed-independent.
            RoundRobin = 1,
        }

        [Tooltip("PHRASE-1 (D-PH-LEN=A): phrase length in bars. The " +
                 "substitution table's barIndex addresses slots " +
                 "0..length-1; the phrase repeats purely modularly over " +
                 "the part (a trailing partial phrase just truncates — no " +
                 "part-end fill logic in v1, deferred). INERT while the " +
                 "substitution table is empty (D-PH-BYTE=A: the table is " +
                 "the single ON/OFF gate).")]
        [Min(1)]
        public int selfPocketPhraseLengthBars = 4;

        [Tooltip("PHRASE-1 (D-PH-SURF=D): the bar-substitution table. " +
                 "EMPTY = phrase machinery OFF, v1 cycling byte-identical " +
                 "(the single gate, D-PH-BYTE=A). Each entry replaces one " +
                 "phrase slot with its own pattern variant(s); the " +
                 "canonical use is one entry at slot length-1 — the " +
                 "phrase-closing fill.")]
        public List<SelfPocketBarSubstitution> selfPocketBarSubstitutions =
            new List<SelfPocketBarSubstitution>();

        [Tooltip("PHRASE-1 (SD-PH-2=A): how a slot with several variants " +
                 "picks one per phrase occurrence. SeededMix (default) = " +
                 "deterministic seeded pure mix, varied but reproducible; " +
                 "RoundRobin = phraseIndex % count. Inert while the table " +
                 "is empty or no slot has more than one variant.")]
        public SelfPocketVariantSelection selfPocketVariantSelection =
            SelfPocketVariantSelection.SeededMix;


        [Tooltip("MGP-ALWTTT-BASS-BEND-1 (D-BEND-DEG=A). SCALE-DEGREE offset " +
                 "for HammerOn steps. Default +1 — the scale neighbour above; " +
                 "the Part tonality decides whether that is a whole or a half " +
                 "step (a harmonic-minor augmented second lands at 3 " +
                 "semitones and is clamped to the GM ±2 bend range, declared " +
                 "degradation). Resolved from the pitch the legato chain has " +
                 "reached — the CARRIER, D-BEND-ANCHOR=A. If that pitch " +
                 "class is not a scale member (borrowed/requalified chord " +
                 "tone), falls back to whole tones (offset × 2 semitones — " +
                 "the SLAPFIG-2 chromatic law, silent by design). Replaces " +
                 "hammerOffsetSemitones (renamed pre-production; no shipped " +
                 "assets carried the old field). Ignored unless the pattern " +
                 "contains HammerOn steps.")]
        [Range(-7, 7)]
        [FormerlySerializedAs("hammerOffsetSemitones")]
        public int hammerOffsetDegrees = 1;

        [Tooltip("MGP-ALWTTT-BASS-BEND-1 (D-BEND-DEG=A). SCALE-DEGREE offset " +
                 "for PullOff steps. Default -1 — the scale neighbour below, " +
                 "the descending phrase-closer. Same scale resolution, " +
                 "carrier anchor, whole-tone fallback and GM-range clamp " +
                 "rules as hammerOffsetDegrees. Replaces pullOffsetSemitones " +
                 "(renamed pre-production). Ignored unless the pattern " +
                 "contains PullOff steps.")]
        [Range(-7, 7)]
        [FormerlySerializedAs("pullOffsetSemitones")]
        public int pullOffsetDegrees = -1;

        // --- SLAPFIG-2b: per-class tuning, promoted from compile-time
        // constants to card fields (D-SF2-VEL=B stays the LAW — a factor of
        // the event velocity, not an additive boost; only the NUMBERS move to
        // the card). Defaults are the tuned values, so an asset that never
        // touches them behaves like the shipped default. Unity applies these
        // initializers to assets serialized before the fields existed, so
        // older cards deserialize to the defaults rather than to zero.
        // Slap and Pop deliberately have NO factor: they keep the v1 additive
        // boost law, which is what makes v1-only patterns byte-identical.

        [Tooltip("SelfPocket: Ghost velocity as a fraction of the chord " +
                 "event's authored velocity. Default 0.6 (tuned by ear — the " +
                 "catalogue's 0.35 read too quiet through a GM slap patch, " +
                 "whose attack transient is most of the sample). Lower = more " +
                 "of a click under the groove; higher = the ghosts start " +
                 "reading as notes. Result is clamped 1..127.")]
        [Range(0.05f, 1f)]
        public float ghostVelocityFactor = 0.60f;

        [Tooltip("SelfPocket: GhostPop velocity factor — the pop-register " +
                 "shadow. Kept slightly under ghostVelocityFactor (the " +
                 "catalogue's pop ghost is the driest hit of the set).")]
        [Range(0.05f, 1f)]
        public float ghostPopVelocityFactor = 0.50f;

        [Tooltip("SelfPocket: HammerOn velocity factor. BEND-1 note: the " +
                 "legato bend path emits NO new attack, so this factor only " +
                 "applies to the degraded ORPHAN case — a HammerOn that " +
                 "opens its event window and renders as an attacked note. " +
                 "It still feeds the plan (the seam law is unchanged); the " +
                 "carrier-path velocity is simply unused, a BEND-1 declared " +
                 "loss.")]
        [Range(0.05f, 1f)]
        public float hammerOnVelocityFactor = 0.60f;

        [Tooltip("SelfPocket: PullOff velocity factor. Same BEND-1 note as " +
                 "hammerOnVelocityFactor: consumed only by the degraded " +
                 "orphan case.")]
        [Range(0.05f, 1f)]
        public float pullOffVelocityFactor = 0.55f;

        [Tooltip("SelfPocket: gate ceiling for the ghost classes, in Part " +
                 "beats. A ghost is a click, not a short note. Default 0.10. " +
                 "The usual min(gap to next hit, remaining window, ceiling) " +
                 "law applies, so on a dense grid the gap wins anyway. " +
                 "Slap/Pop keep the SlapPocket gate ceiling; a hit followed " +
                 "by legato steps spans through them regardless of class " +
                 "(BEND-1 carrier law).")]
        [Range(0.02f, 0.5f)]
        public float ghostGateBeats = 0.10f;

        /// <summary>
        /// MGP-BASS-ACCENT-1 (D2=B): how the bass follows the ACCENTS the
        /// Rhythm track publishes (ctx.GetAccentsForPart). A separate field,
        /// combinable with every figure, walk and pocket mode. Append-only;
        /// values serialized, never renumbered.
        /// </summary>
        public enum AccentFollowMode
        {
            Off = 0,       // byte-identical to the pre-ACCENT-1 bass
            Reinforce = 1, // louder notes where a strong accent already falls
            Attacks = 2,   // Reinforce + re-strike long notes / pulse on strong accents
            Phrases = 3,   // MGP-BASS-PHRASE-1: phrases anchored on kick / crash (replaces the figure)
            AttacksAndGaps = 4, // MGP-COMP-ACCENT-1 (V4, D9=A): Attacks + a short new hit on strong accents that fall in silence
            Random = 5,    // MGP-COMP-ACCENT-2 (V4, D11=A): the track seed picks mode, stab, lanes, full chord and fill hits from curated lists
        }

        /// <summary>MGP-BASS-ACCENT-1 (D4=B): what the bass does with accents
        /// that belong to a drum FILL. Append-only.</summary>
        public enum AccentFillMode
        {
            Gap = 0,    // no new attacks inside a fill (reinforce still applies)
            Follow = 1, // fills are followed like any other accent
        }

        [Header("Accent Follow (MGP-BASS-ACCENT-1 · shared block MGP-COMP-ACCENT-1)")]
        [Tooltip("How the bass follows the drummer's published accents. The " +
                 "same block as the Backing card (V4, D3=B). Attacks re-strikes " +
                 "long notes / the repeated-note pulse only (walk and pocket " +
                 "hits are only reinforced). Phrases replaces the figure, walk " +
                 "and pocket (see the Phrases fields below) and uses Threshold " +
                 "and Fill Mode from this block.")]
        public AccentFollowSettings accentFollowSettings = new AccentFollowSettings();

        // --- MGP-COMP-ACCENT-1 (D3=B) migration --------------------------------
        // The six ACCENT-1 fields used to live at the root of the card.
        // [FormerlySerializedAs] cannot move a field into a nested class, so the
        // old keys are read into these hidden legacy fields and copied into the
        // block in OnAfterDeserialize. The mode field starts at a sentinel: it
        // only differs from it when the YAML actually carried the old key.
        // Assets are never rewritten by code; the next save drops the old keys.
        private const int LegacyAbsent = -1;
        [SerializeField, HideInInspector, FormerlySerializedAs("accentFollow")]
        private AccentFollowMode legacyAccentFollow = (AccentFollowMode)LegacyAbsent;
        [SerializeField, HideInInspector, FormerlySerializedAs("accentThreshold")]
        private float legacyAccentThreshold = 0.6f;
        [SerializeField, HideInInspector, FormerlySerializedAs("accentMaxAttacksPerBar")]
        private int legacyAccentMaxAttacksPerBar = 4;
        [SerializeField, HideInInspector, FormerlySerializedAs("accentVelocityBoost")]
        private int legacyAccentVelocityBoost = 16;
        [SerializeField, HideInInspector, FormerlySerializedAs("accentOffVelocityCut")]
        private int legacyAccentOffVelocityCut = 8;
        [SerializeField, HideInInspector, FormerlySerializedAs("accentFillMode")]
        private AccentFillMode legacyAccentFillMode = AccentFillMode.Gap;

        void ISerializationCallbackReceiver.OnBeforeSerialize() { }

        void ISerializationCallbackReceiver.OnAfterDeserialize() => MigrateLegacyAccentFields();

        /// <summary>Copies the pre-V4 root fields into the shared block when the
        /// asset still carries them. Idempotent; public as a test seam (§5.6 convention).</summary>
        public void MigrateLegacyAccentFields()
        {
            if ((int)legacyAccentFollow == LegacyAbsent) return;
            if (accentFollowSettings == null) accentFollowSettings = new AccentFollowSettings();
            accentFollowSettings.mode = legacyAccentFollow;
            accentFollowSettings.threshold = legacyAccentThreshold;
            accentFollowSettings.maxAttacksPerBar = legacyAccentMaxAttacksPerBar;
            accentFollowSettings.velocityBoost = legacyAccentVelocityBoost;
            accentFollowSettings.offVelocityCut = legacyAccentOffVelocityCut;
            accentFollowSettings.fillMode = legacyAccentFillMode;
            legacyAccentFollow = (AccentFollowMode)LegacyAbsent;
        }

        /// <summary>Test seam: puts the asset in the state an old YAML leaves it.</summary>
        public void SetLegacyAccentFieldsForTest(AccentFollowMode mode, float threshold,
            int maxAttacks, int boost, int cut, AccentFillMode fill)
        {
            legacyAccentFollow = mode; legacyAccentThreshold = threshold;
            legacyAccentMaxAttacksPerBar = maxAttacks; legacyAccentVelocityBoost = boost;
            legacyAccentOffVelocityCut = cut; legacyAccentFillMode = fill;
        }

        // Pre-V4 names, kept as properties over the block so callers (the Bass
        // Workshop importer, ALWTTT's SongConfigBuilder, tests) keep compiling.
        public AccentFollowMode accentFollow
        { get => accentFollowSettings.mode; set => accentFollowSettings.mode = value; }
        public float accentThreshold
        { get => accentFollowSettings.threshold; set => accentFollowSettings.threshold = value; }
        public int accentMaxAttacksPerBar
        { get => accentFollowSettings.maxAttacksPerBar; set => accentFollowSettings.maxAttacksPerBar = value; }
        public int accentVelocityBoost
        { get => accentFollowSettings.velocityBoost; set => accentFollowSettings.velocityBoost = value; }
        public int accentOffVelocityCut
        { get => accentFollowSettings.offVelocityCut; set => accentFollowSettings.offVelocityCut = value; }
        public AccentFillMode accentFillMode
        { get => accentFollowSettings.fillMode; set => accentFollowSettings.fillMode = value; }

        /// <summary>MGP-BASS-PHRASE-1 (D5): the phrase style. Append-only.</summary>
        public enum PhraseStyle { Rock = 0, Pop = 1, Funk = 2, Ballad = 3 }

        /// <summary>MGP-BASS-PHRASE-1 (D7): dead notes. Append-only.</summary>
        public enum PhraseDeadNotes { Off = 0, Snare = 1 }

        [Header("Phrases (MGP-BASS-PHRASE-1, accentFollow = Phrases)")]
        [Tooltip("Phrases mode: which of Music Lab's 12 phrases may play and " +
                 "how (gate, anchors per bar, tail). Rock (default), Pop, " +
                 "Funk (short notes, 4 anchors, octaves), Ballad (long notes, " +
                 "2 anchors). Phrases REPLACES the figure, walk and pocket; " +
                 "it uses Accent Threshold and Accent Fill Mode above.")]
        public PhraseStyle phraseStyle = PhraseStyle.Rock;

        [Tooltip("Phrases mode: strong snare hits start phrases too (weight 0.3).")]
        public bool phraseFollowSnare = false;

        [Tooltip("Phrases mode: muted ghost notes on strong snare hits, only " +
                 "where the bass is silent (70 %, velocity ~32). Off by default.")]
        public PhraseDeadNotes phraseDeadNotes = PhraseDeadNotes.Off;

        [Tooltip("Phrases mode: an off-beat kick that falls within a beat " +
                 "before a chord change plays the NEXT chord already.")]
        public bool phraseAnticipation = true;

        [Tooltip("Phrases mode: extra seed mixed into the track's phrase seed. " +
                 "0 = the track seed alone. Change it to hear another take " +
                 "with the same settings (the 🎲 of the Taller de bajo).")]
        public int phraseSeed = 0;

        /// <summary>MGP-BASS-PHRASE-SLAP-1 (D-SLAP-VAR=C): how the phrase
        /// notes are played. Append-only.</summary>
        public enum PhraseTechnique { Fingered = 0, Slap = 1 }

        [Tooltip("Phrases mode: Fingered (default, the phrases as planned, " +
                 "byte-identical) or Slap: roots / fifths / approaches become " +
                 "slaps, octaves / sixths / sevenths pops (pocket velocity " +
                 "boosts and gate), and a one-beat gap may get the disco " +
                 "octave pop on its off-beat, sometimes with a ghost before. " +
                 "Seeded by the phrase seed: same seed, same take.")]
        public PhraseTechnique phraseTechnique = PhraseTechnique.Fingered;

        /// <summary>BAJO-LINEA-1. Append-only, never renumber.</summary>
        public enum BassLineMode { Off = 0, Line = 1 }

        [Header("Line (BAJO-LINEA-1)")]
        [Tooltip("Off (default): the bass plays each chord's root (or a random chord tone). " +
                 "Line: it sings the nearest chord tone, going down when it can " +
                 "(IV-iv-I = 6, b6, 5), through the chords the harmonic level adds too. " +
                 "Changes the note, not the rhythm: works with Block, repeated-note " +
                 "arpeggios, Phrases (ornaments stay silent where the line steps) and the " +
                 "pockets. The walks and Degree Cycle keep building on the root.")]
        public BassLineMode lineMode = BassLineMode.Off;

        [Header("The voice's rule (MGP-BASS-RULE-1, CANON-1)")]
        [Tooltip("When the part's melody sings by a rule (Figure.Rule), in 4/4. Answer: a burst " +
                 "in every breath of the voice. Canon: the bass sings the voice's line a " +
                 "little later, instead of its own notes. Off, or no such melody: nothing changes " +
                 "(a connection level can still ask any bass for the answer). Set it on the " +
                 "card itself: on a palette's variant it is not read.")]
        public BassRuleFollow followRule = BassRuleFollow.Off;
        [Tooltip("Canon only: the chords also play each chord's root down low, because the bass " +
                 "leaves the floor empty.")]
        public bool canonChordsTakeFloor = true;
        [Tooltip("Canon only: one octave higher, if the instrument reaches. On (default): each line " +
                 "keeps its own register and the chords' left hand has the floor to itself.")]
        public bool canonOctaveUp = true;
        [Tooltip("MGP-BASS-RULE-2. Canon only: a note a step or a seventh from the root of the chord " +
                 "that sounds takes the nearest chord tone. Off: the voice's line, note for note.")]
        public bool canonAvoidClashes = true;
        [Tooltip("MGP-BASS-RULE-2. Canon only: how long after the voice it comes in. With a second voice in " +
                 "canon (Harmony card, ruleCanon) this is not read: the bass is the third entry, as far " +
                 "from the second voice as that one is from the first.")]
        public RuleEntry canonEntry = RuleEntry.OneBar;

        [Header("Harmonic Rhythm (WH-1b)")]
        [Tooltip("WH-1b (D2=A / D3=A): follow the harmonic-rhythm plan of the " +
                 "Backing card (pushes, re-strikes, breaths) in the normal " +
                 "figures and in Phrases. On (default) = the bass pushes with " +
                 "the chords; Off = it stays on the beat while the chords push " +
                 "(ear test U, 'a game between the instruments'). Inert when " +
                 "the Backing card has no plan. Pocket, Self Pocket and the " +
                 "walks do not read it yet.")]
        public bool followHarmonicRhythm = true;

        [Header("Answer the voice (V7x)")]
        [Tooltip("V7x (MGP-BASS-ANSWER-1): when the melody leaves turns (it sings bars " +
                 "1–2 of each phrase and is silent in 3–4), the bass answers there " +
                 "with a phrase of its own. Inert unless a melody of the part has " +
                 "'Turns with bass' on.")]
        public BassAnswerSettings answer = new BassAnswerSettings();

        [Header("Jazz walk (MGP-BASS-JAZZ-1, Improvised Walk only)")]
        [Tooltip("Off (default) = the plain Improvised Walk, byte-identical. On = " +
                 "passing tones, more approaches, skips, jazz dynamics, contour, a " +
                 "run on the fill bar and an optional two-feel. Only acts with " +
                 "Arpeggio Tone Mode = Improvised Walk on ArpeggioUp/Down events. " +
                 "The fill bar is the last of each Articulation Phrase Bars phrase.")]
        public JazzWalkSettings jazzWalk = new JazzWalkSettings();

        /// <summary>MGP-BASS-PALETTE-1: a variant's track level. Inert today
        /// (the draw spans every level); ALWTTT's track levels will filter by
        /// it. Append-only.</summary>
        public enum TrackLevel { Basic = 0, Mid = 1, Advanced = 2 }

        /// <summary>MGP-BASS-PALETTE-1 (D-BASS-PALETTE=A): one entry of the
        /// card's palette.</summary>
        [Serializable]
        public class BassVariant
        {
            [Tooltip("Name shown in readbacks. Empty = the config's asset name.")]
            public string label;
            [Tooltip("The bass configuration this variant plays. Its own " +
                     "variants list is ignored (one level of palette).")]
            public BasslineCardConfigSO config;
            [Tooltip("Relative weight; <= 0 excludes the variant.")]
            [Min(0f)] public float weight = 1f;
            [Tooltip("Track level this variant belongs to.")]
            public TrackLevel level = TrackLevel.Basic;
        }

        [Header("Palette (MGP-BASS-PALETTE-1)")]
        [Tooltip("EMPTY = this card plays its own fields (byte-identical). " +
                 "Otherwise the card plays ONE of these variants and every " +
                 "field above is ignored. The draw spans all levels today, so " +
                 "it happens once per song (song seed); restricted to one " +
                 "level it would happen per loop (D-BASS-DRAW).")]
        public List<BassVariant> variants = new List<BassVariant>();

        /// <summary>True if this card, or any variant of its palette, reads
        /// the drums (SlapPocket or any accent follow, Phrases included).
        /// Hosts use it to key caches on the rhythm tracks.</summary>
        public bool ListensToDrums()
        {
            if (ConfigListens(this)) return true;
            if (variants != null)
                foreach (var v in variants)
                    if (v?.config != null && v.config != this && ConfigListens(v.config)) return true;
            return false;
        }

        /// <summary>V7x: true if this card, or any variant of its palette, answers the
        /// voice with Echo (it then composes after the melody that leaves turns, and
        /// hosts key its cache on that melody).</summary>
        public bool EchoesVoice(BandConnection level = BandConnection.ByCards)
        {
            if (level == BandConnection.Echo || level == BandConnection.AtLeastEcho) return true;
            if (level == BandConnection.Conversation) return false;
            // the other floors (MGP-BAND-CONNECTION-2) fall through: the card decides.
            if (variants != null && variants.Count > 0)
            {
                foreach (var v in variants)
                    if (v?.config != null && v.config.answer != null && v.config.answer.EchoesVoice) return true;
                return false;
            }
            return answer != null && answer.EchoesVoice;
        }

        private static bool ConfigListens(BasslineCardConfigSO b) =>
            b.pocketMode == PocketCouplingMode.SlapPocket ||
            b.accentFollow != AccentFollowMode.Off;

        private void Reset()
        {
            // Unity editor-invoked message (not an editor-API dependency): assets
            // created via the Create menu tag their cosmetic role as Bassline.
            appliesTo = TrackRole.Bassline;
        }
    }
}