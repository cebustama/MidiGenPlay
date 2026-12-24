# SSoT — Composer Rhythm Track

## Scope

This document is the primary authority for MidiGenPlay rhythm/drum runtime behavior.
It covers the active runtime path centered on:

- `RhythmTrackComposer`
- `RhythmCardConfigSO` as the current concrete rhythm style bundle consumed by runtime
- `DrumPatternData` as the authored pattern asset consumed by runtime
- procedural style selection via `RhythmStyleRegistry`
- runtime meter normalization for grid-authored drum patterns

It does **not** define future editor-window UX in detail. That lives in:

- `authoring/SSoT_Authoring_Rhythm_Patterns.md`
- `authoring/SSoT_Authoring_Tools.md`
- `planning/active/Roadmap_Rhythm_Authoring_MVP.md`

## 1. Current active runtime truth

The active rhythm runtime path is the `SongConfig` / `SongOrchestrator` / `RhythmTrackComposer` stack.
This is the package authority for current rhythm generation.

The older `MIDISong` / `MIDIGeneratorManager` branch still exists in the repository, but it is not the primary runtime truth for current rhythm generation.
It should be treated as legacy/reference material unless explicitly re-promoted.

## 2. Current inputs and resolution surface

The current rhythm composer resolves its inputs from two package-facing surfaces:

1. track parameters on the active `SongConfig` track
2. a concrete rhythm style bundle currently consumed through `TrackParameters.Style`

The code-backed inputs of documentary importance are:

- `TrackParameters.Style`
- `TrackParameters.Pattern`
- `TrackParameters.RhythmRecipe`
- `RhythmCardConfigSO.patternOverride`
- `RhythmCardConfigSO.patternPalette`
- `RhythmCardConfigSO.recipeOverride`
- `RhythmCardConfigSO.styleIdOverride`
- `RhythmCardConfigSO.fillEveryNMeasures`
- `RhythmCardConfigSO.lastMeasuresAsFill`
- `RhythmCardConfigSO.kickDensity`
- `RhythmCardConfigSO.snareGhostNoteChance`
- `RhythmCardConfigSO.hatSubdivisionBias`

### Current practical precedence

The current practical resolution visible in code is:

0. `GenContext.patternOverride` as `DrumPatternData` (per-render override, Ask C
   / D-DBG4=A) — **precedence step 0**, wins over every step below; clone-on-
   apply; a non-`DrumPatternData` override is warn + ignore (fall through to
   step 1).
1. `RhythmCardConfigSO.patternOverride`
2. `RhythmCardConfigSO.patternPalette` (weighted, seeded, **TS-aware** pick — clone-on-pick)
3. `TrackParameters.Pattern` as `DrumPatternData`
4. `RhythmCardConfigSO.recipeOverride`
5. `TrackParameters.RhythmRecipe`
6. `RhythmCardConfigSO.styleIdOverride` when procedural style selection is needed
7. fallback procedural style selection through `RhythmStyleRegistry`

Step 0 is resolved from `ctx.patternOverride` at the top of `Compose`, before the
card pick. The chosen pattern's source (override / card-override / card-palette /
TrackParameters / procedural style id) is reported via `ctx.ReportResolved`
(Ask A, MGP-ALWTTT-DBG-1); source asset names are captured pre-clone.

Steps 1–2 are resolved inside the TS-aware
`RhythmCardConfigSO.PickPatternOverride(rng, timeSignature, settings, verbose)`, which
`RhythmTrackComposer.Compose` calls with the Part time signature: `patternOverride` wins
if set; else a TS-aware weighted pick from `patternPalette` through the shared
`PatternFinder` / `PaletteSelector`; else null → fall through to step 3. A legacy
`PickPatternOverride(System.Random)` overload is retained for callers without a TS.

This precedence describes the current runtime path. If it changes, this document must be updated.

## 3. Current runtime paths

`RhythmTrackComposer` currently exposes three meaningful runtime paths:

### A. Procedural (no pattern)
Used when no `DrumPatternData` is resolved and a valid percussion kit is present.

Behavioral characteristics:
- style is chosen deterministically
- `ctx.rng` is preferred over unrelated global randomness
- `RhythmStyleRegistry` remains the current style source
- `styleIdOverride` can force a specific style when present

### B. Pattern (grid)
Used when `DrumPatternData` has lane/step content.

Behavioral characteristics:
- authored asset stores lane/step data as `List<StepState>` per lane
  (`StepState` carries `bool active` and `int velocity`; velocity 0 = defer to lane default)
- **current runtime consumption**: `ComposeFromGrid` calls
  `SnapshotAsStepVelocities()`, which returns
  `(instrument, (stepIndex, resolvedVelocity)[])` per lane. Per-step velocity
  reaches generated MIDI; the sentinel rule (velocity 0 → lane default) is
  resolved by `StepState.ResolveVelocity` at snapshot time
- the final per-note velocity is clamped to `[1..127]` before emission, so
  a lane with `defaultVelocity == 0` floors to 1 rather than producing
  inaudible silent hits
- authored grid patterns may be normalized to the current Part meter at runtime
  (normalization operates on a runtime clone; authored assets are not mutated)

### C. Pattern (legacy)
Used when the pattern does not resolve as the new lane/grid structure and runtime falls back to legacy `pianoRollPattern` content.

This path still exists for compatibility, but it should not be treated as the forward authoring target.

### D. Palette consumption contract (PCE; TS-aware as of CE-F1)

When a card carries a `patternPalette` and no `patternOverride`,
`RhythmTrackComposer.Compose` resolves its working pattern through the TS-aware
`RhythmCardConfigSO.PickPatternOverride(pickRng, part.TimeSignature, settings, out pickInfo, verbose, bpm)`
(`bpm` = the part BPM `Compose` receives; PATRON-BPM-1, see «Tempo filter» below):

- `pickRng` is `ctx.rng`. When `ctx.rng` is null *and* a palette is present, the composer
  logs a warning and falls back to `System.Random(settings.defaultSeed)` so output stays
  reproducible.
- The palette pick goes through the shared `PatternFinder` / `PaletteSelector`
  (Tier A exact-TS -> Tier B fitness heuristic -> Tier C raw-weights), keyed on each
  pattern's `TimeSignature`. Exactly one `rng.NextDouble()` is consumed per pick, so the
  determinism invariant holds.
- Tier B's density term uses the drum-specific **capped foundational-onset density**: kick
  onsets per bar (GM 35/36; else the lowest-note lane) capped at the meter's natural
  grouping count, so busy grooves are not penalized — only under-articulation of the meter
  (D-F1.5).
- The pick clones on selection (`ScriptableObject.Instantiate`), so the project asset is
  never mutated. It then flows into the existing grid path, including
  `NormalizeGridPatternForPartIfNeeded`, which produces a fresh meter-correct clone; no
  additional deep clone is required.

**Meter fit (NORMALIZA-COMPAS-1, 2026-12-08).** How a grid pattern written in one meter is
fitted to a Part in another. It only applies when the pattern and the Part have a different
number of beats per measure; with the same number the same asset is returned untouched.

- `RhythmCardConfigSO.meterFit` (`MeterFitMode`, default `KeepBeats`) selects the mode. With
  no card the mode is `KeepBeats`.
- **`KeepBeats`:** every hit keeps its position in real time, counted from the bar line.
  Nothing is stretched.
  - N1 — Part bar longer than the pattern bar: the pattern starts again from its step 0
    (4/4 on 5/4 plays beats 1 2 3 4 1).
  - N2 — Part bar shorter: the pattern is cut at the bar line.
  - N3 — different beat unit: durations are kept (a quarter lasts two eighths; 4/4 on 6/8
    plays its first three quarters). The fitted pattern's `subdivisions` is the coarsest
    grid on which every source step lands exactly.
- **`Stretch` (N4, opt-in):** the previous behaviour, kept verbatim: each active step is
  placed by its fraction of the bar (4 against 5). Pinned by test against the old formula.
- N5 — fills do not go through this path: library fills are filtered by
  `beatsPerMeasure` in `DrumFillPlanner`.
- Code: `DrumMeterFit.BuildMap` (pure) and `RhythmTrackComposer.FitPatternToMeter`
  (public seam; `NormalizeGridPatternForPartIfNeeded` wraps it and logs).
- Tests: `Tests/Editor/DrumMeterFitTests.cs` (18).
- **Known limit (by ear, 2026-12-08):** between a simple and a compound meter, `KeepBeats`
  keeps the note durations, not the pulse. 4/4 on 6/8 sounds like 3/4, and 6/8 on 4/4 is
  hard to follow (the pattern restarts on the seventh eighth). Planned as
  NORMALIZA-COMPAS-2 (`planning/active/Sesiones_MidiGenPlay.md`). Cards avoid it with a
  sibling palette per meter.

This shares one selector with the backing composer's
`BackingCardConfigSO.PickProgressionOverride` seam. Both palettes'
`preferExact*TimeSignatureMatches` toggles are consumed in that single selector, so the
PCE-era TS-toggle asymmetry no longer exists.

**Tempo filter (PATRON-BPM-1, 2026-11-17; D-BPM-1 = A).** `DrumPatternData` has an
optional comfortable range `bpmMin` / `bpmMax` (ints, `0` = that side unbounded;
`FitsBpm(bpm)` is inclusive; a pattern without a range fits any BPM). Before the TS tiers,
`PatternFinder.Pick(..., partBpm, out TempoFilterInfo)` narrows the candidate list:

- **No candidate has a range, or `partBpm <= 0`** → list untouched: the pick and the rng
  state afterwards are byte-identical to the pre-batch pick (`NoRanges`).
- Otherwise the candidates that fit are those with **weight > 0** (D4 = A: a weight-0
  entry never "fits", although the selector would floor it to 0.0001) and `FitsBpm(partBpm)`.
  At least one → pick only among them (`Filtered`). None → pick among all (`FellBack`) and
  log `[PATRON-BPM] … no pattern's range fits` (always, not only verbose).
- **D3 = A:** tempo first, then Tier A/B/C on what remains.
- **D2 = A:** the filter only removes candidates; `PaletteSelector.Pick` still consumes
  exactly one `rng.NextDouble()`, so everything drawn from `ctx.rng` after the pick is the
  same with and without the filter (only the chosen pattern can change).
- **D5 = A:** `patternOverride`, the per-render override and `TrackParameters.Pattern`
  are never filtered; the readback flags them when the part BPM is outside their range.
- Readback: `PatternPickInfo.tempo` and, on `ResolvedTrackChoice`, `patternBpmMin` /
  `patternBpmMax`, `tempoFilter` (status, partBpm, fitCount, totalCount) and
  `patternOutOfRange`. `NormalizeGridPatternForPartIfNeeded` and `DeepCloneRuntime` carry
  the range; the Drum Pattern Editor's «Save As New» keeps it.
- Out of scope (D7 = A): the fill palette is not tempo-filtered; automatic half-time when
  the BPM exceeds the range (option C) is deferred.
- Tests: `Tests/Editor/PatternTempoFilterTests.cs`.
- Consumer: ALWTTT's Banco de cartas shows the range and the filter outcome on the «↳» line
  and warns on `FellBack` / out-of-range overrides.

**Runtime drum-palette enumeration (Ask B, MGP-ALWTTT-DBG-2).**
`DrumPatternPaletteSO` assets are enumerable at runtime with
`new TrackPatternConfigStoreResources<DrumPatternPaletteSO>("Drums")` →
`Refresh()` / `GetAll()`; canonical folder
`Resources/ScriptableObjects/Patterns/Drums/Palettes` (already where the
shipped palette lives — no migration needed). The three pattern domains
themselves remain enumerable through `IPatternRepository` /
`PatternRepositoryResources` (`GetAllDrumPatterns` / `GetDrumPatterns(ts)`
etc.; package roots + `MidiGenPlayConfig` local roots) — the repository is the
pattern read path; the store is the palette read path (the repository is never
a palette surface). Display metadata per pattern: name / `DisplayName`,
`TimeSignature`, `Measures`, `subdivisions`.

### E. Percussion note resolution (PERC-FALLBACK-1)

All three compose paths (procedural, grid, legacy) resolve each requested
`GeneralMidiPercussion` through a single seam,
`RhythmTrackComposer.TryResolveForCompose`, which wraps the package-side
`PercussionNoteResolver` (`Runtime/`). The kit
(`MIDIPercussionInstrumentSO` — resolved **package-owned** at MIDIIMP-SSOT-1,
2026-07-24, closing the ownership question PERC-FALLBACK-1 left open; governed
here, no separate SSoT) is consumed **read-only** via its existing
`TryGetMappedNote`; the resolver never edits kit assets (D-PF1=B).

Resolution order (D-PF2):

1. **Exact** — the kit maps the requested member directly.
2. **Substituted** — the first *mapped* same-family substitute, walking the
   fixed, package-owned order in `PercussionFallbackTable` (kick, snare,
   hats, toms, cymbals, aux groups; the explicit per-member lists are the
   authority — D-PF4=A derivation: GM-number distance ascending, ties toward
   the lower pitch). Cross-family substitution is not performed, with the
   deliberate exception of `HandClap`/`SideStick` → snares (backbeat role).
3. **None** (default) — nothing in the family is mapped: the lane is muted
   and a hard warning names the missing percussion and every substitute
   tried. Opt-in escape hatch (`allowGmStandard`, D-PF6=B — currently wired
   `false` at all call sites): emit the GM-standard note number
   (`AsSevenBitNumber()`, DryWetMidi as GM authority) for GM-compliant
   soundfonts.

Log discipline (D-PF3): Exact → silence; Substituted / GmStandard →
informational log gated by `settings.logGenerator` (D-PF5=B); None → hard
warning regardless of the flag. The resolver itself is pure and never logs.

This closes the M1 follow-up: imported or authored lanes carrying GM members
the active kit does not map 1:1 (e.g. `BassDrum1` vs a kit mapping
`AcousticBassDrum`) now render on the nearest family substitute instead of
being silently dropped with a bare "No mapped note" warning.

## 3bis. Onset publication (MGP-ALWTTT-BASS-POCKET-1, D-PKT-SRC=B)

> Numbered `3bis` deliberately: §3A–§3E are cited by name from
> `coverage-matrix.md`, `ssot_manifest.yaml` and sibling SSoTs, so §4–§10 are
> not renumbered.

On the GRID path only, `RhythmTrackComposer.Compose` publishes the resolved
pattern's audible onsets through `ctx.SetRhythmOnsetsForPartMusician(part,
cfg.MusicianId, onsets)` — after TS normalization, before composing, and only
when a sink is installed (direct composer calls without a ctx skip it
entirely).

The payload (`MidiGenerator.RhythmOnset`: semantic `GeneralMidiPercussion`
lane, part-relative beat, resolved 1..127 velocity) is produced by the pure
seam `ExtractResolvedOnsets`, a mirror of `ComposeFromGrid`'s step→beat math
with three contract deltas:
- **truncation**: onsets at or beyond the part end are dropped (the compose
  path's ceil-repeat may emit past the boundary; the published channel is the
  part's musical surface);
- **audibility filter**: only lanes that RESOLVE on the kit are published
  (same PERC-FALLBACK-1 resolution as composition, silent). The published
  instrument stays the authored SEMANTIC lane, pre-substitution;
- **ordering**: sorted by (beat, instrument).

**Scope on record:** the procedural and legacy paths publish NOTHING in v1 —
this is the documented degrade trigger for consumers (Bass SSoT §3.7).
Publishing from those paths is a recorded future candidate, not an implied
behavior.

Test surface: `Tests/Editor/RhythmTrackComposer_OnsetPublicationTests.cs`.

## 3ter. Fills, accent contrast and accent publication (MGP-DRUM-FILL-1 / MGP-DRUM-ACCENT-1, 2026-11-12)

GRID path only (D7). Procedural styles and the legacy piano-roll path get no
fills, no contrast and publish no accents.

**Variation surface.** When the card turns something on
(`fillEveryNMeasures > 0`, `lastMeasuresAsFill > 0` or `accentContrast > 0`),
`RhythmTrackComposer` builds the full hit list with the pure
`DrumFillPlanner.BuildSurface` and composes from it (`ComposeFromSurface`);
onsets are then published from that surface (`ExtractOnsetsFromSurface`, same
three deltas as §3bis). When everything is off the legacy
`ComposeFromGrid` / `ExtractResolvedOnsets` path runs untouched:
**fills-off is byte-identical** (test-pinned).

**Where fills go (D4).** Measures `N, 2N, …` of the part when
`fillEveryNMeasures = N`; the last measure when `lastMeasuresAsFill ≥ 1`
(v1: values > 1 behave as 1). Union of both.

**What a fill is (D3 = library + procedural).** One weighted pick per fill
measure among:
- the eligible entries of `RhythmCardConfigSO.fillPalette`
  (`DrumPatternPaletteSO`, reused): only the FIRST measure of each asset; its
  `beatsPerMeasure` must equal the Part meter's, and its grid family must match
  the groove's (triplet grid `subdivisions % 3 == 0` vs straight);
- the procedural fill, weighted `proceduralFillWeight` (default 1). With no
  eligible library entry and weight 0, no fill.

**Replacement rule.** A fill replaces the groove from the beat of its first hit
(floored) to the end of the measure; before that beat the groove keeps
playing. A half-bar fill is authored by leaving the first half empty.

**Procedural fill.** Length: compound X/8 meters (beats a multiple of 3, ≥ 6)
→ the last 3 eighths; otherwise `floor(beats/2)` beats (min 1). Resolution:
X/4 → triplets on a triplet groove grid, 16ths if the groove has ≥ 4 steps per
beat, else 8ths; X/8 → 16ths. Velocity crescendo 70 → 115. Variants: 0 snare
roll; 1 descent, one drum per beat (snare → high tom → mid tom → floor tom);
2 kick + snare on each beat, snare between; 3 "cut", one accented kick + snare
then silence until the 1. Kick on the first hit. Rules reviewed by Music Lab
(`research/2026-11-12_biblioteca_fills_music_lab.md` §2).

**Crash after fill** (`crashAfterFill`, default on): `CrashCymbal1` (110) on
the next downbeat, only when it is inside the same part; it removes the
groove's hat/ride on that step, is not doubled if the groove already crashes,
and adds a kick only if the groove has none there.

**Accent contrast** (`accentContrast`, 0..1): every velocity of the surface
becomes `pivot + (v − pivot)·(1 + c)`, rounded, clamped 1..127, with pivot =
median velocity of the groove pattern. RNG-free.

**Accent publication (D1 = A, D2 = A).** Next to the onsets, the composer
publishes `AccentDeriver.FromOnsets(onsets)` through
`ctx.SetAccentsForPartMusician(part, TrackRole.Rhythm, musicianId, accents)`.
`MidiGenerator.AccentPoint { beat, weight, isFill }`: one per sounding instant, weight
= max over its hits of `InstrumentWeight × (velocity/127)²`; metric position
is deliberately NOT a term (it would erase syncopation). Suggested consumer
threshold: `AccentDeriver.StrongThreshold = 0.6`. The channel is role-keyed and
instrument-free so the bass can publish the same shape later
(`GetAccentsForPart(part, role)`, first publisher per role wins; empty payloads
ignored). **Fill flag (MGP-BASS-ACCENT-1, 2026-11-12):** after
`FromOnsets`, `AccentDeriver.MarkFills(accents, fillChoices, beatsPerBar)` sets
`isFill` on every accent inside a fill window `[m·bpb + startBeat, (m+1)·bpb)`,
so listeners can leave room for the fill. **Consumers:** the bass
(`SSoT_Composer_Bass_Track.md` §3.8); comping and melody next in the queue. The ALWTTT Taller de batería shows the same accent row (manual
mirror of the weight table).

Test surface: `Tests/Editor/DrumFillAndAccentTests.cs`.

### 3ter.1 Drum solo (BATERÍA-SOLO-1, 2026-11-17)

A render-scoped request to play a Rhythm track as a drum solo. Consumer:
ALWTTT's final loop for a Finisher of a musician with no melodic solo (C2).
Built in code; **not yet confirmed by ear or by the suite** (Claudio runs both).

**Contract (D1 = A).** `TrackParameters.DrumSolo` (`DrumSoloRequest`,
`[NonSerialized]`, null = off). No new role, no new channel: the track keeps
its `MusicianTrackKey`. The request lives as long as the `SongConfig` that
carries it (ALWTTT rebuilds it every loop). `NonSerialized` is load-bearing:
Unity would otherwise instantiate the field wherever `TrackParameters` is
serialized, and those tracks would solo.

**Off = legacy.** `DrumFillPlanner.FromCard(card, trackSeed, null)` returns
exactly what `FromCard(card, trackSeed)` returned. The only change on the
legacy path is a refactor of the crash loop into a list of downbeats, with the
same order and the same effect. Test-pinned.

**Settings.** With a request, the planner settings exist even without a card,
`crashAfterFill` is forced on, and `accentContrast = max(card,
minAccentContrast)` (default 0.6). Library fills are not used by the solo
(v1). Same `fillSeed` (`ResolveFillSeed(trackSeed)`); keys are prefixed
`solo|…`, so they never collide with the phrase-fill keys. ctx.rng is
untouched, and the groove pick is unchanged (the track seed does not depend
on the request).

**Shapes (D2).** The request carries `shape`, or `shapeFromSeed = true` to pick it by hash of the fill seed (`ResolveSoloShape`, key `solo|shape`; same seed, same shape). ALWTTT asks by seed for now (Claudio, 2026-11-17: random until the options are understood). Confirmed by ear in the game on 2026-11-17. A musician with a percussion whitelist never gets a melodic solo in ALWTTT (C2 used to fall back to an Acoustic Bass), so its Finisher always reaches the drum solo.
- A `GrooveAndFills`: every measure keeps its groove up to a long fill, which
  takes half the measure or all but its first beat (by hash).
- B `ChainedFills`: every measure is a full-measure fill.
- C `Trading`: even measures are groove, odd measures a full-measure fill.

In all three, the last measure is the **cadence** when `cadence` is on
(default). There is also an **entrance crash**: crash + kick on the part's
first downbeat, with the crash-after-fill rules.

**Character.** One per solo, so the solo has an identity. It is the request's
`variant` when ≥ 0, else `Unit(fillSeed, "solo|v") × 5`. Per-measure details
come from hashes of `(fillSeed, solo|m=…)`.

| # | Name | What it plays | Resolution | Reference |
|---|---|---|---|---|
| 0 | tresillos de toms | groups of 3: tom, tom, kick; tom pair hashed per group; crescendo 80 → 116 | X/4: 16th-note triplets (6/beat); X/8: 2 per eighth | Bonham, «Moby Dick» |
| 1 | cascada | each beat runs round snare → high → mid → floor tom from a hashed drum; crash + kick on beat heads (first beat always, others p = 0.4) | base | Keith Moon, «Bargain» |
| 2 | rudimentos | snare singles, ghost 45 → 80; accent every 3 steps (112 → 127) on snare / high tom / floor tom by hash; kick on the first step | base | Buddy Rich |
| 3 | toms rituales | 3+3+2 tresillo per 8 steps: floor tom + kick on 0, 3, 6; mid/high tom by hash between | X/4: 8ths (triplet grid: 3); X/8: 2 | Gabriel Parra (Los Jaivas) |
| 4 | máquina | flat velocities: kick + hand clap on every beat, snare on every step, ride bell on the off-beat | base | industrial (NIN) |

Base resolution = `SoloResolution`: X/8 → 2 per eighth; triplet groove grid
→ 3; otherwise 16ths.

**Cadence** (`SoloCadence`, shared, «Whiplash»). It starts at `bpb/2` in shape
A and at 0 in B and C. A snare roll with kick on each beat, crescendo 60 → 124,
at double the base resolution on the beat before the last. Then ONE hit
(snare + kick + crash, 127) on the measure's last beat, and silence to the end.

**Accents.** Solo fills are ordinary `FillChoice`s (append-only fields `solo`,
`cadence`, `soloVariant`), so `MarkFills` flags them with `isFill` and the
bass follows its fill policy.

**Logs.** `[BATERIA-SOLO]` is always logged when a request reaches the grid
path. It carries `trackSeed`, `fillSeed`, the request, the contrast and
`DescribeSolo` (character + measures with fill + cadence). A request that
reaches the procedural or legacy (non-grid) path logs a `[BATERIA-SOLO]` warning and
is ignored.

**Half time (D-SOLO-BPM, 2026-11-17).** `DrumSoloRequest.halfTimeAboveBpm` (default 150, 0 = never). When the part's BPM is above it, the composer sets `Settings.soloHalfTime` and the solo halves its grid (`HalfTimeResolution`): 16ths → 8ths and sextuplets → 8th triplets, in the characters and the cadence roll. 8ths and 8th triplets stay. The `[BATERIA-SOLO]` line carries `bpm` and `halfTime`. Test-pinned.

**Kits (D-KIT-1, 2026-11-17).** The solo's toms rely on the kit mappings: every shipped kit maps LowTom 45 and HighTom 50 (they used to hit 57/59, a crash and a ride), plus side stick 37, clap 39, floor toms 41/43, mid toms 47/48 and ride bell 53. Orchestra follows the GM orchestra layout (hats 27/29, ride 30, crash 57, toms = timpani). `PercussionKitAssetsTests`.

Not mirrored yet: the ALWTTT Taller de batería («Parte con fills») has no
«Solo» checkbox. Parity is the next step.

## 3quater. The drums mark the harmonic-rhythm push (WH-1d, 2026-11-30)

The drum card marks the push of the Backing card's harmonic-rhythm plan
(Backing SSoT §8.9 / §8.9.1). Opt-in twice: it acts only when the part has a
prepass plan (`GenContext.harmonicRhythmPlan`, which needs a Backing card with
an active `harmonicRhythm` block and a progression asset) and the rhythm card
marks something. **No plan, no rhythm card, or a card that marks nothing =
byte-identical** (test-pinned: `NoPlan_OrACardThatDoesNotMark_IsByteIdentical`).
Grid path only; skipped during a drum solo.

**Card surface (D2, D3, D8).** `RhythmCardConfigSO.harmonicRhythmMark`
(`HarmonicRhythmMarkSettings`, `Data/HarmonicRhythmMarkSettings.cs`):

| Field | Values (default first) | Meaning |
| --- | --- | --- |
| `kick` | **Add** / Move / Off | Add = a kick on the push, the one on the beat stays; Move = the beat's kick moves to the push (the 1 is left empty). |
| `crash` | **Off** / EveryChange / AlternateChanges / PhraseStart | The «level»: Off = 1, alternate = 2, every change = 3 (in-game 6, 15). |
| `hatOnOne` | **Keep** / Mute | Mute the time-keepers on the beat after the push. |
| `snareUnison` | **false** | Snare with the kick on the push (the short band hit). |
| `openHatPrep` | **false** | Open hi-hat one beat before the push (rock). |
| `setupSnare` | **false** | Snare set-up on the two eighths before the push (big band). |
| `leadIn` | **true** | Ghost kick on the plan's lead-in point (only when the chord card sets `lead`). |

`Marks` is true when any field changes something. Add stays the default after
the in-game tests (Move was liked slightly more in rock pop, test 2; both ✓).

**Planner.** `DrumPushPlanner.Apply(surface, plan, settings, fills,
beatsPerBar, partEndBeat)` (`Composition/DrumPushPlanner.cs`), pure, no rng,
over the drum variation surface (`DrumFillPlanner.Hit`, §3ter). For each pushed
entry (`ant > 0`):

1. **Fills (D4).** Fill hits in `[at, nominal)` are dropped: the fill flows
   into the push. A crash on the beat (after a fill or in the groove) always
   moves to `at`.
2. **Kick.** Move or Add at `at`, with the velocity of the kick on the beat
   (`KickVelocity` 110 when there is none).
3. **Crash** per setting (`pushIndex` for alternate, `barInPhrase == 0` for
   phrase start), `CrashVelocity` 110.
4. Snare unison (105); hat mute at `nominal`; open-hat prep (the closed or
   pedal hat at `at − 1` becomes `OpenHiHat` 95); set-up snare at `at − 1` and
   at the OnBeat lead point (80); ghost kick at `leadAt` (`GhostVelocity` 45,
   never over a real kick of 45 or more).

The result is stable-sorted by beat. `MakeHit` picks the coarsest exact grid
for each new hit (the part grid, then 2, 3, 4, 6, 8, 12, 24, 960 per beat).
`DrumFillPlanner.IsTimeKeeper`, `IsCrash` and `IsKick` became internal.

**Wiring.** `RhythmTrackComposer` applies it just before the onset and accent
publication; when the card has no fills it builds the surface first
(`DrumFillPlanner.BuildSurface`, no crash after fill). The marked surface feeds
both the MIDI and the published onsets/accents, so the SlapPocket bass (Bass
SSoT §3.10) and the V4 chord accent follow (Backing §8.8) hear the push.
Log (`logGenerator`): `[WH-1d] … marks the plan`.

**Card Bench recipe keys (ALWTTT):** `drums card= who= pattern= kick=off|move|add
crash=off|all|alt|phrase hat=keep|mute snare=on|off openhat=on|off setup=on|off
leadin=on|off fills=N`.

**Tests:** `Tests/Editor/DrumPushPlannerTests.cs` (move, add, crash, fill,
hat, ghost kick, identity, and the orchestrator tests). Suite green (Claudio,
2026-11-30).

**Listening:** `research/2026-11-28-wh1d-pruebas/`. Ear page A–AD
(`resultados-2026-11-28.md`); in-game battery 19 ✓, 2 ~, 0 ✗
(`resultados-juego-2026-11-30.md`).

**Connection level (MGP-BAND-CONNECTION-3, 2026-12-03).** `RhythmTrackComposer`
resolves the card's block with `BandConnectionTable.DrumMarksAt(card, ctx.connection,
ctx.connectionTable)` before reading it: `ByCards` = the card's block (byte-identical),
a command = the step's row, a floor raises field by field (kick `Off` rises, `Move` is
kept; crash by rank; booleans by OR). Step 1 adds the kick on the push, step 2 crash on
alternate changes and the lead-in, step 3 crash on every change, open hat and setup
snare. Table and rules: Orchestration §5.7. ALWTTT keys the Rhythm stem with `|cx:N`.

## 3quinquies. The drums follow the voice's rule (MGP-DRUM-RULE-1, CUENTA-1, 2026-12-24)

`RhythmCardConfigSO.followRule` (`DrumRuleFollow`, default `Off` = byte-identical). It acts only when the part has a
melody that sings by a rule (`MelodyCardConfigSO.SingsByRule`, no `patternOverride`; Melody SSoT §7.3), in 4/4, on the
GRID path and outside a drum solo. Otherwise the card plays its own drums, byte for byte.

- **`Count`:** the groove's kicks are replaced by `MelodyFigurePlanner.RuleCount` in every bar, stops included. The count
  stays at normal speed in the bars where the voice bursts. Snare, hats and cymbals do not move. A fill keeps its own kicks.
- **`CountAndAnswer`:** also, in each breath of the voice (from beat 2.5 to the end of the bars of
  `MelodyFigurePlanner.RuleStopBars`), six sixteenths, five snares and a kick, replace whatever was there. The answer IS
  the fill: the card's own fills are off in that render. Its accents carry `isFill`.
- **The harmonic-rhythm push is not marked** under the rule: moving the kick would break the count.

`DrumRulePlanner` is pure and has no rng. It reads the melody's CARD, not its notes, so the drums still compose first
(PASS 0). A melody replaced by a per-render override is not seen. **Host duty:** the identity of that melody enters the
drums' cache key, and through it the key of whoever listens to the drums (ALWTTT: `|rl:`).

Test surface: `Tests/Editor/DrumRulePlannerTests.cs`.

## 4. Determinism contract

Rhythm generation must be deterministic under the orchestration seed/RNG context.

Current code-backed truth:
- `SongOrchestrator` seeds `ctx.rng` deterministically from a per-render base
  seed: `baseSeed = seedOverride ?? settings.defaultSeed` (the caller-supplied
  seed surface added in MGP-ALWTTT-SEED-1; see
  `runtime/SSoT_Runtime_Generation_Orchestration.md` §5.1). Same supplied seed
  ⇒ same RNG streams; no seed supplied ⇒ bit-identical to the historical
  `defaultSeed` behavior.
- `RhythmTrackComposer` uses that seeded RNG path for style choice
- palette selection (`PickPatternOverride`) draws from the same `ctx.rng` and consumes one `NextDouble()` per pick through the shared `PaletteSelector`; same seed => same pattern picked
- same seed should produce stable style selection and stable MIDI output, assuming unchanged inputs
- percussion note resolution is deterministic by construction: a static
  fixed-order fallback table + first-mapped-substitute-wins, no RNG and no
  dictionary iteration — same kit + same requested member ⇒ same note, every
  render (`PercussionNoteResolverTests` determinism guard)

- fills (§3ter) never touch `ctx.rng`: each choice is a pure hash
  `Fmix32(StableHash32("{fillSeed}|m={m}"))` (and `|v` for the procedural variant;
  the MurmurHash3 finalizer is needed because FNV-1a alone is nearly linear
  across measures)
  with `fillSeed = SongOrchestrator.ResolveFillSeed(trackSeed)`. Same seed ⇒
  same fills; fills off ⇒ no hash computed and output byte-identical.

Rhythm runtime should not silently depend on unrelated global randomness for style selection.

## 5. Meter authority contract

Rhythm runtime follows the package-wide rule:

- **Part.TimeSignature is authoritative**
- when a grid-authored `DrumPatternData` signature differs from the current Part, runtime adapts using normalized bar-time semantics
- adaptation occurs on a runtime clone
- authored assets are not silently mutated during runtime normalization

This is already part of current runtime truth and should not be described as future work.

## 6. Current implemented state vs deferred semantics

### Implemented and code-backed today

The following are already part of current runtime truth:

- deterministic style selection through seeded RNG
- beat-unit-aware timing
- runtime support for procedural, grid, and legacy pattern paths
- runtime normalization of grid-authored patterns to the active Part meter (meter fit:
  `KeepBeats` by default, `Stretch` opt-in; NORMALIZA-COMPAS-1)
- `StepState`-aware normalization in `NormalizeGridPatternForPartIfNeeded`
  (compile-fixed in Phase 6; no behavioral change to generated MIDI)
- per-step velocity in generated MIDI: `ComposeFromGrid` consumes
  `SnapshotAsStepVelocities()` as of 2026-05-23 (changelog-ssot.md). The
  `SnapshotAsIndices()` API remains available as a default-velocity-only
  view but is no longer called by any runtime composer.
- family-fallback percussion resolution in all three compose paths
  (PERC-FALLBACK-1): exact kit mapping → fixed-order family substitute →
  mute + actionable warning (GM-standard emission exists behind an opt-in
  flag, wired off)

### Present in the input surface but **not yet fully closed semantically**

The following controls already exist on `RhythmCardConfigSO`, but should **not** be documented as fully honored in runtime yet:

- `kickDensity`
- `snareGhostNoteChance`
- `hatSubdivisionBias`

These fields are real package-facing inputs, but their full musical meaning is still an active implementation area.
`fillEveryNMeasures` and `lastMeasuresAsFill` left this list on 2026-11-12
(MGP-DRUM-FILL-1, §3ter); the three groove-variation knobs are deferred to
their own batch (D5 = B).

**MGP-REPRO-1 (2026-11-13, D4 = A):** the three fields are `[HideInInspector]`
(serialized values kept, still read only by the `RhythmTrackComposer` log), so
nobody tunes a knob with no effect. Implementing them is queue item V5
("densidad, ghosts y charles"), which un-hides them.

## 7. Current package sequencing

The current package sequencing is:

1. ~~consolidate rhythm authoring and the dedicated authoring toolchain~~ — done (Phases 4–6)
2. ~~text/DSL authoring mode~~ — done (Phase 7)
3. ~~per-step velocity consumption in `ComposeFromGrid`~~ — done (2026-05-23)
4. persistence/repository cleanup for rhythm tools (Phase 8)
5. phrasing / feel semantics as a later runtime layer (Phase 9) — fills and accent contrast done (2026-11-12, §3ter); groove-variation knobs pending

## 8. Boundary with authoring docs

This document defines how runtime consumes rhythm inputs.
It does **not** define the full authoring UX.

Authoring authority lives in:
- `authoring/SSoT_Authoring_Rhythm_Patterns.md`
- `authoring/SSoT_Authoring_Tools.md`

Planning authority for the next rhythm editor milestone lives in:
- `planning/active/Roadmap_Rhythm_Authoring_MVP.md`

## 9. Boundary with cross-project docs

Cross-project docs may describe how ALWTTT chooses or injects rhythm bundles, but they do not override this runtime contract.

## 10. Update triggers

Update this SSoT when:

- rhythm path precedence changes
- determinism rules change
- meter normalization changes
- `RhythmCardConfigSO` runtime meaning changes
- phrasing/feel fields become semantically closed in runtime
- the future rhythm editor changes authored data contracts consumed by runtime
- the per-render override precedence (step 0) or the resolution readback changes
  (MGP-ALWTTT-DBG-1+3).
- the percussion fallback table contents, family grouping, or resolution
  order change (PERC-FALLBACK-1)
- onset publication changes (§3bis): its scope, the payload semantics, or the
  grid-only limitation (MGP-ALWTTT-BASS-POCKET-1)
- the harmonic-rhythm mark changes (§3quater): `HarmonicRhythmMarkSettings`,
  `DrumPushPlanner` or where it runs
