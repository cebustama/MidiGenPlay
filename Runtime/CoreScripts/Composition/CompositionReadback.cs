using System;
using System.Collections.Generic;
using static MidiGenPlay.MusicTheory.MusicTheory;

namespace MidiGenPlay.Composition
{
    /// <summary>
    /// MGP-ALWTTT-DBG-1 (D-DBG1=A, converges with BASS-1): the composite key
    /// for every per-track surface of <see cref="PartRender"/> and for the
    /// per-render override map. A musicianId alone is NOT unique � the same
    /// musician can own several roles in one part � so all new surfaces are
    /// born keyed on (musicianId, TrackRole).
    /// </summary>
    public readonly struct MusicianTrackKey : IEquatable<MusicianTrackKey>
    {
        public readonly string MusicianId;
        public readonly TrackRole Role;

        public MusicianTrackKey(string musicianId, TrackRole role)
        {
            MusicianId = musicianId ?? string.Empty;
            Role = role;
        }

        public bool Equals(MusicianTrackKey other) =>
            Role == other.Role &&
            string.Equals(MusicianId, other.MusicianId, StringComparison.Ordinal);

        public override bool Equals(object obj) =>
            obj is MusicianTrackKey other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return ((MusicianId != null ? MusicianId.GetHashCode() : 0) * 397)
                       ^ (int)Role;
            }
        }

        public override string ToString() => $"{MusicianId}:{Role}";
    }

    /// <summary>
    /// MGP-ALWTTT-DBG-1 (Ask A): where a track's resolved pattern/progression
    /// actually came from, following each composer's documented precedence
    /// chain. <see cref="RenderOverride"/> is the Ask C per-render channel and
    /// always wins (precedence step 0, D-DBG4=A).
    /// </summary>
    public enum ResolvedSource
    {
        /// <summary>Nothing resolved / nothing rendered (e.g. missing inputs).</summary>
        None = 0,
        /// <summary>Ask C per-render override (precedence step 0).</summary>
        RenderOverride = 1,
        /// <summary>Card explicit override (patternOverride / progressionOverride).</summary>
        CardOverride = 2,
        /// <summary>Card palette pick (weighted, TS-aware).</summary>
        CardPalette = 3,
        /// <summary>Explicit TrackParameters.Pattern asset.</summary>
        TrackParameters = 4,
        /// <summary>The per-part shared progression cached in GenContext
        /// (bass always; backing/melody when another track built it first).</summary>
        SharedProgression = 5,
        /// <summary>Procedurally generated this render.</summary>
        Procedural = 6,
        /// <summary>MGP-ALWTTT-BASS-ORDER-1 (D-ORD-RB): the per-render SHARED
        /// progression was won by the HOST-supplied defaultProgression
        /// (MGP-ALWTTT-BASS-SOLO-1 channel). Stamped ONLY by the orchestrator
        /// into <c>PartRender.sharedProgressionSource</c> — composers never
        /// report it (a composer consuming the seeded default reports
        /// <see cref="SharedProgression"/>, which the orchestrator maps to
        /// this member using the seeding result). Appended member: values
        /// 0..6 are serialized/logged surface and unchanged.</summary>
        HostDefault = 7,
        /// <summary>MGP-MEL-FIGURE-1: the melody card's figure mode planned the
        /// part (MelodyFigurePlanner); sourceAssetName = the card. Appended member.</summary>
        CardFigure = 8,
    }

    /// <summary>
    /// MGP-ALWTTT-DBG-1 (Ask A): the per-track readback payload � what one
    /// composer actually resolved for one render. Transported through
    /// <c>MidiGenerator.GenContext.ReportResolved</c> (D-DBG2=A), which
    /// <c>SongOrchestrator.GenerateOne</c> installs/collects with the same
    /// swap/restore discipline as <c>ctx.rng</c> / <c>ctx.trackSeed</c>.
    /// Identity is by source-asset NAME captured pre-clone (D-DBG3=A) � no
    /// GUIDs at runtime. <see cref="musicianId"/> and <see cref="role"/> are
    /// stamped authoritatively by the orchestrator's sink; composers only fill
    /// the content fields they know.
    /// Field population by role:
    ///  - Rhythm:  source, sourceAssetName, paletteName, proceduralStyleId.
    ///  - Backing: source, sourceAssetName, paletteName, progressionRoman,
    ///             resolvedFigures (Random articulation only, in emission order).
    ///  - Melody:  source, sourceAssetName (authored path);
    ///             melodyArchetypesBySpan (procedural path, one entry per chord span).
    ///  - Bassline: usesSharedProgression, source, progressionRoman.
    ///  - Harmony: NOT reported in v1 (out of the ALWTTT Asks; ID-2=A).
    /// </summary>
    public sealed class ResolvedTrackChoice
    {
        public string musicianId;
        public TrackRole role;

        public ResolvedSource source;

        /// <summary>Source asset name, captured PRE-clone (D-DBG3=A). Null for
        /// procedural output.</summary>
        public string sourceAssetName;

        /// <summary>Palette asset name when <see cref="source"/> ==
        /// <see cref="ResolvedSource.CardPalette"/>; null otherwise.</summary>
        public string paletteName;

        /// <summary>Rhythm procedural path only: the chosen IRhythmStyle id.</summary>
        public string proceduralStyleId;

        /// <summary>Backing/Bassline: compact roman-numeral sequence of the
        /// rendered progression (grid-site formatting, accidental-prefixed).</summary>
        public string progressionRoman;

        /// <summary>Backing under ChordExpressionType.Random: the resolved
        /// figure per chord event, in emission order (snapshot of
        /// RandomArticulationRoller.History). Null when articulation is fixed.</summary>
        public List<ChordExpressionType> resolvedFigures;

        /// <summary>Backing/Bassline under ChordExpressionType.Random,
        /// MGP-ARTIC-SCHED-3: the bar-plan schedule this render used (never
        /// the Random sentinel). Null when the figure is fixed.</summary>
        public ArticulationSchedule? articulationSchedule;

        /// <summary>True when <see cref="articulationSchedule"/> came from the
        /// card's ArticulationSchedule.Random sentinel.</summary>
        public bool articulationScheduleFromRandom;

        /// <summary>Backing, MGP-STEP-PATTERN-1: the step template this render
        /// used (canonical text, no spaces) when the card's expression is
        /// ChordExpressionType.StepPattern; null otherwise or when no valid
        /// template was found (the figure then rendered as Block).</summary>
        public string stepPattern;
        /// <summary>Swing percent of <see cref="stepPattern"/> (50 = straight).</summary>
        public int stepPatternSwing;
        // MGP-BASS-PALETTE-1: the palette variant this bass played (label or
        // asset name), its level, and whether the draw was once per song.
        public string paletteVariant;
        public int paletteLevel = -1;
        public bool palettePerSong;

        /// <summary>Melody procedural path: the phrase-archetype asset name
        /// chosen for each chord span, in span order (null entry = palette had
        /// entries but every archetype reference was null).</summary>
        public List<string> melodyArchetypesBySpan;

        /// <summary>Bassline: true when the line was rendered from the
        /// per-part shared progression (GenContext cache) rather than an
        /// explicit TrackParameters asset.</summary>
        public bool usesSharedProgression;

        /// <summary>Backing, TONFILTER-1 (D-B2-2=B): true when the resolved
        /// progression's authored reference tonalities (descriptive metadata,
        /// D-B2-1=C — NOT a runtime filter) exclude the part's tonality AND
        /// the asset renders AsAuthored (no RUNTIME-REQUALITY adaptation).
        /// The render is intentional — the card's tonality wins — but the
        /// asset's authored qualities may read as modal borrowing; consider
        /// qualityRenderPolicy=DiatonicToPart on the asset. False whenever
        /// tonalities is empty, compatible, or requality is opted in.</summary>
        public bool tonalityMismatch;

        /// <summary>Backing, MGP-MEL-1 P4 (D3=C): true when the card's
        /// adoptProgressionTonality made the part adopt the resolved
        /// progression's first reference tonality this render (see
        /// <see cref="adoptedTonality"/>). Mutually exclusive with
        /// <see cref="tonalityMismatch"/> by construction (adoption runs
        /// first and makes the tonality compatible).</summary>
        public bool tonalityAdopted;

        /// <summary>The tonality adopted when <see cref="tonalityAdopted"/>;
        /// default otherwise.</summary>
        public Tonality adoptedTonality;

        /// <summary>Rhythm, PATRON-BPM-1: comfortable range of the rendered
        /// pattern (0 = unset side).</summary>
        public int patternBpmMin, patternBpmMax;

        /// <summary>Rhythm, PATRON-BPM-1: what the part-BPM filter did to the
        /// palette pick (NoRanges for overrides and procedural output).</summary>
        public TempoFilterInfo tempoFilter;

        /// <summary>Rhythm, PATRON-BPM-1 (D5 = A): the rendered pattern has a
        /// range and the part BPM is outside it. Overrides are never filtered,
        /// only flagged; a FellBack palette pick can also be out of range.</summary>
        public bool patternOutOfRange;

        /// <summary>Backing/Bassline, MGP-COMP-ACCENT-2 (D12): what the accent
        /// follow did this render. Null when the card's mode is Off.</summary>
        public AccentFollowReadback accentFollow;
    }

    /// <summary>
    /// MGP-COMP-ACCENT-2 (D12): readback of one follower's accent follow, so a
    /// host (the ALWTTT card bench) can show the combination that sounded —
    /// above all when the card is on <c>AccentFollowMode.Random</c>.
    /// </summary>
    public sealed class AccentFollowReadback
    {
        /// <summary>The block the planner used (Random already resolved, numbers clamped).</summary>
        public AccentFollowSettings settings;
        /// <summary>True when the card was on Random and the track seed picked <see cref="settings"/>.</summary>
        public bool fromRandom;
        /// <summary>False when the drums published no accents (rendered as Off).</summary>
        public bool heard;
        /// <summary>Accents heard after the lane filter (forced included).</summary>
        public int accents;
        public int reinforced, attacks, gapHits, forced, claimed;
    }

    /// <summary>
    /// MGP-ALWTTT-DBG-1 (D-DBG3=A): out-info for the card TS-aware pickers so
    /// the source identity is captured where the pre-clone asset is still in
    /// hand. Pure data; filling it changes no draw and no pick behavior.
    /// </summary>
    public struct PatternPickInfo
    {
        /// <summary>True when the pick came from the card's palette; false for
        /// the card's explicit override slot.</summary>
        public bool fromPalette;

        /// <summary>Pre-clone name of the picked source asset.</summary>
        public string sourceAssetName;

        /// <summary>Palette asset name when <see cref="fromPalette"/>.</summary>
        public string paletteName;

        /// <summary>PATRON-BPM-1: how the part BPM filtered the palette
        /// (default <see cref="TempoFilterStatus.NoRanges"/> = untouched).</summary>
        public TempoFilterInfo tempo;
    }

    /// <summary>PATRON-BPM-1: what the part-BPM filter did to a palette pick.</summary>
    public enum TempoFilterStatus
    {
        /// <summary>No candidate has a range (or no BPM was given): the pick is
        /// the pre-PATRON-BPM-1 pick, byte for byte.</summary>
        NoRanges = 0,
        /// <summary>Picked only among the candidates whose range holds the BPM.</summary>
        Filtered = 1,
        /// <summary>Some candidate has a range but none fits the BPM: picked
        /// among all (D-BPM-1 = A) and logged.</summary>
        FellBack = 2,
    }

    /// <summary>PATRON-BPM-1: readback of the part-BPM filter for one pick.</summary>
    public struct TempoFilterInfo
    {
        public TempoFilterStatus status;
        /// <summary>The part BPM the filter used (0 = none given).</summary>
        public int partBpm;
        /// <summary>Candidates that fit the BPM (Filtered/FellBack only).</summary>
        public int fitCount;
        /// <summary>Usable candidates in the palette (Filtered/FellBack only).</summary>
        public int totalCount;
    }
}