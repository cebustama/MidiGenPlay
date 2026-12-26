# SSoT — Composer Backing Track

## Scope

This document is the primary authority for MidiGenPlay backing/chord track runtime behavior:

- `ChordTrackComposer`
- package-owned backing style/bundle inputs
- use of `ChordProgressionData`
- progression selection and normalization at runtime

## 1. Inputs

Backing track generation may be influenced by:

- `TrackParameters.Style` when it resolves to a backing-oriented bundle
- `TrackParameters.BackingRecipe`
- direct progression overrides
- progression palettes / weighted selection
- part tonality/root/time signature

## 2. Runtime behavior

`ChordTrackComposer` is responsible for turning the selected harmonic source into MIDI chord events.

Important documented behavior:

- can use an explicit progression override,
- can select from palette-driven options via the shared, TS-aware `PaletteSelector` / `ProgressionFinder` (Tier A exact-TS → B heuristic → C raw-weights; reflection removed in CE-F1),
- can fall back when exact options are absent,
- uses cache/shared selection semantics where appropriate,
- treats duplicate progression references within a single palette as independent weighted entries (no de-duplication; CE-F1 delta vs. the prior reflection path),
- and normalizes or adapts progression timing against the **Part** meter.

**Scheduling and the host default (MGP-ALWTTT-BASS-ORDER-1).** The Backing
composer now runs in a dedicated pass (PASS 0b, right after Rhythm since
MGP-COMP-ACCENT-1), before every harmony consumer,
whatever its position in the track list
(`SSoT_Runtime_Generation_Orchestration.md` §5.7). Two consequences for this
composer, neither of which changes its own resolution logic:

- Its publication is always visible to Bassline / Melody / Harmony. The
  "backing composed first" precondition attached to TS normalization and
  runtime re-qualification is now structurally guaranteed for the shared
  channel.
- A card carrying NO harmony source (no `progressionOverride`, no palette with
  a valid entry, no authored `Pattern`, no per-render override) no longer
  suppresses a host-supplied `defaultProgression`. Such a card reaches step 2
  of its own precedence with the default already in the shared cache and
  consumes it — instead of going procedural. Articulation-only backing cards
  are therefore a supported shape.

## 2.1 Chord marker contract (`chd:`) — MGP-ALWTTT-DBG

The backing composer stamps one `chd:` text marker **per chord event** (not per
articulation hit) on the rendered track:

    chd:{channel}:{roman}:{symbol}:{deg}:{quality}

- `channel` — the track's MIDI channel (0..15).
- `roman` — the roman numeral (`ToRomanRich(degree, quality)`), accidental-
  prefixed `b` / `#` when `degreeAccidental` is set.
- `symbol` — the concrete chord symbol (`GetChordSymbol`).
- `deg` — 1-based scale degree.
- `quality` — `ChordQuality.ToString()`.

**Both-emission-sites parity.** The two render paths — the grid loop in
`Compose` and `RenderFromProgression` (the procedural render path) — stamp
identical `(tick, text)` marker sequences for the same progression, meter, tempo
and channel. Voicings may differ between paths (RNG-dependent); the markers must
not. `RenderFromProgression` now applies the same accidental handling as the
grid site (root transpose + roman prefix), **guarded on `degreeAccidental != 0`**
so accidental-free progressions (every procedural progression today) stay
MIDI-byte bit-identical. Guarded by
`Tests/Editor/ChordMarkerParityTests.cs`.

The marker is a stable readback/DAW-display contract: field order and the
one-marker-per-event rule must not change without updating this section.

## 2.2 Runtime progression construction and chord-palette enumeration (MGP-ALWTTT-DBG-4+2)

**Runtime progression construction (Ask D, MGP-ALWTTT-DBG-4).** Consumers may
build a `ChordProgressionData` at runtime from a Roman string via
`ChordProgressionRuntimeImporter.TryParseRoman(roman, ts, measures,
defaultDurationMeasures, referenceTonality, out data, out warnings)` (or
`TryParsePayload` for the full setup-card shape; grammar authority:
`authoring/SSoT_Authoring_Chord_Progressions.md` §4.1–4.2). The built instance
is never persisted (`HideFlags.DontSave`); carries `originalInput`, a single
`tonalities` entry (the reference tonality), and a `name` stamped
`"Runtime: <roman>"` so Ask A readback (by pre-clone asset name, D-DBG3=A)
stays meaningful; and is a `PatternDataSO`, so it feeds the Ask C
`patternOverrides` map directly (precedence step 0; clone-on-apply remains the
composer's job, unchanged). Quantization failure and out-of-alphabet suffixes
are hard failures with explanatory warnings — never silent fallbacks. A
declared `measures` that mismatches the durations produces a warning and the
duration-derived value wins (durations define the grid, as in the editor).

**Runtime chord-palette enumeration (Ask B, MGP-ALWTTT-DBG-2).**
`ChordProgressionPaletteSO` assets are enumerable at runtime with
`new TrackPatternConfigStoreResources<ChordProgressionPaletteSO>("Chords")`
→ `Refresh()` / `GetAll()` (`Resources.LoadAll` is recursive and
type-filtered). Canonical folder:
`Resources/ScriptableObjects/Patterns/Chords/Palettes` (mirror of the drum
palettes' folder). Migration note: the shipped `Test Palette.asset` predates
this contract and lived under the legacy
`Resources/ScriptableObjects/Chord Progressions/Palettes`; it must sit under
the canonical folder to be enumerable (GUID references survive the move).
Display metadata per palette: `GetDisplayName()`, entry count, and per-entry
progression metadata (name / `DisplayName` / `originalInput`, `TimeSignature`,
`Measures`, `subdivisions`, `tonalities`).

**Semantics of `tonalities` (TONFILTER-1, D-B2-1=C).**
`ChordProgressionData.tonalities` is DESCRIPTIVE metadata: it records which
modes the progression was authored or imported for (the runtime importer
writes the reference tonality of the Roman parse as its single entry —
provenance, not a filter). The runtime does NOT consult it to decide or to
revert the part's tonality: the tonality is the card's authority. The
supported adaptation for use outside the reference tonality is
`qualityRenderPolicy` (RUNTIME-REQUALITY, §3). When an `AsAuthored`
progression renders in a foreign tonality the composer signals it on
`ResolvedTrackChoice.tonalityMismatch` and, gated by `logGenerator`, in a
warning — it never fails silently and never spends a draw.

**Exception on record — F-B2-LIBRARY.** The legacy procedural template path
`ChordTrackComposer.PickTemplateForPart` — reachable only from
`BuildProceduralProgression` (`ChordTrackComposer.cs:985`) when
`ctx.Settings.progressionLibrary != null` — still DISCARDS library entries whose
allowed list (`entry.compatibleTonalities` when non-empty, otherwise
`progression.tonalities`) excludes the part's tonality
(`ChordTrackComposer.cs:1626–1635`), which B2 left unchanged on purpose
(`planning/active/Roadmap_Composition_Expressivity.md` §B2 outcome: "the legacy
`PickTemplateForPart` is unchanged"), so the "does not filter" contract above
holds for the override, palette and runtime-importer paths, and retiring the
library filter is a RUNTIME candidate — it changes renders — not a
documentation one.

## 2.3 AdoptProgressionTonality (MGP-MEL-1 P4, D3=C / D4=A)

**Surface.** Card-level opt-in `BackingCardConfigSO.adoptProgressionTonality`,
default OFF — with it off, behaviour is byte-identical to pre-batch.

**When it fires.** At step 2a* of the resolution chain — after resolution,
before TONFILTER-1's 2b and requality's 2c — when the resolved progression's
`tonalities` do NOT contain `part.Tonality`. The part then adopts
`tonalities[0]`. Deterministic, zero rng draws; the root is unchanged.

**Guard.** Adoption requires `tonalities.Count > 0`. An entry with an empty
`tonalities` list silently does not adopt. This is the most likely authoring
failure on this path.

**Visibility to consumers.** PASS-0 ordering
(`SSoT_Runtime_Generation_Orchestration.md` §5.7) guarantees bass, melody and
harmony see the adopted tonality.

**Precedence (D4=A).** Compose-time adoption WINS over any pre-render
tonality, including a host `TonalityEffect`. Combining both on one card is an
authoring error that the HOST must validate: the composer cannot distinguish a
default tonality from an effect-pinned one.

**Readback.** `ResolvedTrackChoice.tonalityAdopted` / `.adoptedTonality`,
mutually exclusive with `tonalityMismatch` by construction.

**Interaction with requality.** An adopted render then requalifies (2c)
against the ADOPTED tonality, which makes `DiatonicToPart` on the asset a
near-no-op there.

**Lifetime — and a COMMITTED consumer surface.** The tonality is mutated IN
PLACE on the `PartConfig`. It persists after the card that caused it is gone,
until something else changes it. Restoring a base tonality is HOST policy, not
package behaviour — this is by design, not a leak.

Since MGP-TRIAGE-ALWTTT-R3 this is a COMMITTED surface, not an implementation
detail: a consumer may read `PartConfig.Tonality` after `GenerateSinglePart`
returns and rely on it reflecting any adoption that occurred. A refactor that
composed against an internal copy, or reverted the mutation on exit, would
silently hand consumers the pre-adoption mode and make them generate against the
wrong scale. See `SSoT_CONTRACTS.md` §12.

**Preferred read path.** Consumers should nonetheless prefer the readback:
`PartRender.resolvedByTrack[{musicianId, Backing}].tonalityAdopted` /
`.adoptedTonality`. It is explicit, testable, per-track, and it distinguishes
"adopted to X" from "was already X" — which reading the mutated field cannot.
The in-place mutation is the compatibility guarantee; the readback is the
supported interface.

## 3. Meter normalization contract

Backing runtime follows the package-wide rule:

- **Part meter is authoritative**
- progression assets are not silently treated as more authoritative than the current part
- adaptation should preserve meaningful bar-relative position rather than mutating authoring assets globally

**Application sites and field-copy hazard (RUNTIME-REQUALITY).** Two data-level
transforms run on the runtime clone of a progression, in this order:

1. TS/subdivision reprojection (this section);
2. `ChordProgressionRequality.ApplyDiatonicRequality` against the part's FINAL
   tonality — the PART's tonality, which is card authority and is never
   reverted by the asset's `tonalities` metadata (TONFILTER-1), so the mode
   the listener actually gets is the one the qualities are resolved to.

**The second transform (requality boundary).** It applies the full harmonic
publication pipeline (`ChordProgressionRequality.ApplyDiatonicRequality`, same
entry point): **A** core requality (policy-driven; unchanged) → **B** the color
table (policy + `useColorTable`; REQUALITY-2) → **C** secondary dominants
(per-event opt-in; SECDOM-1, active under ANY policy). Contract order, pinned
by tests: TS/subdivision reprojection FIRST, then A→B→C, materialized in a
single clone-if-changed. The reprojection's field-copy list includes
`useColorTable` and `cadence` (asset) and `hasAppliedTarget` /
`appliedTarget` (event) — hazard F-NORM-DROP, verified in smoke with
`sub x1 → x4`.

Both happen inside the same clone/publication step, so the don't-overwrite
publication guard still compares against the ORIGINAL asset and every
shared-channel consumer (bass, melody) sees the transformed data. The second
site is `SongOrchestrator.TrySeedDefaultProgression` (the backing-less path,
§5.5 of the Orchestration SSoT).

> **Field-copy hazard (F-NORM-DROP, found in verification).** The reprojection
> does NOT clone with `Instantiate`; it builds a fresh `ChordProgressionData`
> and copies fields ONE BY ONE. Any field omitted there silently reverts to its
> default on the runtime clone. `qualityRenderPolicy` was initially omitted,
> which made requality inert for every progression that needs normalization —
> i.e. nearly all of them, since authoring writes `sub x1` and the composer
> normalizes to `x4`. **Any new `ChordProgressionData` field must be added to
> that copy list.** Pinned by
> `ChordProgressionRequalityTests.PolicySurvivesFieldByFieldCloning_NormalizationParity`.
> **The copy list includes `UnityEngine.Object.name`** — see §3.1. It is not a
> serialized field, which is exactly why it was missed for four batches.

### 3.1 Clone identity contract (MGP-TRIAGE-ALWTTT-R3, E3)

**Invariant.** Every runtime clone of a `ChordProgressionData` that reaches the
shared progression channel carries the PRE-CLONE asset name. Consequently
`PartRender.sharedProgressionData.name == PartRender.sharedProgressionAssetName`
on every precedence step: `RenderOverride`, `CardOverride`, `CardPalette`,
`TrackParameters`, `Procedural`, `HostDefault`.

**What was broken.** `NormalizeProgressionForPartIfNeeded` builds its clone from
`ScriptableObject.CreateInstance`, which leaves `.name` EMPTY, and never copied
it. That clone is published to the shared cache and snapshotted onto
`sharedProgressionData`, so consumers received a nameless object. The remaining
`Instantiate` sites (card override, card palette, per-render override, library
template) had the milder form of the same defect: a `(Clone)` suffix instead of
the asset name.

**Not source-specific.** ALWTTT observed it on `CardPalette` and left
`CardOverride` unverified. The distinction does not exist: the loser is
normalization, not the source, and normalization fires on nearly every render
(`sub x1` authored, `x4` wanted). The already-correct sites — `SeedDefaultCore`,
`ApplyDiatonicRequality`, the P7 snapshot — all followed the no-`(Clone)`
convention already; these four had simply been missed.

**Not the same thing as `sharedProgressionAssetName`.** That readback field was
correct throughout on every source. The reported name and the clone's object
identity are separate surfaces; only the latter was broken.

**Readback taxonomy note (found while pinning this).**
`ResolvedSource.TrackParameters` is effectively UNREACHABLE for Backing through
the orchestrator. Step 2 asks `ctx.GetProgressionForPart` first, and the
orchestrator wires that delegate with an authored fallback
(`SongOrchestrator.FindProgressionForPart`) returning the first Backing track's
`Parameters.Pattern`. A Backing track carrying its own authored progression is
therefore always served by the cache delegate and reports
`SharedProgression`; the `else if (cfg.Parameters?.Pattern is
ChordProgressionData)` branch below is dead on that path. It remains reachable
for a SECOND Backing track in the same part (the fallback returns only the
first one's Pattern) and for composers driven with a null
`GetProgressionForPart`. Behaviour is correct; only the taxonomy is
misleading, since a host reading the readback cannot distinguish "authored on
my own track" from "another track published it". NOT changed here — changing
either the fallback or the enum is a runtime decision, not a documentation one.

Test surface: `Tests/Editor/ChordProgression_CloneIdentityTests.cs` (one test
per REACHABLE precedence step, plus the impose-a-published-clone round trip
that mirrors the host's JAM-1 carry).

## 4. Boundary with authoring

This SSoT defines runtime behavior only.

The authoring-side meaning of progression assets, palettes, Roman strings, grid editing and rests is defined in:

- `authoring/SSoT_Authoring_Chord_Progressions.md`

## 5. Boundary with cross-project cards

A concrete backing bundle may be injected by a consuming game, but the package-level truth is:

- runtime consumes backing-oriented data through package-owned inputs and bundle abstractions,
- game-specific card semantics do not redefine backing composer theory.

## 6. Directional modulation hint (one-shot transient)

The composer honors a one-shot directional hint for the first chord of a render
when the consuming project (typically a `PartEffect` such as ALWTTT's
`ModulationEffect`) sets two transient fields on `PartConfig` before the part
is rendered:

- `PartConfig.ModulationOctaveHint : MidiGenPlay.Composition.ModulationOctaveHint`
- `PartConfig.PreviousRootNote : NoteName?`

Default behavior:

- `ModulationOctaveHint.Auto` (the enum default) plus `PreviousRootNote == null`
  preserves prior behavior bit-identically.
- The composer captures both fields at the start of `Compose` and clears them
  immediately so the hint is consumed exactly once per render, regardless of
  which internal render path runs.

When the hint is `Up` or `Down` and a previous root is provided, the composer
overrides the first chord of the render as follows:

1. The first chord is realized as an ascending root-position stack — inversions
   and Drop-2 are skipped for this chord only.
2. The root octave is chosen as the lowest octave whose root pitch is strictly
   above the previous root (`Up`) or the highest octave whose root pitch is
   strictly below (`Down`). The previous root is anchored at the instrument's
   central octave for the comparison.
3. Chords 2..N continue normal voice leading from the constrained first chord.
   The directional bias is not propagated.

### 6.1 Range-limit fallback

If no octave within the instrument's playable range satisfies the strict
direction, the composer clamps the first-chord root octave to the boundary on
the requested side (top for `Up`, bottom for `Down`) and emits a warning when
`MidiGenPlayConfig.logGenerator` is enabled. The pitch class still changes, so
the modulation is still audible; the directional "lift" is weakened.

### 6.2 Edge case — degree=1 with `Up` or `Down`

If a modulation resolves to the same root note as the previous tonic (for
example `targetDegree == Tonic`) while a non-`Auto` hint is set, the composer
treats this as a deliberate request to bump the register: `Up` lands the first
chord one octave above the previous root anchor (clamped per §6.1); `Down`
lands one octave below. This is preferred over a no-op so that an authored
"Up" request always produces audible motion in the requested direction.

### 6.3 Determinism

The hint is part of the input set. Given the same `SongConfig` (including the
transients at the moment of `Compose` entry) and the same seed, the output is
deterministic. Because the transients are cleared on entry, a second call with
no new modulation request behaves as `Auto` automatically.

### 6.4 Boundary

The two transient fields are package-defined and live on `PartConfig`
(`runtime/SSoT_Runtime_Song_Model_and_Config.md §1.1`). The enum
`ModulationOctaveHint` is package-owned
(`Runtime/CoreScripts/Composition/Data/ModulationOctaveHint.cs`). Consumers
(such as an ALWTTT `ModulationEffect`) write to the transients; the package
consumes them. No consumer is required to use this surface.

## 7. Per-chord inversion hint (voicing pin)

The composer honors a per-chord inversion pin when a consumer sets one
transient field on `PartConfig` before the part is rendered:

- `PartConfig.ChordInversionHints : IReadOnlyList<int?>`

The list is index-aligned to the rendered progression's events. Each entry pins
the voicing of the chord at that event position:

- A `null` entry, a list shorter than the event count, or no list at all means
  that chord is unset: the voicer generates and scores candidates exactly as
  before.
- A value `k` in `0..arity-1` (arity = the chord's voice count) means the voicer
  realizes exactly rotation `k` of the chord's pitch classes (`0` = root
  position, `1` = first inversion, …). Register and spacing remain the voicer's
  responsibility (target-octave choice, `RealizeNear`, and the range clamp are
  unchanged).
- A value outside `0..arity-1` is treated as unset (a safe no-op). It is never
  clamped, so a garbage value cannot silently force root position (D2b = a).

Semantics (batch CQ-A1-OBJ2; decisions D0–D3 plus D2a/D2b):

- **Pin, not bias (D0 = A).** A valid pin yields exactly one candidate — the
  requested rotation — suppressing all alternatives including Drop-2, and
  outranking the `useInversions` / `useDrop2` candidate-set toggles. Pinning
  `0` is therefore *not* equivalent to leaving the chord unset: it forces root
  position.
- **Inversion index, not bass pitch-class (D1 = A).** No figured-bass or slash
  notation enters the Roman DSL or any asset grammar; the pin lives in the
  input set only.
- **Per-chord scope (D2 = A), sticky-per-position (D2a = a).** The pin applies
  at its event position on **every pattern repeat** within the render. It
  addresses the progression's content, which recurs with the pattern — unlike
  the §6 modulation hint, which describes the one-time transition into the
  render.
- **§6 wins on the render's first chord (D3 = A).** When a directional
  modulation hint is active and produces the render's very first chord
  (repeat 0, event 0), the inversion pin is ignored for that one chord only.
  On later repeats, position 0's pin applies normally. This precedence is
  structural in both render loops: when §6 yields the first chord, the voicer
  is never invoked for it.
- The pin applies only on the voice-leading path (`enableVoiceLeading == true`
  with a voicer present). The simple-stack fallback (`RealizeChordSimple`)
  ignores it.

### 7.1 Lifecycle

The field follows the §6 transient lifecycle exactly: `Compose` snapshots it on
entry and clears it immediately, so it is consumed by exactly one render
regardless of which internal render path runs. All chord render paths (inline
card progression, library-selected, and fully procedural) normalize to
progression events, so the index alignment is well-defined everywhere.

### 7.2 Determinism

Default-unset is bit-identical to prior behavior (mirrors §6.3). The pin itself
is RNG-free: a pinned chord yields exactly one candidate, and non-pinned chords
see an unchanged candidate set and scoring order. The hint is part of the input
set: the same `SongConfig` (including the transients at the moment of `Compose`
entry) plus the same seed produces the same output.

### 7.3 Boundary

`PartConfig.ChordInversionHints` is package-defined and lives with the other
transient hints (`runtime/SSoT_Runtime_Song_Model_and_Config.md §1.1`). The pin
is enforced in the voicing layer
(`BasicVoiceLeadingVoicer.GeneratePcCandidates`); `IChordVoicer.VoiceChord`
carries it as an optional trailing parameter (`int? forcedInversion = null`),
so existing callers and alternative voicer implementations compile unchanged.
Consumers write the transient; the package consumes it. No consumer is
required to use this surface.

### 7.4 Start-register determinism (VL-DET-1)

The voicer chooses the **first chord's** starting register in
`BasicVoiceLeadingVoicer.TargetOctave`; every later chord steers near the previous
voicing's average octave and is deterministic given the first. Under a random
`VoiceLeadingConfig.StartRegisterMode` (`RandomAroundCenter`,
`Uniform01AroundCenter`), that first-chord draw uses the **part's deterministic RNG**
— `ctx.rng`, threaded in through the optional trailing `System.Random rng` parameter
of `IChordVoicer.VoiceChord` — **not** the global `UnityEngine.Random`. This keeps
those modes reproducible and inside the SEED-1 "sole per-render entropy" contract
(§ Runtime Generation Orchestration): the package never self-generates per-render
entropy, including in the voicer.

Guarantees:
- **Non-random start modes** never reach the random branches; `rng` is not consumed
  and their output is **bit-identical** to pre-VL-DET-1 behavior.
- **Random start modes** draw from the seeded stream, so two renders with the same
  seed and specs (e.g. the editor smoke window and the runtime runner) are
  **byte-identical**.
- A null `rng` (composer callers always pass `ctx?.rng`; only direct test/tooling
  calls omit it) retains the legacy global-RNG path.

`TargetOctave` returns early for all chords after the first, so at most one draw per
track is taken from `ctx.rng`. The per-chord inversion pin path remains RNG-free
(§7.2); this subsection governs only the start-register selection.

### 7.5 Interaction with Tier-2 reshaping (CA-T2, D-T2-PIN=A)

Tier-2 voicing reshapes (§8.6) run AFTER the voicer, so an inversion pin is
applied to the full voiced chord first and the reshape then acts on the pinned
result. Where the reshape removes the pinned voice — a power chord has no third,
so a pin selecting the third's rotation has nothing to invert — the pin is a
no-op on that chord. Where the pin moved the root or fifth, the reshaped power
chord inherits that placement via the already-inverted bass. The pin path itself
stays RNG-free and voicer-owned (§7.2/§7.3); reshaping owns no pin semantics.

The register-selective figures (`BassUpperSplit`, `Bossa` — §8.6) sit at the
END of this chain and add no rule of their own: "the bass" they anchor on is
simply the lowest note as it stands after the voicer, after the pin, and after
any reshape (D-BOSSA-BASSNOTE=A). A `Down` pin therefore makes them anchor on
the INVERTED bass — that is the defined behaviour, not a conflict. Selection
owns no pin semantics either.

### 7.6 Line planner (WH-1a, 2026-11-27)

Opt-in alternative to the per-chord voicer: the whole progression is planned
as voices before any chord is realized. The planner is `LinePlanner`
(`Runtime/CoreScripts/Composition/LinePlanner.cs`). It is pure and static,
and it mirrors `planner.js` from the WH-1a listening page constant for
constant.

**Gate.** `ChordTrackComposer.PlanLinesIfEnabled` returns null, so the
previous per-chord path runs untouched (byte-identical), unless all of these
hold:
- `VoiceLeadingConfig.enableVoiceLeading` is set;
- `VoiceLeadingConfig.lineMode` is set;
- there is an instrument;
- the progression has events.

The voicing source is resolved as anywhere else: the bundle's
`voiceLeadingOverride`, else the global config. When the gate opens, both
voicing sites use the planned voicing for each `prog.events` entry instead of
calling the voicer. Pins (§7), Tier-2 reshaping (§8.6) and articulation (§8)
then run on that voicing as usual.

**What it plans:**
- a held common-tone **anchor**;
- a **top voice** in contrary motion to the roots;
- an inner **counter-melody**;
- fill voices.

All of it sits in a band whose bottom `L` is the C of the instrument's centre
octave minus 2 (`LinePlanner.BandFor`; piano 3..7 → B♭4).

**Options**, all on `VoiceLeadingConfig`, appended and inert while
`lineMode` is off:

| Field | Default | Effect |
| --- | --- | --- |
| `lineKeepRoot` | false | the root stays below the voicing; off leaves it to the bass on chords of 4+ notes |
| `lineAnchorOnTop` | false | the anchor is the top note |
| `lineDoubleAnchor` | false | the anchor is doubled an octave below |
| `lineAllowSeconds` | **false** | seconds next to the anchor; the default changed from true after the in-game tests on 2026-11-27 |
| `lineLowRegister` | false | the band is one octave lower (`L − 12`) |

**Determinism.** No `ctx.rng` draws. The track seed is only a tie-break hash
key, so the planned voicings are a pure function of the progression, band,
seed and options.

**Chord roots.** `scaleNames[degree]` is transposed by `degreeAccidental`, so
accidentals are relative to the mode (§2.2).

**Tests:** `LinePlannerTests`.
- **Listening verdicts:** `research/2026-11-26-wh1a-pruebas/`. The ear page
  scored 20/20. In-game, the planner clearly won on semitone, minor-third,
  tritone and ii–V–I moves, was neutral on consonant progressions, and drew
  no ✗.

### 7.6b Part length from the progression (JAZZ-ESTILOS-1, 2026-12-20)

`BackingCardConfigSO.adoptProgressionLength` (default off = byte-identical: a progression longer than the
part is cut at its end). On: before anything composes, `SongOrchestrator.AdoptedMeasuresOf` works out which
progression the first such Backing card will play (render override, else the card's pick with the track's
seed) and sets `part.Measures` to the nearest whole number of turns (`AdoptedMeasures`): 12 bars for a blues
in an 8-bar part, 10 for a 10-bar ballad. No change when the progression already fits (2, 4, 8 in 8), when
the host made the part shorter than 8 bars, or above 16 bars. The host's `Measures` is restored after the
render, so cache keys built before it do not move. A host default progression (no Backing card) is not adopted.

### 7.7 Quartal voicings (CUARTAS-1, 2026-12-18)

`BackingCardConfigSO.quartal` (`QuartalSettings`) stacks the chords in fourths in a share of the songs.
`chance = 0` (default) is off: no plan is built and the previous path runs unchanged.

- **Choice.** On/off, size (3, 4, 5 or seeded) and slide are three hashes of the track seed
  (`SongOrchestrator.ResolveQuartalSeed`), never rng draws. A part keeps its voicing for the song.
- **Voicing.** `QuartalPlanner.Plan` (pure): one or two stacks per chord family, usually without the root,
  which the bass plays. Form and octave minimise the movement of the voices over the whole cycle.
  Dominants take 13 and 9, or ♭13 and ♭9 when the part's mode lacks the natural 13th.
- **Precedence.** Ahead of the line planner (§7.6) and, like it, of the inversion pins (§7) and the directional
  hint (§6). With `minorOnly`, the other chords go to the usual voicer.
- **Slide.** Minor chords of two bars or more move one step up the Dorian scale of their own root and back:
  `AlternateBars` (up on every second bar) or `HalfBar` (up on the first half; in odd meters it falls back to
  `AlternateBars`). The event is cut where the stack turns, at both emission sites; only its first segment
  takes the harmonic-rhythm push (§8.9).
- **Register.** The band is MIDI 48–81, moved by octaves for instruments with another range.

## 8. Chord expression / articulation (Tier 1)

CA-T1 adds a post-voicing articulation layer so the same voiced progression
can be rendered with different rhythmic figures. The **articulator** is
strictly Tier 1: rhythm/velocity applied OVER the already-voiced chord. The
articulator never reshapes the voicing and is orthogonal to inversions/Drop-2
(§7) and to the transient hints (§6/§7). **Tier 2** (voicing-*reshaping*
figures) is now built as a SEPARATE pre-articulation seam — see §8.6; it does
its pitch mutation before the articulator runs, so the articulator's
pitch-preserving contract is unaffected.

### 8.1 Selection surface and lifecycle

Selection is a PERSISTENT authored field on the backing card surface
(D-EXP1=A):

- `BackingCardConfigSO.chordExpression : ChordExpressionType` (default `Block`)
- `BackingCardConfigSO.arpeggioRate : ArpeggioRate` (default `Eighth`;
  consumed only by the arpeggio figures)

The field applies to the whole render. It is NOT a transient one-shot hint:
the §6/§7 snapshot-and-clear lifecycle does not apply, and nothing is written
to `PartConfig`. A track with no backing card bundle renders `Block`.

### 8.2 Taxonomy (v1, SD-1=A)

`ChordExpressionType { Block, PerBeat, Offbeat, Staccato, ArpeggioUp,
ArpeggioDown }` (`Runtime/CoreScripts/Composition/Data/ChordExpressionType.cs`).
Member values are serialized in assets and must never be renumbered; Tier 2
extends additively.

- **Block** — one chord struck at the event onset, sustained the full event
  length. Legacy behavior; the bit-identical default (mirrors the §6/§7
  default-unset discipline).
- **PerBeat** — chord re-struck on every meter-anchored integer beat inside
  the event, each hit legato to the next hit / event end. An event starting
  off the beat grid additionally sounds at its onset (a chord change is
  always audible at its onset).
- **Staccato** — the PerBeat grid with each hit capped at 0.5 beat.
- **Offbeat** — ska/reggae upstroke: short (≤0.5 beat) full-chord hits at
  every beat+0.5 inside the event.
- **ArpeggioUp / ArpeggioDown** — voicing notes played one at a time at the
  card's `ArpeggioRate` (`PerBeat`=1, `Eighth`=0.5 (default), `Sixteenth`=0.25
  beats per note), anchored at the event onset, cycling through the
  pitch-sorted voicing (ascending / descending), each note legato to the next
  hit; the final note truncates to the event end. Chord hits always use the
  voicer's note order verbatim; only arpeggio note hits use the sorted copy.

Degrade rule (never-silent invariant): a figure that cannot fit the event —
Offbeat with no offbeat inside the window; an arpeggio on an event shorter
than one hit or on an empty voicing — degrades to a true Block for that
event (legacy emission, including the legacy velocity clamp). No hit ever
overshoots its event window.

### 8.3 Velocity model (SD-3=A, SD-5=A)

Velocity/timing are pure functions of absolute beat position within the Part
meter — the articulator is RNG-free and never consumes `ctx.rng` (consuming
the shared stream would perturb every downstream rng consumer in the same
render). Per hit: `Clamp(round(e.velocity × factor, away-from-zero), 1, 127)`
with factor ×1.00 on bar downbeats, ×0.85 on other integer beats, ×0.80 off
the beat. Block keeps the legacy `Clamp(e.velocity, 0, 127)` — but only while
the CA-V1 jitter is off, which is the default; see §8.7 for the jittered
clamp. Seeded jitter is DELIVERED (CA-V1) and, per D-V1-JIT-SRC=A, it did NOT
fork a child rng: it is a pure mix over (seed, event index, hit index), so
this section's "RNG-free" claim holds verbatim after CA-V1 rather than being
weakened by it.

**Per-figure exception (CA-T2-BOSSA-V2, D-FEEL-ACCENT=A).** The authentic
`Bossa` template (§8.6) supplies its OWN accent tier per template row, reusing
the three factor VALUES above (strong ×1.00 / medium ×0.85 / weak ×0.80) but
assigning them by row rather than by beat position — the surdo weight sits on
beat 2, not the downbeat, which the position curve cannot express and which
the genre requires. Still a pure function of (figure, template row, base
velocity); still RNG-free; the CA-V1 jitter post-pass composes unchanged.
Every other figure keeps the position-derived curve.

### 8.4 Seam and structural both-sites guarantee

`IChordArticulator` / `ChordArticulator`
(`Composition/Interfaces/IChordArticulator.cs`,
`Composition/Articulation/ChordArticulator.cs`). The composer's BOTH chord
emission sites (grid path in `Compose`; `RenderFromProgression`, which also
serves `ComposeProcedural`) replace the legacy `MoveToTime`+`Chord` pair with
the SAME single unconditional `Emit(...)` call. `Block` inside `Emit`
reproduces the legacy pair verbatim; byte-level identity is pinned by
`Tests/Editor/ChordTrackComposer_ArticulationTests.cs`.

**The guarantee is about the ARGUMENTS, not only the call (MGP-ARTIC-RATE-1).**
Both sites must resolve the same per-event values — effective figure, effective
rate, per-event jitter — before the shared call. Identical call shape with
divergent arguments is the failure mode this section previously did NOT
exclude, and it shipped: the grid site kept ARTIC-1's figure gate
(`articRoller != null`) after CA-V1 widened roller construction to fire on
EITHER sentinel, so a card with a concrete figure and `arpeggioRate = Random`
had its authored figure silently replaced by a roll; the same site never
resolved the rate sentinel and never passed the jitter (F-ARTIC-RATE-GRID-1,
-2, -3). Each sentinel must degrade or resolve ONLY its own field: the two
resolutions are independent ternaries over independent substreams, never one
shared "is there a roller" test.

Per-event resolution at BOTH sites is:
```
effectiveExpression = roller != null && chordExpression == Random
                        ? roller.NextFigure() : chordExpression
effectiveRate       = roller != null && arpeggioRate    == Random
                        ? roller.NextRate()   : arpeggioRate
```
with `velocityJitter.ForEvent(eventIndex)` as `Emit`'s trailing argument.

**Verification rule (the load-bearing lesson).** Seam-level tests cannot pin
this. The roller and `PlanHits` were correct throughout; the defect lived only
in what the composer handed them, so the entire CA-V1 suite stayed green while
authored figures were being discarded at render time. Any contract asserting
cross-site equivalence must be pinned by a test that drives EACH SITE
end-to-end and asserts on EMITTED notes — the BASS-WALK-1 verification lesson
raised from the `Hit.NoteIndex` seam to the composer.
`Tests/Editor/ChordTrackComposer_ArticRateIndependenceTests.cs` does this for
the grid site; `Tests/Editor/ChordMarkerParityTests.cs` covers the `chd:`
marker half across both.

**Defensive assertion (D-MGP-ARTIC-2=B).** Both sites emit ONE warning per
render — never per event — if either sentinel is present with no roller to
resolve it, i.e. exactly the state §8.5 declares impossible. This is an
assertion on the roller gate, not a degrade path. The per-event figure degrades
of §8.2 stay silent by design: "never-silent" there means *never produces
silence*, not *always warns*.

`ChordArticulator.PlanHits` is the internal pure planning seam (the test
surface); `Emit` is a thin PatternBuilder translator. `ArpeggioFits(durBeats,
rate)` exposes the arpeggio degrade predicate as a pure static (BASS-WALK-1,
D-WALK-FIT=A) so consumers that must stay monophonic can avoid handing a
multi-note voicing to a plan that will degrade to `Block`; it is a read-only
view of the existing rule, not a new one.

**Selection vocabulary (`Hit.NoteIndex`).** A planned hit names WHICH of the
notes handed to `Emit` sound; it never names a pitch. The vocabulary is closed
and translated by EXACT match:

- `-1` — the full chord, in the voicer's order verbatim.
- `-2` — the UPPER VOICES: every note strictly above the lowest pitch of the
  voicing (CA-T2-BOSSA, D-BOSSA-SEL=A). A degenerate voicing in which no note
  is strictly higher falls back to the full chord (never silent).
- `>= 0` — one note of the direction-sorted voicing (ascending for
  `ArpeggioUp` and for the register-selective figures `BassUpperSplit` and
  `Bossa`, descending for `ArpeggioDown`).

Any other negative value is undefined and emits the full chord. The exact-match
translation is deliberate: a blanket `NoteIndex < 0` test would silently render
a subset sentinel as a full chord — green plan tests, wrong MIDI. This is the
BASS-WALK-1 verification lesson applied at the seam, and every probe for a
selection figure asserts on the EMITTED notes, not on pre-emission variables.

Extending this vocabulary does not weaken §8's pitch-preserving contract:
"pitch-preserving" means the articulator never alters a pitch VALUE, not that it
never chooses among the values it is given — it has selected single notes since
CA-T1. All figure math builds
on the Part-derived `beatSpan`/`beatsPerBar` (meter authority, §5 of
`SSoT_CONTRACTS.md`), never on asset values. The selection is threaded as
parameters through `ComposeProcedural` → `RenderFromProgression` (MOD-DIR-1
pattern); `ITrackComposer` is unchanged. Runtime-only; no editor APIs.
Per-event `chd:` markers are unaffected (one marker per event, not per hit).

The engine is reused by the monophonic bass consumer (CA-F2):
`BassTrackComposer` invokes the same `Emit` seam at its single emission site
with a 1-note voicing. Consumer semantics (card surface, monophonic figure
meaning, the recorded bass meter deviation) live in
`runtime/SSoT_Composer_Bass_Track.md`; this section owns only the engine
contract.

### 8.5 Random selection policy (MGP-ALWTTT-ARTIC-1)

`ChordExpressionType.Random` (member value `6`, appended; values 0..5 are
serialized and unchanged) is a selection-policy SENTINEL, not a figure. It is
resolved composer-side, per chord event, by `RandomArticulationRoller`
(`Runtime/CoreScripts/Composition/Articulation/RandomArticulationRoller.cs`);
the articulator NEVER receives `Random` — if it leaks (e.g. a bassline card
selects it before the bass roll is wired), `ChordArticulator.PlanHits`
degrades it to `Block` (never silent). SD-3=A stands: the articulator itself
remains RNG-free.

**Stream.** The roll draws from a DEDICATED stream seeded by
`SongOrchestrator.ResolveArticulationSeed(ctx.trackSeed)` (FNV-1a over
`"{trackSeed}|artic"`), fully derived from the SEED-1 base seed
(`seedOverride ?? defaultSeed`) and independent of `ctx.rng` — voicing and
progression draws are untouched, so toggling a card Fixed<->Random changes
articulation only, never voicings. Same seed => identical roll sequence =>
bit-identical render (the consumer held-loop replay guarantee). Composers
invoked outside `GenerateOne` see `trackSeed = 0` — still deterministic.

**Granularity (SD-1=A).** One knob, `BackingCardConfigSO.randomRerollChance`
(float 0..1, default 1, clamped): the first chord event always rolls a
figure; every subsequent event draws one gate (`NextDouble`), re-rolling iff
gate < chance. `1` = fresh roll per chord event; `0` = one figure for the
whole render (per-loop variety then comes from the host's per-render
`seedOverride`, §5.1 of the orchestration SSoT); intermediates = per-chord
change probability. Draw discipline is fixed and documented: first event =
1 figure draw; each later event = 1 gate draw + 1 conditional figure draw.
Per-chord rolling cannot fight voice-leading: articulation is post-voicing
(§8 orthogonality).

**Pool (D4=A / SD-2=A; CA-T2 D-T2-POOL=A′).** Default: uniform over exactly the
concrete members with value < `Random` (the six Tier-1 figures, `Block`
included). Tier-2 members (appended after `Random`, value ≥ 7) do NOT enter the
pool AND are NOT admissible via `randomFigureWeights` in v1: `BuildWeightTable`
ignores any entry whose figure value is ≥ `ConcretePoolSize` (== `Random`), so
the roller stays Tier-1-only by construction (the roll selects an articulation
*rhythm*; Tier-2 *reshaping* lives in a different seam, §8.6). Admitting Tier-2
into the roll is deferred. Optional per-card weighted pool
`BackingCardConfigSO.randomFigureWeights : List<ChordExpressionWeight>`
(struct `{figure, weight}` in `ChordExpressionType.cs`): entries DEFINE the
pool (unlisted figures excluded); weight <= 0 excludes; duplicate figures
sum; `Random` entries are ignored; a degenerate list falls back to the
uniform pool with a one-time construction warning (never silent). Figure
picks use one `NextDouble` over the cumulative table (one-draw-per-pick
idiom).

**Rate axis (CA-V1, supersedes D5).** `ArpeggioRate.Random` (member value `3`,
appended; values 0..2 are serialized and unchanged) is the exact mirror of the
figure sentinel: a selection policy, not a rate, resolved composer-side by
`RandomArticulationRoller.NextRate()`. It is INDEPENDENT of the figure axis —
a fixed figure with a random rate consumes zero figure draws, and vice versa.

- **Stream (D-V1-RATE-STREAM=A).** Its own substream,
  `SongOrchestrator.ResolveArticulationRateSeed(ctx.trackSeed)` (FNV-1a over
  `"{trackSeed}|articrate"`). Toggling the rate sentinel therefore cannot shift
  a single figure roll — the same orthogonality the articulation stream has
  against `ctx.rng`, applied one level down. Test-pinned
  (`RateRoll_DoesNotPerturbTheFigureSequence`).
- **Granularity (D-V1-RATE-GRAN=A).** The SAME `randomRerollChance` value drives
  both axes; the draws come from separate streams. `0` = one rate for the whole
  render (per-pattern variety via the host's per-render `seedOverride`), `1` =
  a fresh rate per chord event, intermediates = per-chord change probability.
  Draw discipline mirrors the figure roll exactly: first event 1 pick, each
  later event 1 gate draw plus a conditional pick.
- **Pool (D-V1-RATE-POOL=A).** Uniform over exactly the concrete members with
  value < `Random` (`PerBeat`, `Eighth`, `Sixteenth`), one draw per pick. There
  is deliberately NO weight list for rates in v1; the figure-weight machinery is
  not duplicated.
- **Degrade.** A leaked `ArpeggioRate.Random` resolves to `Eighth` in
  `ChordArticulator.ArpeggioIntervalBeats` (never silent), the same defensive
  posture as the figure sentinel's Block-degrade.

The rate sentinel is consumed by the arpeggio figures AND by Tier-2 `Chugging`
(which overloads `arpeggioRate` as its pulse rate, §8.6) — no extra rule was
added for that overload.

**Bar-plan schedules (MGP-ARTIC-SCHED-1).** Opt-in per card; the default is
byte-identical. `BackingCardConfigSO.articulationSchedule :
ArticulationSchedule` (enum in `ChordExpressionType.cs`, append-only:
`PerEvent = 0`, `HoldThenTurn = 1`, `AlternateBars = 2`) decides how the
figure axis lays its rolls over the part. It is read ONLY when
`chordExpression == Random`; a fixed figure builds no figure roll and ignores
it.

- **PerEvent (default).** The granularity rule above, unchanged. The composer
  now calls `NextFigure(barIndex)`, which under `PerEvent` ignores the bar and
  is exactly `NextFigure()` — same draws, same render (test-pinned at the roller
  and at the composer).
- **HoldThenTurn.** Figure A on the first N−1 bars of every N-bar phrase, figure
  B on the last bar (the turn before the phrase returns).
  N = `articulationPhraseBars` (default 4; clamped to ≥ 2).
- **AlternateBars.** A and B alternate in blocks of
  `articulationAlternateEvery` bars (default 1 = ABAB; 2 = AABB; clamped to
  ≥ 1).
- **Draws (D-SCHED-DRAW).** On the articulation stream (never `ctx.rng`, never
  the rate stream): the first figure request draws A (one `NextDouble` over the
  weight table) and B (one `NextDouble` over the same table with A removed, the
  rest keeping their relative weights). Exactly two draws per render, whatever
  the bar count or the chance; every later request is a pure lookup. B ≠ A
  whenever the pool has two or more figures; a single-figure pool plays that
  figure throughout (never throws, still two draws).
- **Reroll chance (D-SCHED-REROLL=A).** Ignored under a plan: A and B are fixed
  for the render. Per-loop variety comes from the host's per-render
  `seedOverride`, as with `randomRerollChance = 0`.
- **Bars (D-SCHED-BAR).** `ChordTrackComposer.BarIndexOf(startBeats,
  beatsPerBar)`: 0-based, absolute in the part (it keeps counting across
  progression repeats), from the Part meter (§5 of `SSoT_CONTRACTS.md`), so 3/4
  and 5/4 bars count correctly. Same helper at both emission sites (§8.4). An
  event that spans bars starts with the figure of the bar it STARTS in.
- **Split (D-SCHED-SPLIT, MGP-ARTIC-SCHED-2, 2026-11-22).** Under a plan, an
  event that crosses a bar whose plan figure differs is split at that bar
  boundary and the remainder is re-articulated with the new figure (same
  voicing, same rate, the segment's own jitter derivation). Found by ear in
  ALWTTT (F-SCHED-1): with 2-bar chords on bars 0, 2, 4, 6, HoldThenTurn N = 4
  never reached its turn. `ChordTrackComposer.ResolveFigureSegments`, shared by
  both sites. PerEvent and fixed figures never split (byte-identical); a split
  costs no draw (the plan is still two) and adds one history entry per segment,
  so `resolvedFigures` lists segments, not events, under a plan.
- **Anchor (D-SCHED-ANCHOR=A).** Phrases and blocks start at bar 0, the same
  anchor as the drum planner's `fillEveryNMeasures` (fills on bars N−1, 2N−1,
  …). With `articulationPhraseBars == fillEveryNMeasures` the turn lands on the
  fill bar by construction; there is no automatic coupling to the rhythm card
  (D-SCHED-FILL=A). A phrase longer than the part never reaches its turn: the
  whole part plays A, as a fill period longer than the part plays no fill.
- **Rate axis.** Unaffected: a Random rate stays per event under any schedule.
- **Random sentinel (D-SCHED-1=B, MGP-ARTIC-SCHED-3, 2026-11-22).**
  `ArticulationSchedule.Random = 3` (append-only) is a selection sentinel: each
  render draws `PerEvent` or `HoldThenTurn` 50/50 (D-SCHED-RND-POOL) with one
  `NextDouble` on its own stream `SongOrchestrator.ResolveArticulationScheduleSeed`
  (`"|articsched"`), so it never shifts the figure plan, the rolls or the rate
  stream; per-loop variety follows the host's per-render seed.
  `ChordTrackComposer.ResolveSchedule` resolves it before the roller is built
  (the roller degrades an unresolved sentinel to PerEvent). A Random render is
  byte-identical to a render of the schedule it resolved to (test-pinned).
  Readback: `ResolvedTrackChoice.articulationSchedule` (never Random) and
  `articulationScheduleFromRandom`.
- **Bass (D-SCHED-BASS=B, wired in SCHED-3).** Same fields and rules on
  `BasslineCardConfigSO`; see `SSoT_Composer_Bass_Track.md`.
- **Observability.** `History` (and so `resolvedFigures`) records the planned
  figure per chord event; `DescribeRolls` prefixes `plan=<schedule>/<n> A=… B=…`.

Per-event `chd:` markers are unaffected by either axis (they are stamped
outside the `Emit` call, one per event). Test surface, in two layers:

- **Seam** — `Tests/Editor/ChordTrackComposer_RandomArticulationTests.cs`
  (seed-seam goldens, roller determinism/variance in the SEED-1 idiom, knob
  semantics, weight-table rules, rate-roll semantics + stream orthogonality,
  `PlanHits(Random)==PlanHits(Block)`).
- **Composer** — `Tests/Editor/ChordTrackComposer_ArticRateIndependenceTests.cs`
  (MGP-ARTIC-RATE-1). Drives the GRID emission site end-to-end with a real card
  and asserts on emitted notes: the 2×2 sentinel matrix (concrete/Random figure
  × concrete/Random rate), byte-identity of every rate-inert figure across all
  four rate values, `resolvedFigures == null` for a rate-only random render
  (the R4 clarification below, now test-pinned), figure-sequence invariance
  under the rate knob, and that a rolled rate actually REACHES the articulator
  rather than being dropped. The seam layer alone is insufficient and was
  green throughout F-ARTIC-RATE-GRID-1 (§8.4).
- **Schedules** — `Tests/Editor/ChordTrackComposer_ArticulationScheduleTests.cs`
  (MGP-ARTIC-SCHED-1). Both layers: `PerEvent` identity with the ARTIC-1 draws,
  plan shapes, the two-draw budget, B ≠ A and pool edges at the roller; at the
  GRID site, off = identical render, plan figures on the right bars across
  repeats and in 3/4 and 5/4, a fixed figure ignores the plan, same seed = same
  notes.

The roller's resolved figure history (`RandomArticulationRoller.History`,
observability-only, no extra draws) is snapshotted into the backing track's
`ResolvedTrackChoice.resolvedFigures` for the Ask A readback (MGP-ALWTTT-DBG-1);
fixed articulation reports null figures. **CA-V1 clarification (R4):** a
rate-only random render builds a roller whose FIGURE history stays empty; an
empty history reports `null` too, so "fixed articulation reports null figures"
remains literally true. The readback was deliberately NOT extended to rates or
to jitter — the rate history (`RateHistory`) is observability-only and feeds the
`logGenerator` trace, and the jitter is not a discrete choice (its seed is
derivable from `trackSeed`).

### 8.6 Tier-2 voicing-reshaping figures (CA-T2)

Tier-2 figures mutate PITCH (not just rhythm), so they cannot live in the
pitch-preserving articulator (§8.3/§8.4). A dedicated pre-articulation seam
`IChordReshaper` / `ChordReshaper`
(`Composition/Interfaces/IChordReshaper.cs`,
`Composition/Articulation/ChordReshaper.cs`) runs between `VoiceChord` and the
articulator's `Emit` at BOTH emission sites, transforming the voiced note list.
Non-Tier-2 expressions (all Tier-1 figures, `Block`, the `Random` sentinel) are
identity — the input voicing is returned unchanged, so every CA-T1 path stays
byte-identical (D-T2-SEAM=B: voicer owns register/inversions/Drop-2, articulator
owns rhythm/velocity, reshaper owns the pitch reduction, each doing exactly one
job).

**Members.** `ChordExpressionType` gains `PowerChord = 7` and `Chugging = 8`
(D-T2-SCOPE=A: the two voicing-RESHAPING figures shipped in the CA-T2 batch),
`BassUpperSplit = 9` (CA-T2-BOSSA, the register-SELECTIVE figure that batch
deferred — shipped there as `Bossa` and RENAMED by CA-T2-BOSSA-V2,
OD-BOSSA-7=A/-7a=A, value intact) and `Bossa = 10` (CA-T2-BOSSA-V2, the
AUTHENTIC bossa comping template). All are appended after `Random`; values
0..9 are serialized and unchanged; none is ever renumbered. The rename is
name-only: enums serialize by VALUE, the member is never parsed or persisted
by NAME anywhere in the package (verified before renaming), so no authored
asset changed meaning.

Tier 2 therefore contains two different KINDS of figure, and the distinction is
what decides where each one lives:

- **Voicing-reshaping** (`PowerChord`, `Chugging`) — mutate pitch values, so
  they need the reshaper seam.
- **Register-selective** (`BassUpperSplit`, `Bossa`) — mutate nothing; they
  choose WHICH of the voiced notes sound WHEN, so they live entirely in the
  articulator's selection vocabulary (§8.4) and the reshaper is IDENTITY for
  them (by exclusion: any non-reshaping member is returned unchanged, so the
  CA-T2-BOSSA-V2 append required no reshaper edit).

- **PowerChord** — drops the chord's third to leave root + perfect fifth
  (+ octave), anchored at the root pitch at or below the voicing's bass (so the
  reduction stays in the chord's register regardless of the voicer's inversion
  choice). Rhythm is `Block` (one sustained hit).
- **Chugging** — the same power-chord reshape, re-struck at the card's
  `ArpeggioRate` (D-T2-RHYTHM=A: `arpeggioRate` is overloaded as the chug pulse
  rate — no new field). The pulse is emitted by the articulator's
  pitch-preserving `ChordPulsePlan` (full-chord hits at the arpeggio interval,
  anchored at the event onset; events shorter than one hit degrade to `Block`).
- **BassUpperSplit** — register-selective split (CA-T2-BOSSA, D-BOSSA-HOME=A;
  renamed from `Bossa` by CA-T2-BOSSA-V2 — the regular alternation below is a
  register split, not the bossa comping rhythm, F-BOSSA-FEEL). The
  voicing's LOWEST note anchors the event onset and each bar downbeat strictly
  inside the event, legato to the next low hit or the event end; the UPPER
  VOICES are struck short (≤0.5 beat) on every beat+0.5 inside the event —
  `Offbeat`'s grid and hit length exactly. `arpeggioRate` is IGNORED
  (D-BOSSA-RHYTHM=A: a fixed v1 template, not a rate-driven figure). The v1
  template is a REGULAR alternation — low on every bar downbeat, uppers on
  every offbeat — a register split, useful in its own right (a calm upstroke
  feel); the authentic bossa rhythm is the `Bossa` bullet below
  (F-BOSSA-FEEL → CA-T2-BOSSA-V2). The reshaper is identity: the split is pure
  selection via `Hit.NoteIndex` (`0` = lowest of the ascending sort, `-2` =
  uppers, §8.4), so no pitch is created or altered.
  **Which note is "the bass" (D-BOSSA-BASSNOTE=A):** the lowest note as it
  stands when the articulator receives it — i.e. AFTER the voicer, AFTER the §7
  inversion pin, AFTER any Tier-2 reshape. No new precedence rule; see §7.5.
  **Degrades to `Block`** for the whole event when the voicing has ≤1 note
  (nothing to split — this is what a bassline card selecting `Bossa` always
  hits) or when no offbeat fits the event: a bass-note-only sustain would be a
  drastic and unintended register change, so the event falls back to the full
  chord (never-silent invariant, and the register-safety rule below).
- **Bossa** — the AUTHENTIC bossa nova comping figure (CA-T2-BOSSA-V2,
  D-FEEL-HOME=A / D-FEEL-SCOPE=A): the lab spec's `basico_solo` 1-bar pattern
  as a fixed 5-row template over a bar-length cycle anchored at absolute
  beat 0 (cycle position = position mod `beatsPerBar`, the same absolute-beat
  convention as §8.3's downbeat test; a chord change mid-cycle INHERITS the
  phase and never resets it). Rows (cycle-relative `pos × dur`, role, tier):
  LOW `0.0×2.0` medium · UPPERS `0.0×1.0` medium · UPPERS `1.0×1.5` weak ·
  LOW `2.0×2.0` **strong** (the surdo weight — on beat 2, NOT the downbeat) ·
  UPPERS `2.5×1.5` **strong** (the syncopation, sustained to the cycle end;
  deliberately NO attack on beat 3). LOW = index 0 of the ascending sort,
  UPPERS = the `-2` sentinel — the same closed §8.4 vocabulary as
  `BassUpperSplit`; no `FULL` row in this template (where both roles attack at
  `0.0` they are two hits, low-first, with different durations).
  **Accent model (D-FEEL-ACCENT=A):** velocities are TEMPLATE-supplied tiers
  reusing the SD-5 factor values (strong ×1.00 / medium ×0.85 / weak ×0.80),
  a documented per-figure exception to §8.3's position-derived curve — see
  §8.3. `arpeggioRate` is IGNORED. **Meter (shorter than 4/4):** rows at or
  after the bar length are dropped and every duration clips at the cycle end
  (3/4 keeps all five rows with the `2.0`/`2.5` rows truncated; 2/4 keeps the
  first three). **Windowing (D-FEEL-TIE=A):** no hit ever overshoots the
  event window; the next cycle re-attacks at `0.0`, so truncating at the
  boundary is perceptually legato-to-the-next-attack. An onset that lands
  between template rows gets a LOW hit (medium tier) legato to the first
  template attack — a chord change must always be heard at its onset.
  **Degrades to `Block`** for the whole event when the voicing has ≤1 note,
  when `beatsPerBar ≤ 0` (no bar to cycle on), or when the window contains no
  UPPERS attack (a bass-only fragment would be a silent register shift —
  F-WALK-REG; mirror of `BassUpperSplit`'s OD-BOSSA-4 rule).
  D-BOSSA-BASSNOTE=A applies unchanged: "the lowest note" is the voicing as
  received, post-voicer, post-§7 pin, post-reshape (§7.5).

**Composition contract.** The reshaper mutates pitch; the articulator still owns
rhythm AND selection. The selected expression is passed straight to `Emit`: the
articulator degrades a leaked `PowerChord` (and `Random`) to `Block`, renders
`Chugging` as the chord pulse, and renders `BassUpperSplit` and `Bossa` as
their register-selective plans — so it never emits a Tier-2 *pitch* while
still carrying the Tier-2
*rhythm* or *selection* where one exists. Both emission sites keep the SINGLE
unconditional `Emit` (a reshape is a transform on the emitted voicing, a
selection is a value in the plan — neither is a per-site branch);
`lastVoicing` and the first-chord pitch stash keep the full harmonic voicing, so
voice-leading continuity is unaffected. Reshapes and selections are
deterministic and RNG-free (same discipline as Tier-1). All Tier-2 members are
excluded from the §8.5 Random pool (D-T2-POOL=A′).

**Why a register-selective figure did NOT get its own emit path.** The rejected
alternative was a reshaper-owned emission route. It would have broken two
invariants at once: the reshaper would stop being a pure list transform and
become an emitter, and the single unconditional `Emit` would gain a per-site
branch. Extending the articulator's selection vocabulary (§8.4) instead costs
one sentinel and leaves every composer file untouched (D-BOSSA-HOME=A).

**Register safety (F-WALK-REG).** A figure that changes WHICH notes sound
changes the effective register of the output even when it invents no pitch.
Both register-selective figures are subject to this by definition, so their
degrade rules are written to
avoid silent register shifts (an event that can only place the low note falls
back to the full chord rather than rendering bass-only), and its emitted pitch
set is by construction a SUBSET of the voicing handed to `Emit` — verifiable on
the rendered MIDI, which is where such changes must be checked.

**Precedence vs §7.** See §7.5 — the reshape runs after the inversion pin.

**Delivered (CA-T2-BOSSA → CA-T2-BOSSA-V2).** The bossa bass/upper split spun
out of CA-T2 shipped in CA-T2-BOSSA; on listening it turned out to be a
register split rather than the bossa comping rhythm (F-BOSSA-FEEL), so
CA-T2-BOSSA-V2 renamed it `BassUpperSplit` (value 9 intact) and delivered the
AUTHENTIC figure as `Bossa = 10` from a sourced rhythmic specification (the
lab spec's `basico_solo` pattern — reference material, not implementation
authority). Both earlier deferral premises are now settled by code:
register-selective emission needed only a wider selection vocabulary (§8.4),
and bar-cycle math needed only the absolute beat position `PlanHits` already
receives — no new input, no new seam.

**Deferred — refinements of the authentic figure**, each blocked on a decision
or an input, none on the seam (§8.4 already expresses LOW/UPPERS/FULL):

- **The 2-bar patterns** of the spec (`sincopado_2c_anticipacion`,
  `baja_densidad`, `clave_bossa_pedagogica`) and the alternating pattern 5.
  Bar PARITY is derivable from absolute position; the open question is the
  cycle's phase ANCHOR (the Part start is the lab-blessed v1 approximation;
  phrase detection is explicitly rejected for v1 — spec §6.1).
- ~~**Harmony-carrying anticipation**~~ (spec §6.3(b), `carries_next_harmony`):
  **resolved by WH-1b (2026-11-28, §8.9)** — not inside the template, but by
  the shared harmonic-rhythm plan: the pushed first hit of the next event
  sounds the next chord (its own voicing) across the barline, for every
  figure. The template's own cycle-final attack is unchanged.
- **LOW_ALT — root/fifth bass alternation** (spec §7.1, the one real
  vocabulary limitation): a second low role ("the second-lowest note" or an
  explicit fifth). The lab blesses root-only as documented real practice.
- **Muted ghost strokes** (spec §7.2): a pitchless percussive role.
  Dispensable without identity loss per the lab.

Recorded, not scheduled. Nothing here reopens a shipped contract.

Test surface: `Tests/Editor/ChordTrackComposer_ArticulationTests.cs` (reshape
drops the third / identity on non-Tier-2 expressions; `ChordPulsePlan`
full-chord pulse count; `PlanHits(PowerChord) == PlanHits(Block)`; for `BassUpperSplit`:
the low/upper grids in 4/4 and 3/4, the multi-bar re-strike, the off-grid onset,
all three degrades, no-overshoot, rate-independence at MIDI-byte level, jitter
composition, and — the load-bearing one — an EMITTED-MIDI probe asserting that
the downbeat carries exactly the lowest voiced pitch and each offbeat exactly
the non-lowest pitches). The `ChordExpressionType` member count and Tier-2 tail
are pinned in `Tests/Editor/BassTrackComposer_ArticulationTests.cs` as an
append tripwire: any future append must update it deliberately. For the
authentic `Bossa` template (CA-T2-BOSSA-V2), 15 further tests: the exact
5-row plan (positions, durations, roles AND tiers), the surdo inversion
(beat 2 louder than the downbeat — the test that fails if D-FEEL-ACCENT
regresses), no-attack-on-beat-3 with the syncopation sustained to the cycle
end, two identical cycles over a 2-bar event, mid-cycle onset phase
INHERITANCE (no reset), the low onset-fallback hit, meter clipping in 3/4 and
2/4, all four degrades, no-overshoot, byte-level rate independence, jitter
composition, and the emitted-MIDI probe (attack-time groups: full set at 0.0,
uppers at 1.0, lowest pitch alone at 2.0, uppers at 2.5 — and nothing on
beat 3). The tripwire now pins `BassUpperSplit = 9`, `Bossa = 10`, member
count 11, and pool exclusion for BOTH.

### 8.7 Seeded velocity jitter (CA-V1)

Opt-in per-hit velocity humanization, layered over the §8.3 accent curve.
Surface: `BackingCardConfigSO.velocityJitter : int` (`[Range(0,32)]`, default
`0`) and the same field on `BasslineCardConfigSO`; persistent card-level, whole
render, no snapshot-and-clear (D-EXP1=A, as everywhere in §8).

**Source (D-V1-JIT-SRC=A) — the load-bearing decision.** The jitter is a PURE
FUNCTION of `(seed, event index, hit index)`, not a draw from a stateful
stream, carried by the value type
`Runtime/CoreScripts/Composition/Data/VelocityJitter.cs`. Consequences, all
contract-level:

- The articulator stays pure and RNG-free. **SD-3=A is unchanged, not
  relaxed**: there is no draw order inside the articulator that could be
  perturbed, so the §8.4 both-sites guarantee and the bass's §2 draw contract
  are structurally safe rather than carefully avoided.
- Immune to draw-order coupling: changing an earlier event's figure, rate or
  hit count does not shift any later event's jitter.
- Integer-only mixing, so goldens are exactly pinnable across .NET versions —
  unlike `System.Random`, which is only runtime-stable (which is why the §8.5
  roller tests use the variance idiom and these do not).

**Seed.** `SongOrchestrator.ResolveVelocityJitterSeed(ctx.trackSeed)` (FNV-1a
over `"{trackSeed}|articvel"`), a third articulation substream alongside
`|artic` and `|articrate`. Because `trackSeed` already folds in role and
musicianId, backing and bass on the same part jitter independently by
construction.

**Application (D-V1-JIT-SCOPE=A, D-V1-JIT-SHAPE=A).** The composer builds one
render-level `VelocityJitter`, scopes it per chord event via `ForEvent`, and
passes it as `Emit`'s optional trailing parameter — the extension route the
CA-T1 seam contract recorded (the `IChordVoicer.VoiceChord` `forcedInversion`
precedent), so the signature was extended, not changed. `PlanHits` applies it
as a POST-PASS over the planned hits (`ApplyJitter`), indexed by hit position;
no figure branch knows about it. The offset is an integer uniform over
`[-n, +n]`.

- Applies to ALL figures **including `Block`** — humanizing a block render is
  the primary use case.
- Clamp: `1..127` on every jittered hit (a jittered velocity 0 would be
  note-off semantics). `Block`'s legacy `0..127` clamp therefore applies only
  with jitter off.
- Timing, hit count and note indices are never touched.
- `velocityJitter == 0` (default, and any absent card) returns the planned list
  BY REFERENCE: pre-CA-V1 bit-identity is **structural**, not an empirical
  property to re-verify.

**Orthogonality.** The jitter axis is independent of the §8.5 sentinels: it
works with a fixed figure and a fixed rate, and it is not part of the roll.
Same seed => same jitter => byte-identical render.

Test surface: `Tests/Editor/ChordTrackComposer_VelocityJitterTests.cs`
(substream goldens and mutual distinctness, exact jitter goldens, bound and
range coverage, event/hit fold asymmetry, default-jitter identity across every
enum member, golden velocities for `Block` and `PerBeat`, both clamps,
timing/note-index invariance, determinism, rate-sentinel degrade). That file
pins the jitter ENGINE at the `PlanHits` seam; that the composer actually
DELIVERS the jitter to `Emit` at each emission site is pinned separately by
`Tests/Editor/ChordTrackComposer_ArticRateIndependenceTests.cs`
(MGP-ARTIC-RATE-1 — the grid site omitted the trailing argument entirely from
CA-V1 until this batch, F-ARTIC-RATE-GRID-3, with every engine-level test
green).

## 8.8 Accent follow (MGP-COMP-ACCENT-1 / -2, 2026-11-20)

The chords follow the accents the Rhythm track publishes, as the bass does
(`SSoT_Composer_Bass_Track.md` §3.8). Opt-in; **Off is byte-identical**
(test-pinned: `CompAccentFollowTests`).

**Card surface.** `BackingCardConfigSO.accentFollowSettings`, the block SHARED
with the bass card (`AccentFollowSettings`, D3=B; default `maxAttacksPerBar` 2):
`mode` (Off / Reinforce / Attacks / AttacksAndGaps / Random; Phrases is
bass-only and renders as Off here, with a warning), `threshold` 0.6,
`maxAttacksPerBar`, `velocityBoost` 16, `offVelocityCut` 8, `fillMode`
(Gap / Follow), `stabBeats` 0, `fullChordOnAccent`, `fullChordBoost` 0,
`fillEntryHit`, `fillCloseHit`, `lanes` (`AccentLanes` flags, All = the
published list), `avoidClaimedAccents` (true). Every V4 field defaults to the
pre-V4 behaviour.

**Planner.** `AccentFollowPlanner.PlanEvent` (pure, no rng), shared with the
bass. `ChordArticulator.Emit` was split into `PlanHits` + `EmitHits`; the
composer's two emission sites call `EmitWithAccents`, which is the old `Emit`
verbatim when the card does not listen. Rules on top of the ACCENT-1 bass rules:

- **Every figure can split (D2=A).** Block, pulses, arpeggios, Bossa,
  Chugging… The budget counts INSTANTS: simultaneous atoms share one slot.
- **AttacksAndGaps (D9=A).** Attacks, plus a short new hit (≤ 0.5 beat, the
  full chord, curved velocity + boost) where a strong accent falls in silence
  inside the event window.
- **Stab (`stabBeats`).** Caps the length of re-strikes and gap hits
  (0 = sustain to the next hit).
- **Full chord on accent.** Arpeggio / register figures play the whole chord
  on a strong accent, with `fullChordBoost`.
- **Lanes (D8=B).** `FilterByLanes` re-derives accents from the onsets of the
  kept drum lanes (`LaneOf`), copying `isFill`; forced beats are added back
  (`WithForced`).
- **Fill entry / close.** `ForcedBeats` = first / last accent of each fill;
  they ignore threshold, budget, Gap and claims.
- **Claims (D10).** New hits are published as Backing claims (orchestration
  §5.7); claimed beats are skipped when `avoidClaimedAccents`.

**Random (MGP-COMP-ACCENT-2, D11=A).** `mode = Random`:
`AccentFollowPlanner.ResolveRandom(block, ctx.trackSeed)` picks, from a hash of
the track seed (no rng draw), mode (Reinforce / Attacks / AttacksAndGaps), stab
(0 / ½ / ¼), lanes (All / Snare+Cymbals / Kick / Kick+Snare), full chord and
fill hits (none / entry / close / both). The other fields stay the card's. The
same combination set by hand renders the same bytes (test-pinned). Bass too.

**Readback (D12).** `ResolvedTrackChoice.accentFollow`
(`AccentFollowReadback`): the resolved, clamped settings, `fromRandom`,
`heard` (false = nothing published, rendered as Off), and counts (accents,
reinforced, attacks — gap hits included —, gapHits, forced, claimed). Null when
the mode is Off. The ALWTTT card bench shows it as the «escucha» line.

**No publisher.** With nothing published, one warning and Off.

**Consumer duty (ALWTTT).** A listening Backing depends on the Rhythm bytes, and
a listening bass on the Backing claims: `SongConfigBuilder.ListenSegment` adds
`|rx:` to the Backing hash and `|bx:` to the bass hash (Random counts as
striking).

Listening tests (cases A–Z and in-game tests 1–8, all approved by Claudio):
`research/v4-comping-pruebas/`.

**Connection level (MGP-BAND-CONNECTION-3, 2026-12-03).** For a Backing row,
`ChordTrackComposer.BuildAccentRun` resolves the card's block with
`BandConnectionTable.AccentAt(card, false, ctx.connection, ctx.connectionTable)`:
`ByCards` = the card's block (same object, byte-identical), a command = the step's
row, a floor raises a striking card field by field and gives the step's row to one
that does not strike. `Phrases` and `Random` are never touched. When the block comes
from the level, the "no accents" warning is not emitted. Steps: 1 = AttacksAndGaps on
the snare, ≤ 1 new hit per bar; 2 = ≤ 2; 3 = snare + cymbals, entry, close and full
chord. Table and rules: Orchestration §5.7. ALWTTT keys the Backing stem with `|cx:N`
and `SongConfigBuilder.Follows` reads the resolved block.

## 8.9 Harmonic rhythm (WH-1b, 2026-11-28)

A shared plan of WHEN each chord change sounds (D-WH-1 = A), read by the
chords and the bass. Opt-in; **all knobs at their defaults = no plan =
byte-identical** (test-pinned: `Off_IsByteIdentical`). Resolves
`carries_next_harmony` (§8.6).

**Planner.** `HarmonicRhythmPlanner`
(`Runtime/CoreScripts/Composition/HarmonicRhythmPlanner.cs`), pure and static,
no Unity dependency, port of the approved ear-test prototype
`research/2026-11-28-wh1b-pruebas/hrplan.js` (constants and order kept in
sync; the 26 page cases give the same hits in C# and JS). No `ctx.rng` draws:
the seed is only a hash key (`LinePlanner.Hash01(seed, i, 0x4852)`), as in
§7.6. `Plan(events, beatsPerBar, options, cycle)` returns one `Entry` per
chord event of the whole render (every pass):

- **Push.** The first event of the render is on the ground (`Why.Ground`).
  Every later change sounds `anticipation` beats early (`at = nominal − ant`),
  including the first chord of the second and later passes, unless the change
  is not on a beat (`OffBeat`), the previous event is shorter than one beat
  (`ShortPrevious`), or the density hash rejects it (`Density`: pushed when
  `Hash01 < density`).
- **Breath.** Silence before each change but the first; zeroed when it would
  leave the previous event less than half a beat (`prev.len − (ant + breath) < 0.5`).
- **Window.** `winStart = at`; `winEnd = next.at − next.breath` (the last
  event keeps its own end).
- **Re-strike** (`bpb ≥ 3`). At bar position `bpb − 1.5` (the & of 3 in 4/4,
  the & of 2 in 3/4) in every bar of the window, when the point is at least one
  beat after `winStart` and at least half a beat before `winEnd`.
- **Phrase data (D6).** `bar`, `barInPhrase`, `turnBar`, `phrase`, `pass`;
  phrase length = HoldThenTurn's `articulationPhraseBars`, else 4. Read by
  nobody yet (WH-1d/e).

**Application (D5, «the hit that moves early»).** `Apply(hits, entry,
baseVelocity, segStart)` runs on the planned hits of ONE figure segment:

1. Hits are clipped at `winEnd` (the previous chord stops at the push point
   minus the breath).
2. Only the segment that starts at the event's nominal start is pushed: its
   first hit at the nominal start (not an upper-voices hit) moves to `at` with
   `dur += ant`, tied over the barline; if there is none (Offbeat, Bossa…), a
   push stab of `min(0.5, winEnd − at)` beats at `baseVelocity` is added. An
   arpeggio pushes only its first note. The pushed hit sounds the NEW chord,
   with its own voicing (the §7.6 line voicing when that is on).
3. A hit longer than one beat that spans a re-strike point is split there; the
   new piece has velocity `round(base × 0.8)`, clamped 1..127. Rhythmic figures
   (PerBeat, Offbeat, arpeggios) are left alone.

**Card surface (D3 = A, D4 = A).** `BackingCardConfigSO.harmonicRhythm`
(`HarmonicRhythmSettings`, `Data/HarmonicRhythmSettings.cs`): `anticipation`
(Off / Eighth / Sixteenth = 0 / 0.5 / 0.25 beat), `restrike` (false), `breath`
(Off / Sixteenth / Eighth = 0 / 0.25 / 0.5 beat), `density` (0..1, default 1).
`IsActive` = any of the first three set; `HarmonicRhythmPlanner.FromCard`
returns null otherwise. Sixteenth needs the drums to mark the push (ear test
S ✗, WH-1b in-game test 14 ✗; with the WH-1d drums it works: WH-1d in-game
test 12). WH-1d appends `SwingEighth` (= 3, a third of a beat), `lead` and
`leadEvery` (§8.9.1).

**Wiring.**
- `ChordTrackComposer.ComposeCore` resolves the options once per render
  (`_hrOptions`) and publishes them in the part context
  (`GenContext.harmonicRhythm`, D1 = B): the first Backing track of the part
  wins; the context is per part.
- **Both emission sites** (grid and `RenderFromProgression`, §8.4 discipline)
  call `PlanHarmonicRhythm`, which builds the events with
  `HarmonicRhythmPlanner.BuildEvents` (one pass, tiled like MGP-BASS-TILE-1 and
  truncated at the part end) and indexes the plan by nominal start. Each event
  looks up its entry and passes it to `EmitWithAccents` (`hr` parameter).
- **Order:** the plan is applied AFTER the V4 accent follow (§8.8). Without an
  accent run, `Emit` becomes `PlanHits` + `Apply` + `EmitHits`.
- `chd:` markers stay at the nominal time (§2.1).
- Log (`logGenerator`): `WH-1b harmonic rhythm (grid|progression) … pushed=
  restrikes=`.

The bass recomputes the same plan from the published options
(`SSoT_Composer_Bass_Track.md` §3.10). The drums read the prepass plan
(§8.9.1, Rhythm SSoT §3quater).

**Card Bench recipe keys (ALWTTT):** `chords … push=off|8|16 restrike=on|off
breath=off|16|8 pushdens=0..1`, `bass … hrfollow=on|off`.

**Tests:** `Tests/Editor/HarmonicRhythmPlannerTests.cs` (ground and eighth
push, second pass, no push off-beat or after a short chord, density hash,
breath, phrase data, re-strike, `FromCard` off, tiling, the push carrying the
next chord, the push stab, arpeggio, re-strike split, later segment not
pushed, off byte-identical, chords and bass on the same instants, bass not
following). Suite green (Claudio, 2026-11-28).

**Listening verdicts:** `research/2026-11-28-wh1b-pruebas/`. Ear page 24 ✓,
1 ~, 1 ✗ (the sixteenth without drums). In-game 13 ✓, 5 ~, 1 ✗ on the Card
Bench: approved, no code change asked; the ~ and ✗ ask for drums that mark
the push (WH-1d) and a stronger breath (tests 10–11, with `breath=16`).

### 8.9.1 Prepass, swing and lead-in (WH-1d, 2026-11-30)

The drums compose in PASS 0, before the chords (PASS 2), so they cannot read
`GenContext.harmonicRhythm`. WH-1d adds a side-effect-free **prepass** (D1 = A′).

**Prepass.** Before PASS 0, on both orchestrator paths (song and single part),
`SongOrchestrator.PrepassHarmonicRhythm` takes the first Backing track, in list
order, whose card has an active `harmonicRhythm` block, and calls
`ChordTrackComposer.PrepassHarmonicRhythm(part, cfg, ctx, trackSeed,
patternOverride, out options)`. It mirrors steps 0–2c of `ComposeCore`
without side effects: render override → the card's `PickProgressionOverride`
with `new System.Random(trackSeed)` (the same first draw the track rng makes) →
shared cache / host default → `TrackParameters.Pattern` →
`NormalizeProgressionForPartIfNeeded`. It plans with the same options
(`ResolveSchedule` phrase length) and the same `BuildEvents` + `Plan` calls and
stores the result in `GenContext.harmonicRhythmPlan`. The procedural harmony
path (no progression asset) has no prepass plan: the drums do not mark it.
Log (`logGenerator`): `WH-1d prepass … pushed=N/M leads=K`.

**Chords and bass do not read the prepass plan.** They still compute their own
plan with the same function and inputs, so WH-1b stays byte-identical
(test-pinned: `ChordsAndBass_OfWH1b_DoNotChange_WhenTheDrumsMark`; the kick
lands on the chords' push instants: `Kick_LandsOnTheChordsPushInstants`).

**Swing (D7).** `Anticipation.SwingEighth = 3`: the push sounds a third of a
beat early (the swung &). Approved by ear (O; in-game 11, «Excelente x2»).

**Lead-in (D5).** `HarmonicRhythmSettings.lead` (`Off` default / `OnBeat` /
`BeatBefore` / `Sixteenth`) and `leadEvery` (`EveryChange` / `AlternateChanges`).
At the end of `Plan`, every pushed entry gets `pushIndex` (0, 1, 2… over the
pushed entries) and, when `lead` is on (with `AlternateChanges`, only on even
`pushIndex`), `leadAt = LeadBeat(at, lead)`: OnBeat = the last whole beat
strictly before `at`; BeatBefore = `at − 1`; Sixteenth = `at − 0.25`. The
lead-in is dropped unless it falls at least half a beat after the previous
entry's `at`. `Entry.HasLead`. The bass plays a dead note there (Bass SSoT
§3.10) and the drums a ghost kick (Rhythm SSoT §3quater). By ear: BeatBefore
is the clearest (W; in-game 16–17); OnBeat is not heard in rock in the game
(18 ~); Sixteenth is overdone on every change and fine on alternate ones (19).

**Card Bench recipe keys (ALWTTT):** `chords … push=off|8|16|swing
lead=off|a|b|c leadevery=1|2`; the drums line is in Rhythm SSoT §3quater.

**Tests:** `Tests/Editor/DrumPushPlannerTests.cs` (`SwingEighth_IsAThirdOfABeat`,
`LeadBeat_ThreePlaces`, `Plan_LeadIns_OnPushedChangesOnly_EveryOtherWhenAsked`
and the orchestrator tests). Suite green (Claudio, 2026-11-30).

## 8.10 Step pattern (MGP-STEP-PATTERN-1, 2026-12-07)

`ChordExpressionType.StepPattern` (= 11) is ONE figure for every rhythm that is written as data: funk
sixteenths with three hit levels, the rock gallop. The rhythm is a text template on the card, not an
enum member (D1). Precedents: the fixed `Bossa` template (§8.6) and the drum grid (step + velocity).

**Template.** One character per step; a step is always a real sixteenth note. `X` accent, `x` normal,
`g` ghost, `.` rest (D2). Whitespace and `|` are ignored. `StepPatternPlan.TryParse` rejects, with a
reason: an empty text, an unknown character (it names the character and its position), more than 128
steps, and a template with no sounding step. A length that is not a multiple of 4 parses, with a warning.

**Tiers** (template-supplied, a per-figure exception to §8.3, like Bossa). Velocity =
`TierVelocity(factor, eventVelocity)`, clamped 1..127: `X` ×1.15, `x` ×0.85, `g` ×0.42 (115 / 85 / 42
at base 100, the values approved by ear in `Music Lab/Análisis/prototipos/funk16.html`). Length = a
share of the step's own slot: `X` 90 %, `x` 55 %, `g` 20 %. The ghost is the same chord, short and
soft (D3); a timbre of its own is out of scope.

**Pitch.** Every hit is the full chord (`Hit.NoteIndex = -1`, voicer order): no pitch is created,
dropped or reordered. `IChordReshaper` is identity, unless the template sets `powerChord`; then the
composer asks the reshaper for the `PowerChord` reduction (`ChordTrackComposer.ReshapeExpression`,
both emission sites).

**Meter.** `StepsPerBeat = 16 / BeatUnit` (4 in x/4, 2 in x/8: 6/8 has 12 steps per bar). The cycle is
anchored to the Part bar at absolute beat 0. The template is read as AUTHORED bars of
`AuthoredBarSteps` steps: the Part's bar length when the template is a whole number of Part bars
(exact fit); else 16 when its length is a multiple of 16; else the whole template. Part bar `b` plays
authored bar `b mod bars`, and step `j` of the bar reads authored step `j mod AuthoredBarSteps`. So a
shorter bar truncates the template (3/4 plays its first 12 steps) and a longer bar wraps to its step 0
(5/4 plays 16 + the first 4). Nothing is stretched. A chord change mid-bar inherits the phase; no
onset hit is forced (the new chord is heard at the template's next attack).

**Swing.** Per template, `swingPercent` 50..75 (50 = straight): the off sixteenth of each eighth sits
at that share of the eighth. Lengths are a share of each hit's own slot, so swung hits never overlap.
Only this figure swings.

**Card surface.** `BackingCardConfigSO.stepPatterns` (`List<ChordStepPatternEntry>`: `steps`,
`weight` = 1, `swingPercent` = 50, `powerChord` = false). Empty by default; read only when
`chordExpression = StepPattern`, so every existing asset is byte-identical.

**Selection** (`StepPatternPlan.Resolve`, once per render). Entries that do not parse are dropped with
a warning; weight <= 0 excludes (if every weight is <= 0, all count 1). If any entry is an exact fit
for the Part meter, only the exact fits compete. Weighted draw on a dedicated substream
(`SongOrchestrator.ResolveStepPatternSeed` = `StableHash32("{trackSeed}|steppattern")`); the stream is
read only when two or more entries compete (one `NextDouble`). `ctx.rng` is never read.

**Never silent.** No valid template, or an event window with no attack, renders that event as Block.
The composer warns once per render when the card has no valid template. On a Bassline card the figure
is Block (Backing-only in v1). In the §8.5 Random pool only when the card lists it in
`randomFigureWeights` (JAZZ-ESTILOS-1); never in the uniform fallback.

**Wiring.** `ChordTrackComposer.ComposeCore` resolves `_stepPlan`; `EmitWithAccents` passes it to
`ChordArticulator.PlanHits` through an optional trailing argument (`stepPattern`), on the
`PlanHits` + `EmitHits` route. `IChordArticulator.Emit` is unchanged. Readback:
`ResolvedTrackChoice.stepPattern` / `stepPatternSwing`. Log (`logGenerator`): `STEP-PATTERN-1 …`.

**With §8.8 and §8.9** (no special code). The accent follow re-plans the template's hits like any
figure. The harmonic-rhythm plan cuts the previous chord at the push point and moves the new chord's
hit at the nominal start early, tied; with no hit there, it adds the push stab. Not heard yet (the four templates were heard without push or accent follow).

**Ties and triplets (JAZZ-ESTILOS-1, 2026-12-20).** `-` ties: the previous hit keeps sounding through that
step (a tie with nothing before it is a rest; ties alone do not sound). The prefix `3:` writes the template
in eighth triplets: 3 steps per quarter, 12 per 4/4 bar (in x/8, one step per eighth); `swingPercent` does
not apply. `"3: X-- ..x -.. ... | ..x -.. X-- ..."` is a two-bar Charleston. **With §8.9**, a triplet template
is read over the chord's PUSHED window (`ChordTrackComposer.PushedWindow`) instead of going through `Apply`:
the off-beat hit plays the next chord, no stab is added and re-strikes are ignored. It is also written with its accents, so the accent follow (§8.8) skips it. When one
triplet template lasts the whole render (`ChordTrackComposer.CompsInTriplets`), the push belongs to the pianist
alone: the bass gets no plan and the drums do not mark it (`GenContext.harmonicRhythmChordsOnly`); the melody
still reads it. Use it with
`anticipation = SwingEighth`, density 1; without the push, a chord with no hit inside falls back to Block.

**Tests:** `Tests/Editor/JazzEstilos1Tests.cs` (ties, triplets, part length) and `Tests/Editor/ChordStepPatternTests.cs` (31). Suite green (Claudio, 2026-12-07).

**Listening:** templates A (Clavinet), B («chicka» guitar), C (Rhodes stabs) and G (gallop, power chord) heard on ALWTTT's Card Bench and approved (Claudio, 2026-12-07: «funcionan excelente»).

**Card Bench recipe keys (ALWTTT):** `chords … expr=StepPattern` works today; `steps=`, `swing=` and
`power=` are ALWTTT's to add (`planning/active/NOTA_ALWTTT_step_pattern_2026-12-07.md`).

## 8.11 The floor under a bass canon (MGP-BASS-RULE-1, CANON-1, 2026-12-24)

When a bass of the part sings in canon and its card asks for it (`BasslineCardConfigSO.canonChordsTakeFloor`, on), the
chords add the root of each chord down low (from MIDI 31, or the instrument's lowest note), struck again on every bar.
It is added after the comping is written, so the comping, its accents and its rng do not change; a note the comping
already held on that same pitch gives way to the floor's. Without such a canon, no byte changes (Bass SSoT §3.14).

## 8.12 The mirror of the voice (MGP-BASS-RULE-2, 2026-12-26)

`BackingCardConfigSO.ruleMirror` (`RuleMirror`, default `Off`): when the part's melody sings by a rule, in 4/4, the chords
also play it upside down inside the scale, with its rhythm, above the voice (degree g becomes octave + 5th − g). It comes in
at the start (`WholePart`), in bar 2 (`SecondBar`) or halfway (`SecondHalf`, the one Claudio heard and chose). The chords
compose before the voice, so `SongOrchestrator.ApplyRuleMirror` adds it afterwards, before the merge: stems and song carry
it. A comping note on the same key gives way. Only the first Backing track that asks for it. No rng; otherwise no byte changes.

The second voice of that canon is `HarmonyCardConfigSO.ruleCanon` (off): it sings the voice's own notes, `ruleEntry` later,
instead of harmonizing them.

## 9. Update triggers

Update this SSoT when:

- progression selection rules change,
- fallback behavior changes,
- time-signature normalization changes,
- backing bundle input precedence changes,
- directional modulation hint semantics change (§6),
- per-chord inversion pin semantics change (§7),
- chord expression / articulation semantics change (§8),
- step-pattern semantics change (§8.10): the template alphabet, the tiers, the bar anchoring, the
  swing, the selection rule or its seed substream,
- accent-follow semantics change (§8.8): the shared block, the planner rules,
  claims, Random lists or the readback,
- the harmonic-rhythm plan changes (§8.9): the push / breath / re-strike
  rules, the `Apply` order or its place after the accent follow, the card
  block, the context publication, or the parity with `hrplan.js`,
- Tier-2 voicing-reshaping semantics change (§8.6): the reshaper seam contract,
  the power-chord/chugging reductions, the `arpeggioRate` chug overload, or the
  §7.5 reshape-vs-pin precedence,
- the Random selection policy changes (§8.5): pool rule, draw discipline,
  knob semantics, the articulation-substream derivation, or Tier-2 pool
  admissibility (D-T2-POOL),
- the arpeggio-rate roll changes (§8.5, CA-V1): the `ArpeggioRate.Random`
  sentinel, its dedicated `|articrate` substream, the shared-rerollChance
  granularity rule, the uniform rate pool, or the Eighth degrade,
- a NEW per-event value is threaded into `Emit` (§8.4): every emission site
  must resolve it, and the batch must add a site-level end-to-end pin, not only
  a seam pin (MGP-ARTIC-RATE-1),
- the seeded velocity jitter changes (§8.7): the pure-mix source (any move to a
  stateful stream would break SD-3=A and must be argued explicitly), the
  substream derivation, the jitter scope (`Block` included), the 1..127 clamp,
  the uniform distribution, or the zero-amount identity guarantee,
- the voicer's start-register RNG source or determinism changes (VL-DET-1: random
  `StartRegisterMode` draws from the part's seeded `ctx.rng` via
  `IChordVoicer.VoiceChord`'s trailing `rng`, not global `UnityEngine.Random`;
  non-random modes and a null `rng` stay bit-identical to legacy),
- the `chd:` marker contract (field order, one-per-event, both-sites parity, or
  accidental handling) changes (MGP-ALWTTT-DBG, §2.1);
- the Random-articulation readback (`resolvedFigures`) meaning changes
  (MGP-ALWTTT-DBG-1, §8.5).
- the F-B2-LIBRARY exception changes (§2.2): the `PickTemplateForPart` tonality
  filter is retired, gated, or extended to another selection path — any of which
  is a runtime change with an impact radius, not a wording change.
