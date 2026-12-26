# SSoT — Runtime Generation Orchestration

## Scope

This document is the primary authority for MidiGenPlay generation and orchestration flow:

- `MidiGenerator`
- `SongOrchestrator`
- `ComposerFactories`
- `GenContext`
- composer registration and render flow

## 1. High-level flow

The package builds MIDI through a runtime pipeline roughly shaped like this:

1. A configured `SongConfig` exists.
2. `MidiGenerator` prepares role-specific composer factories.
3. `SongOrchestrator` walks the song structure and parts.
4. For each track, an `ITrackComposer` is chosen and executed.
5. Generated track files are merged with metadata and optional metronome.
6. The resulting `MidiFile` is returned to the caller.

## 2. `MidiGenerator` responsibilities

`MidiGenerator` is the high-level entry point that:

- registers composer factories by `TrackRole`,
- builds the orchestration context,
- exposes helper methods for generation,
- and centralizes preflight/debug visibility.

It is the package-facing entry, not the per-track implementation surface.

## 3. `SongOrchestrator` responsibilities

`SongOrchestrator` is the runtime coordinator.

Its responsibilities include:

- stamping tempo and time signature metadata
- iterating parts/structure
- deciding track channels
- calling the appropriate track composer
- merging per-track MIDI output
- optionally adding metronome output
- preserving the part meter as the authoritative time basis

## 4. `ComposerFactories` responsibilities

`ComposerFactories` resolve which concrete composer to instantiate for a track role.

This keeps role-selection logic separate from orchestration and from composer-specific implementation details.

## 5. `GenContext`

`GenContext` carries generation-scoped inputs such as:

- tempo map and timing helpers
- RNG/seeded context
- helper delegates/services used by composers
- cross-composer coordination inputs
- **per-render pattern override** (`patternOverride`, Ask C / D-DBG4=A) and the
  **per-track readback sink** (`ReportResolved`, Ask A) — both swap/restored by
  `GenerateOne` exactly like `rng` and `trackSeed` (§5.3)
- **rhythm onset channel** (`GetRhythmOnsetsForPart` /
  `SetRhythmOnsetsForPartMusician`, MGP-ALWTTT-BASS-POCKET-1, D-PKT-SRC=B):
  a per-part publish/consume cache, same mould as the progression and melody
  caches, wired identically in BOTH entry points. List-backed per part so
  "first publisher wins" is publication (track-list) order by construction;
  empty/null publications are ignored (indistinguishable from not
  publishing). The helper factories `SongOrchestrator.CreateSetRhythmOnsetsForPartMusician`
  / `CreateGetRhythmOnsetsForPart` are `public static` test seams — see the
  convention note in §5.6. This channel introduces the package's first
  composer→composer DATA dependency (Rhythm publishes, Bass consumes); it is
  order-sensitive by design (D-PKT-ORDER=A) and the consumer owns the degrade
  path.

This context should be treated as orchestration-owned runtime state, not as a gameplay/session bridge.

### 5.1 Seed threading (caller-supplied seed) — MGP-ALWTTT-SEED-1

Both render entry points accept an optional caller-supplied seed:

- `GenerateSong(SongConfig song, int? seedOverride = null)`
- `GenerateSinglePart(part, rolesForChannels, partIndex, bpmOverride, instrumentOverrides, seedOverride, patternOverrides)` — `instrumentOverrides` and `patternOverrides` are keyed on `MusicianTrackKey` (§5.3)

The contract:

- **Base-seed resolution happens exactly once per render call:**
  `baseSeed = seedOverride ?? settings.defaultSeed`.
- **Every derived seed comes from the base seed** — the per-part / per-repetition
  `GenContext.rng` and every per-track RNG (including the RNG stream that drives
  palette selection through the shared `PaletteSelector`). There is no seed site
  in the orchestrator that bypasses the base seed.
- **Seed policy is host-side.** When the seed changes and what it derives from
  (per-song, per-render, per-anything) is the caller's decision. The package
  never invents per-render entropy on its own; it only consumes what it is
  given. (Determinism invariant: same inputs + same seed => same outputs.)
- **Backward compatibility is bit-exact.** When no seed is supplied, all derived
  seed strings and arithmetic are identical to the pre-SEED-1 behavior
  (`defaultSeed`-anchored). This is guarded by golden-value regression tests in
  `Tests/Editor/SongOrchestratorSeedTests.cs` (FNV-1a goldens captured against
  the pre-batch seed-string formats).
- **Derivation seams are internal, testable functions** on `SongOrchestrator`:
  `ResolveBaseSeed`, `ResolveRepContextSeed` (`(base + partIndex*397) ^ rep`),
  `ResolvePartContextSeed` (`base + partIndex*397`), `ResolveTrackSeedSong`,
  `ResolveTrackSeedPart` (both FNV-1a over the legacy seed-string formats),
  `ResolveArticulationSeed` (FNV-1a over `"{trackSeed}|artic"`,
  MGP-ALWTTT-ARTIC-1) — a dedicated substream seed for the Random-articulation
  figure roll, derived from the per-track seed so it never consumes the shared
  `ctx.rng` stream; since CA-V1 it is consumed by the bass composer as well as
  the backing composer, which is safe precisely because `trackSeed` already
  folds in role and musicianId — `ResolveArticulationRateSeed` (FNV-1a over
  `"{trackSeed}|articrate"`, CA-V1) — a SEPARATE substream for the
  arpeggio-rate roll, kept apart from `|artic` so that enabling the rate
  sentinel cannot shift the figure sequence (D-V1-RATE-STREAM=A) —
  `ResolveVelocityJitterSeed` (FNV-1a over `"{trackSeed}|articvel"`, CA-V1) —
  consumed as a SEED FOR A PURE MIX rather than as a stream: no `System.Random`
  is constructed from it, which is what keeps the articulator RNG-free
  (D-V1-JIT-SRC=A) — and `ResolveTempoSeed`
  (FNV-1a over `"{baseSeed}|p={partIndex}|tempo"`, BPM-DET-1) — a dedicated
  per-part-occurrence substream seed for the render-path tempo roll (§5.2),
  derived from the base seed and independent of every arithmetic context seed
  above.
- `ResolveWalkSeed` (FNV-1a over `"{trackSeed}|walk"`, B3 WALK-2) — the
  improvised-walk substream KEY. Unlike the roller seeds it never feeds a
  stateful `System.Random`: the bass consumes it as the key of a pure
  per-(event, hit) integer mix (the VelocityJitter idiom), so no draw order
  exists downstream of it and no toggle can shift anything derived from it.
- **`GenContext.trackSeed`** exposes the per-track seed int behind the
  per-track RNG; `GenerateOne` swap/restores it exactly like `ctx.rng`.
  Composers may derive dedicated deterministic substreams from it but must
  not repurpose it as an entropy source of their own invention. Outside
  `GenerateOne` it is `0` (still deterministic).
- Consumer projects reach this surface through their render bridge (e.g.
  `MidiMusicManager.RenderSinglePart` forwards `seedOverride`); the bridge is a
  pure pass-through and holds no seed policy either.

### 5.2 Tempo resolution (BPM-DET-1)

Per-part tempo (BPM) is resolved once per part-occurrence, in strict precedence:

- **`GenerateSinglePart`:** `bpmOverride ?? PartConfig.ExplicitBpm ?? seeded-roll`.
- **`GenerateSong`:** `PartConfig.ExplicitBpm ?? seeded-roll` (there is no
  `bpmOverride` parameter on the song entry).

`PartConfig.ExplicitBpm` is a **live reader** on both entries (BPM-DET-1 flipped
it from written-never-read). The **seeded roll** picks uniformly from
`MusicTheory.GetValidBpms(range, rule)` — the same valid-BPM set the legacy
helper used (multiples-of-ten within the `TempoRange` band) — using a
`System.Random` seeded by `SongOrchestrator.ResolveTempoSeed(baseSeed, partIndex)`:
`SongOrchestrator.RollTempoBpm(tempoSeed, range, rule)`. Both are internal,
testable seams (`Tests/Editor/SongOrchestratorSeedTests.cs`).

Contract points:

- The tempo seed keys on `(baseSeed, partIndex)` only — **not** `rep`. Tempo is
  chosen per part-occurrence (the roll sits above the repetition loop), so all
  repeats of a part-occurrence share a tempo, and two `Structure` entries that
  reuse the same part index roll the **same** tempo (a deliberate consequence of
  D-BPM2-KEY; this output has no pre-seed golden to preserve).
- The roll is a dedicated substream: it draws from its own `System.Random` and
  never perturbs `ctx.rng` or any per-part/track draw.
- `MusicTheory.GetBPMFromRange` is **unchanged** and stays off the render path;
  its remaining callers (`ChordTrackComposer`, which reads only `BeatsPerMeasure`
  from `GetTimeSignatureDetails`) are unaffected by construction. Seed policy
  stays in the orchestrator; `MusicTheory` stays an unseeded helper.
- **Backward compatibility:** for any caller supplying `bpmOverride` (or a part
  with `ExplicitBpm` set), the resolved BPM — and therefore the render — is
  bit-identical to before. Only the previously-unseeded roll changes
  (unseeded → seeded); there is no reproducible baseline to preserve, so no
  golden is faked (determinism is asserted instead).
- **Bands (MGP-REPRO-1, 2026-11-13, D5 = A):** VerySlow 70–100, Slow 101–120,
  **Moderate 121–170** (was 131–170: 130 BPM was never rolled under
  MultiplesOfTen), Fast 171–200, VeryFast 201–240. A full re-band (Music Lab
  proposal, multiples of five, Moderate 115–135) is queued for an ear test; it
  would move the consumer's default song tempo.
- **Consumer use (ALWTTT, MGP-REPRO-1):** ALWTTT resolves the BPM itself and
  passes it as `bpmOverride`; with a song seed it now calls
  `RollTempoBpm(ResolveTempoSeed(songSeed, partIndex), range, MultiplesOfTen)`,
  so its tempo equals the package's own seeded roll for the same seed. Its
  root, melodic instruments and drum kit are hashes of
  `songSeed|p|musician|role|what` over name-sorted pools (consumer policy; see
  ALWTTT `SSoT_Dev_Mode.md` §20.3).

### 5.3 Per-track keying, readback, and per-render override (MGP-ALWTTT-DBG-1+3)

**Keying (D-DBG1=A).** Every per-track surface of `PartRender` and the
per-render override map is keyed on `MusicianTrackKey (musicianId, TrackRole)`,
not on `musicianId` alone. A single `musicianId` may own several roles in one
part (the BASS-1 case); a string key silently dropped the second role's stem /
instrument. The re-keyed surfaces are `PartRender.stemsByMusician`,
`melInstByMusician`, `percInstByMusician`, the new `resolvedByTrack`, and the
`GenerateSinglePart` `instrumentOverrides` parameter.

**Track identity tag (ID-1=A).** `SongOrchestrator` tags each rendered track
chunk with `mus:{musicianId}:{TrackRole}` (was `mus:{musicianId}`). The tag is
the single source of a chunk's identity; stem collection parses it back. The
format is internal surface (stamped and parsed only in `SongOrchestrator` via
`FormatMusicianTag` / `TryParseMusicianTag`); parsing treats the LAST `:`
segment as the role, so a `musicianId` containing `:` round-trips. A legacy
`mus:{id}` tag (no role segment) fails the parse and is skipped — stamping and
collection change together, so no mixed-format state exists within a render.

**Readback (Ask A, D-DBG2=A, D-DBG3=A).** `GenContext.ReportResolved :
Action<ResolvedTrackChoice>` is a per-track sink installed and collected by
`GenerateOne` with the same swap/restore discipline as `ctx.rng` / `ctx.trackSeed`
(null outside `GenerateOne`, and in `GenerateSong` there is no `PartRender` to
collect into). A composer invokes it AT MOST ONCE per `Compose` with what it
actually resolved; `ITrackComposer` is unchanged. The orchestrator's sink stamps
`(musicianId, TrackRole)` authoritatively — composers fill only content fields.
Source identity is by **source-asset name captured pre-clone** (D-DBG3=A); no
GUIDs at runtime. `ResolvedTrackChoice` content by role:
Rhythm → source / sourceAssetName / paletteName / proceduralStyleId;
Backing → source / sourceAssetName / paletteName / progressionRoman /
resolvedFigures (Random articulation only, emission order);
Melody → source / sourceAssetName (authored) or melodyArchetypesBySpan
(procedural, one entry per chord span);
Bassline → usesSharedProgression / source / progressionRoman.
**Harmony is not reported in v1** (ID-2=A — outside the ALWTTT Asks); the sink is
null-safe, so a Harmony track simply produces no `resolvedByTrack` entry.

**Per-render override (Ask C, D-DBG4=A).** `GenerateSinglePart` accepts a
trailing `IReadOnlyDictionary<MusicianTrackKey, PatternDataSO> patternOverrides`.
The orchestrator installs the matching entry on `GenContext.patternOverride` for
exactly the duration of each track's `Compose` (swap/restored like `rng`). It is
**precedence step 0** in each composer — it wins over card override/palette,
`TrackParameters.Pattern`, recipes, and procedural generation. Composers
clone-on-apply and treat a type mismatch as **warn + ignore** (fall through to
the normal precedence chain). The value type is the common `PatternDataSO` base
(`DrumPatternData` / `ChordProgressionData` / `MelodyPatternData`). **Bassline
ignores the override in v1** (warn) — the bass renders the shared progression, so
overriding it there would open a second mutation path into shared state; override
the Backing track instead (its override is the shared progression, by the same
don't-overwrite discipline the card override already uses).

**Backward compatibility.** With no `patternOverrides` map (or an empty one) and
no seed, output is bit-identical to pre-batch: no composer consumes
`ctx.patternOverride` when it is null, `ReportResolved` is side-effect-free
observability, and the re-key does not alter draw order. Guarded by
`Tests/Editor/PatternOverrideAndReadbackTests.cs` (null-map == empty-map ==
re-run FNV equality) and `SongOrchestratorKeyingTests.cs`.

### 5.4 Consumer mix gain (MGP-MIX-1)

`GenerateSinglePart` accepts an optional per-render map
`IReadOnlyDictionary<MusicianTrackKey, float> mixGains`. Contract:

- **Per-entry emission gate.** A track emits exactly one CC7 (channel volume)
  on its own channel **iff** it has an entry in the map. Null map, empty map,
  or no entry ⇒ zero new events ⇒ bit-identical to the pre-seam render.
- **Value.** `clamp(round(Instrument.volume01 × gain × 100), 0, 127)`
  (`Mathf.RoundToInt`). Identity (1.0 × 1.0) = 100, the GM channel-volume
  default, so gain 1.0 is level-neutral next to un-entried tracks.
  `volume01` is authoring-clamped 0..1; boost headroom comes only from
  gain > 1 (saturation at gain ~1.27 for an unauthored instrument).
- **Insertion point.** `GenerateOne`, after `TrimFileToLength` /
  `TagTrackWithMusician`, before `ShiftFile` / `MergeInto`, via
  `MidiGenerator.ApplyChannelVolume` on the per-track file (lands after the
  bank/patch preamble). This gives `ApplyChannelVolume` its first package-side
  call site; the utility itself is unchanged.
- **Rhythm excluded in v1 (D-MIX-4=A).** All Rhythm tracks share channel 9
  (`BuildChannelMap`), so a per-musician CC7 there cannot target one drummer.
  A `TrackRole.Rhythm` entry is warn + ignore (same contract shape as
  Bassline in `patternOverrides` v1). Metronome: out by construction (not a
  musician track, never keyed).
- **Readback (D-MIX-5=A).** `PartRender.appliedCc7ByTrack
  : Dictionary<MusicianTrackKey, int>` — the CC7 actually emitted, entries
  only for gained melodic tracks. Orchestrator-stamped; deliberately NOT on
  `ResolvedTrackChoice` (that surface reports composer resolutions; this is
  an orchestrator application).
- **Determinism.** Pure data: no `ctx.rng`, no seed-chain involvement. Same
  seed + same map ⇒ same bytes. Test-pinned in
  `SongOrchestrator_MixGainTests` (identity gates, application, law, clamps,
  Rhythm exclusion, note-identity of the stripped render).
- `GenerateSong` does not take the map in v1 (no consumer of that path needs
  it; extend on demand).
- Playback-layer separation: `IMixController` / `PassthroughMixController`
  (live channel control via `IPlayMidi`, ducking/highlight) are a distinct
  plane. MIX-1 lives in the bytes; both compose at the synth.

### 5.5 Host-supplied default progression (MGP-ALWTTT-BASS-SOLO-1)

**Surface (D-SOLO-SURF=A2).** `GenerateSinglePart` accepts a trailing optional
`ChordProgressionData defaultProgression`, declared on `ISongOrchestrator` and
implemented by `SongOrchestrator`. Before the track loop, the orchestrator
pre-seeds the per-render `progressionByPart` cache with it, so the shared
channel is populated for parts that have no Backing track and therefore no
publisher. `GenerateSong` does NOT take the parameter in v1 (the jam path is
`GenerateSinglePart`).

**Guard (D-ORD-GUARD=A, supersedes D-SOLO-GUARD=A).** The default is warn +
ignore only when a Backing track CARRIES A HARMONY SOURCE; an
articulation-only Backing row does not displace it. See §5.7 for the sniff, the
appended `SeededBackingArticulationOnly` result, and the recorded palette-pick
edge. The warning still names the alternative — the per-render `patternOverride`
on the Backing track (§5.3, precedence step 0).

**Semantics.** Seeded as-is (no TS normalization on this path, D-SOLO-NORM=A —
hosts author the default in the part TS) and as a name-preserving runtime clone,
so no runtime state aliases the asset. RUNTIME-REQUALITY (§4.1 of
`authoring/SSoT_Authoring_Chord_Progressions.md`) is applied here for opt-in
assets, since no backing composer runs on this path to do it; when requality
clones, that clone IS the seeded instance (single clone, never two).

**Backward compatibility.** A null default (the default value) performs no
seeding at all: zero rng draws, zero allocations, byte-identical output. The
seam is exposed as the public static `SongOrchestrator.TrySeedDefaultProgression`
returning `DefaultProgressionSeedResult { NotSupplied, Seeded,
IgnoredBackingPresent }`; guarded by
`Tests/Editor/SongOrchestrator_DefaultProgressionTests.cs`.

Because it shares the entry point, this backing-less seed path inherits B1
with no edits of its own: the color table (when the default enables it) and
secondary-dominant resolution run here too. Zero code changes in
`SongOrchestrator`.

**Seam compatibility.** The original 3-parameter
`TrySeedDefaultProgression(part, default, cache)` is retained VERBATIM in
behavior, guard included (binary "any Backing present"), as the pinned
pre-ORDER-1 seam; `SongOrchestrator_DefaultProgressionTests` runs against it
unmodified and is the BC pin. The orchestrator calls the 4-parameter overload.
Both share one seeding core (clone + requality + cache write).

### 5.6 Test-seam visibility convention (F-IVT-STALE, recorded at B0)

Named orchestration/composer seams that exist for EditMode tests are declared
`public static` in practice, not `internal`. `Runtime/AssemblyInfo.cs` carries
`[assembly: InternalsVisibleTo("MidiGenPlay.Tests.Editor")]`, but no test in the
package exercises internal access, and the members its comment cited as
"internal seams" (`ChordTrackComposer.TryDirectionalFirstChordCore`,
`SongOrchestrator.ResolveTrackSeedPart`) are public — as are
`BassTrackComposer.ResolveArticulation`, `TrySeedDefaultProgression`,
`DefaultProgressionSeedResult`, `ChordProgressionRequality.TryMapCoreQuality`,
the §5 onset-channel factories, and (MGP-ALWTTT-HARMONY-1)
`HarmonyTrackComposer.ResolveHarmonyNotesCore`, `.ResolveGuideMelody` and
`.ResolvedHarmonyNote`. The directive is therefore INERT (likely a
test-assembly name mismatch) and is retained only as an escape hatch. **The
convention on record is `public`**; a batch that wants the internal discipline
back must first confirm the real test `.asmdef` name and re-run the suite. Doc
sites that described any of the above as "internal" were corrected at B0.

### 5.7 Composition passes and deferred merge (MGP-ALWTTT-BASS-ORDER-1)

**Passes (D-ORD-MECH=A).** Both entry points (`GenerateSinglePart` and
`GenerateSong`, D-ORD-SCOPE=A) compose each part in three passes over the SAME
track list:

- **PASS 0 — `Rhythm`** (MGP-BASS-ACCENT-1 moved it ahead of the listeners;
  MGP-COMP-ACCENT-1, D1=D, 2026-11-20, moved it ahead of Backing too).
  Publishes onsets and accents before any listener composes — the Backing now
  listens as well — so a listener listed before the Rhythm row still hears it.
  Rhythm consumes no shared harmony, so running before Backing changes no
  Rhythm byte.
- **PASS 0b — `Backing`.** The shared-harmony publisher. Runs before every
  harmony consumer, so the resolved / TS-normalized / re-qualified progression
  is published before any consumer composes. It also publishes its accent
  claims (role `Backing`) for the bass (§5.7 «Accent claims» below).
- **PASS 1b — everything except `Backing`, `Rhythm` and `Harmony`**, and
  except a melody that listens (PASS 1c).
- **PASS 1c — a listening figure melody** (MGP-MEL-LISTEN-1, V7, 2026-11-30;
  `SongOrchestrator.ComposesInPass1c`: `Melody` role, figure mode,
  `listen.mode = On`). It composes after the bass so it can hear the claims of
  Backing and Bassline. Both entry points. With no listening melody the pass
  is empty and every render is unchanged (test-pinned). Composer side:
  Melody SSoT §7.4.
- **PASS 1d — a bass that echoes the voice** (MGP-BASS-ANSWER-1, V7x,
  2026-12-01; `SongOrchestrator.ComposesInPass1d`: `Bassline` role, a melody
  of the part leaves turns, and the card or any variant of its palette answers
  with Echo). It composes after the melody of 1c to read what it sang
  (`GenContext.melodyCall`). Trade-off: that melody does not hear this bass's
  claims. Any other bass stays in 1b; with no echo the pass is empty.
  Composer side: Bass SSoT §3.11. **Also a bass that follows the voice's
  rule** (MGP-BASS-RULE-1, CANON-1): by card, or by the level's
  `bassRuleAnswer`. It reads `GenContext.ruleSung`. Bass SSoT §3.14.
- **Turn-fill post-pass** (MGP-BAND-CONNECTION-4, 2026-12-08;
  `SongOrchestrator.ApplyTurnFill`, after PASS 1d and before the merge; right after it, `ApplyRuleMirror` adds the mirror
  of the voice to the chords, Backing SSoT §8.12). Not a
  compose pass: it rewrites drum fills that fall inside the bass's answer. Only
  when the connection level's row asks for it, a melody leaves turns and a bass
  answered; otherwise no drum byte changes. See «Slice 4» below.
- **PASS 2 — `Harmony`.** Reads Melody via the guide-note cache; the cache's
  contract, including which melody is followed and what Harmony writes back,
  is §5.9.

**Turns prepass (MGP-BASS-ANSWER-1).** Before PASS 0, next to the WH-1d
prepass, the orchestrator publishes `GenContext.melodyTurns`
(`SongOrchestrator.MelodyTurnsOf(part)`: the first Melody track in list order
whose card renders by figure, listens and has turns on), because the bass
composes before the melody that leaves them. Pure: it reads the cards only.
Null = nobody leaves turns = every bass byte-identical.

**Connection level (MGP-BAND-CONNECTION-1, 2026-12-01).**
`SongConfig.PartConfig.Connection` (`BandConnection`) is set by the host per
render and copied to `GenContext.connection`. `ByCards` (default) = the cards
rule, byte-identical. From `Independent` up it is a command, not a ceiling: it
overrides what the melody card's listen block and the bass card's answer block
say about mode, turns and echo, and keeps every other field of those blocks.

| Level | Melody listens | Turns | Bass answer |
| --- | --- | --- | --- |
| `ByCards` | the card | the card | the card |
| `Independent` | no | no | — |
| `Listening` | yes | no | — |
| `Conversation` | yes | yes | On, the card's phrase (Echo becomes Arch) |
| `Echo` | yes | yes | On, a whole Echo (the bass composes in 1d) |

**Floors (MGP-BAND-CONNECTION-2, 2026-12-02).** `AtLeastListening`,
`AtLeastConversation` and `AtLeastEcho` are the same three steps as a floor: the
level only adds to what the cards already do. A card that listens, leaves turns
or echoes keeps doing it under a lower floor (the block is returned as it is, same
object); a card that does not is raised to the step. `Independent` has no floor
(it would be `ByCards`). A game sends floors, so a card the player earned never
plays worse; benches and tests use the commands. `BandConnectionLevels.Floor(step)`
maps 1..3 to the floors and `IsFloor()` tells them apart.

**The level's echo is whole.** At `Echo`, and at `AtLeastEcho` when the card does
not echo by itself, the answer block is forced to both bars and to play over the
drum fill (`length = BothBars`, `fills = Play`): an echo cut by the fill does not
read as an echo (heard in a gig, 2026-12-02). Since slice 4 it also keeps the
card's style (`echoStyle = CardStyle`, Bass SSoT §3.11): a plain echo over a slap
card and a flat voice went down instead of up (escalera 6, 2026-12-02). A card
that echoes on its own (`ByCards`, or under a floor) keeps its own `length`,
`fills` and `echoStyle`.

It reaches `MelodyTurnsOf`, `ComposesInPass1c` / `1d`, `MelodyTrackComposer`
(`MelodyCardConfigSO.ListenAt`) and `BassTrackComposer`
(`BassAnswerSettings.At`). It does not touch procedural melodies.

**The whole band (MGP-BAND-CONNECTION-3, 2026-12-03).** The level also resolves
what the bass and the chords hear of the drums and how the drums mark the
harmonic rhythm. The ladder is data: `BandConnectionTable` (Runtime,
`Composition/Data`), one `Step` per level 0–3 with the chords' and the bass's
`AccentFollowSettings`, `bassFollowsPush` and the drums'
`HarmonicRhythmMarkSettings`. `PartConfig.ConnectionTable` (non-serialized,
copied to `GenContext.connectionTable`) lets a host or a style bring its own;
null = `BandConnectionTable.Default`, and a missing step falls back to it.

| Step | Chords (Backing) | Bass | Bass follows the push | Drums |
| --- | --- | --- | --- | --- |
| 0 | Off | Off | no | no kick, no crash, no lead-in |
| 1 | AttacksAndGaps, Snare, ≤ 1 new hit per bar | Attacks, Kick, ≤ 1 | yes | kick on the push |
| 2 | same, ≤ 2 | Attacks, Kick, ≤ 4 | yes | + crash on alternate changes, lead-in |
| 3 | Snare + Cymbals, ≤ 2, enters and closes the fill, full chord on the accent | Kick + Toms, ≤ 4, enters and closes the fill | yes | + crash on every change, open hat, setup snare |

Rules (`AccentAt`, `BassFollowsPushAt`, `DrumMarksAt`):

- `ByCards` returns the card's own block (same object): byte-identical.
- A **command** returns the step's row whole, also downwards.
- A **floor** never makes the card worse. A card that does not strike
  (Off / Reinforce) takes the step's row unless the step asks for no more than
  the card. A card that strikes is raised field by field: mode by rank
  (Off < Reinforce < Attacks < AttacksAndGaps), max hits per bar by max, lanes by
  union, entry / close / full chord by OR, the rest stays the card's. The push is
  an OR. Drums: a kick `Off` rises (`Move` is kept), crash by rank
  (Off < PhraseStart < Alternate < Every), booleans by OR, hat-on-one the card's.
- `Phrases`, `Random` and `SlapPocket` are style: the level never touches them.
- Only Backing chords are resolved; drums compose first (PASS 0) and are
  resolved with the same level.

Heard in the Card Bench (CONEXION-R3, 6 of 6 ✓) and in a gig (PASS):
`research/2026-12-02-conexion-pruebas/resultados-2026-12-02.md`.

**Slice 4 (MGP-BAND-CONNECTION-4, 2026-12-08).** Three more fields per `Step`,
none of them expressible in a card, so `ByCards` never sees them:

| Field | Default table | What it does |
| --- | --- | --- |
| `turnFill` (`Card` / `CloseWithAnswer`) | step 3 = `CloseWithAnswer` | A drum fill that starts inside the bass's answer is rewritten to play the answer's rhythm on the snare, in crescendo (`DrumTurnFill`). With an echo that rhythm is the voice's. |
| `answerPlaysFillBelowBpm` | step 2 = 90 | Below that tempo, an answer the LEVEL turned on plays under the fill instead of resting (`AnswerAt`). |
| `unison` (`where` Off / PhraseEnd / EveryBar, `lead` Chords / Bass / Both, `phraseBars`) | Off at every step | Style data. In a unison bar the bass strikes exactly the chords' new hits (their claims, forced) instead of its own. |
| `bassRuleAnswer` (`None` / `LastBreath` / `EveryBreath`; CANON-1, 2026-12-24) | steps 2 and 3 = `EveryBreath` (step 2 was `LastBreath` until 2026-12-26) | With a voice that sings by a rule, any bass answers in its breaths (Bass SSoT §3.14). |

- **Turn fill.** The drums compose first and cannot know the answer, so the
  rewrite is a post-pass over the drum track (every Rhythm track of the part),
  4/4 only. The fill's window is its first stroke to the end of the bar of its
  last. Kept: the kick, and every stroke the chords or the bass already claimed
  (they composed hearing the first fill). Fewer than two answer notes inside the
  fill (an answer that rests there) = the fill stays. The bass publishes
  `GenContext.bassAnswerOnsets`. The accents already published are not
  re-published: nobody composes after it except Harmony.
- **Slow tempo.** `BandConnectionTable.AnswerAt(card, level, bpm, table)` =
  `BassAnswerSettings.At` plus the rule. A block that the card rules (`ByCards`,
  or a floor over a card that already answers) is returned as it is, same object;
  `Pedal` is the card's style and stays.
- **Unison.** `UnisonAt(card, level, table)`; null at `ByCards`, on a `Phrases` /
  `Random` card (R6) and when the row is Off. The chords compose first, so the
  unison is always "the bass copies the chords' claims"
  (`AccentFollowPlanner.CopyClaimsInUnisonBars`); `lead` decides whose hits they
  are: with `Bass` or `Both` the chords, in the unison bars, strike on the bass
  row's lanes and budget (`HeardInUnisonBars`), an approximation of "the chords
  copy the bass". A command is exact (the bass's own budget in that bar is
  spent); a floor over a card that strikes keeps the card's hits and adds the
  chords' (`UnisonKeepsOwnHits`). A unison bar without claims is left alone.
  **Off in the default table:** on the ear page it was liked (disco: only the
  phrase's last bar), but with the game's sounds it was not heard as a step
  (CONEXION-R4 1–4: funk "no noto la diferencia", rock "me gusta más A"). A
  style's table turns it on.
- **Heard.** Card Bench battery CONEXION-R4 (8 tests: turn fill, echo style and
  slow tempo ✓; unison ~) and a gig with floors 2 → 3 (PASS, on ALWTTT's
  `cobertura-2b` deck, heard while the unison was still on at step 3): `research/2026-12-07-conexion-r4-pruebas/`.
- **Tests.** `BandConnectionTableTests` sections 3–5. The parity "each step
  sounds like the cards that say the same" still holds for the default table.

**Host duty:** a host
that sets a level other than `ByCards` must add it to the cache keys of the
Melody, Bassline, Backing and Rhythm stems, and recompose a part whose level changed even when
its cards did not. ALWTTT does both since CONEXION-1 (2026-12-02; Backing and Rhythm since 2026-12-03):
`SongConfigBuilder.ConnectionLevel()` is its single decision point (since MUSICA-2,
2026-12-20, a floor from the sum of the sounding musicians' levels; F5
`conexion.nivel` overrides it), the
stems carry `|cx:N`, and `CompositionSession` invalidates the stored loop when
the level moved. The Card Bench always renders with its own column's level.
Slice 4 adds to the duty: with `turnFill = CloseWithAnswer` and a melody that
leaves turns, the Rhythm stem reads the bass (and what the bass reads) and the
chords; a bass under a unison reads the chords' claims even when its card does
not avoid them; and with `answerPlaysFillBelowBpm` the bass stem depends on the
part's tempo. ALWTTT: `SongConfigBuilder.SliceFourSegment` (`|tf:`, `|un:`,
`|tp:`). A host that sends its own table must also key the table.

**Accent claims (MGP-COMP-ACCENT-1, D10).** A follower that strikes NEW hits
on drum accents (Backing, Bassline) publishes the instants it took through the
existing accent channel under its own role
(`ctx.SetAccentsForPartMusician(part, role, …)`, read with
`AccentFollowPlanner.ClaimedBeats`). Because Backing composes before the bass,
a bass with `avoidClaimedAccents` skips the accents the chords already struck.
Fill entry / close hits are always shared. Nothing is published when no
follower strikes, so every pre-V4 render is unchanged.

**Deferred merge.** Passes no longer merge into the part file as they go. Each
track's composed, trimmed, tagged, gain-applied and shifted `MidiFile` is
parked in a slot indexed by its position in the track list; after PASS 2 the
slots are merged in INDEX order (PASS 1a / 1b do not change this). The merged chunk sequence
`[meta, metro, track0..N]` therefore follows the TRACK LIST, not the compose
order, and is byte-identical to the pre-ORDER-1 layout whenever per-track
content is unchanged.

**Why this is safe for identity.** Channel allocation, `ChannelRoles` and the
`mus:` tags already derive from list position, and per-track seeds already key
on `(role, musicianId)` — never on compose order (§5.1). No PASS 1 composer
consumes `producedByRole` for a Backing entry. Cross-track PUBLICATION
(progression cache, rhythm onsets, melody guide notes) still happens at each
track's own compose time; only the physical merge moved.

**Log note.** `GenerateOne` still emits its `Merged [role]` line at compose
time (text unchanged for log-tooling compatibility), so log order now reflects
COMPOSE order — Backing first — while the file's chunk order follows the list.
This asymmetry is intentional.

**Host-default guard (D-ORD-GUARD=A).** The orchestrator's own seeding call
uses a 4-parameter `TrySeedDefaultProgression` overload whose guard is the
static sniff `BackingTrackCarriesHarmonySource(trackCfg, renderOverride)`:
true iff a per-render `ChordProgressionData` override, a card
`progressionOverride`, a card palette with ≥ 1 valid entry (non-null
progression AND weight > 0), or an authored `TrackParameters.Pattern` is
present. A Backing row with none of these is articulation-only and does NOT
displace the host default; the seeded default is then consumed by the Backing
composer's shared-cache step (and thereby TS-normalized and re-qualified —
better than the raw D-SOLO-NORM=A path). Pure: zero rng draws, reads only
serialized asset / override state.

`DefaultProgressionSeedResult` gains the appended member
`SeededBackingArticulationOnly` (existing values unchanged).

**Precedence for the shared progression, final form:**

1. per-render `patternOverride` on the Backing track (imposes unconditionally),
2. Backing card: `progressionOverride`, else a weighted palette pick,
3. **host `defaultProgression`** — now also under an articulation-only Backing row,
4. Backing track's authored `TrackParameters.Pattern`,
5. procedural generation.

**Readback (D-ORD-RB).** `PartRender` gains `sharedProgressionSource`
(`ResolvedSource`, default `None`) and `sharedProgressionAssetName`, stamped
once at the end of `GenerateSinglePart` by the pure seam
`StampSharedProgressionReadback`. `ResolvedSource` gains the appended member
`HostDefault = 7` (values 0..6 are unchanged serialized/logged surface).
Mapping: the FIRST Backing entry in track-list order supplies the source,
except that `SharedProgression` + a seed having happened maps to
`HostDefault`; with no Backing entry, a seed maps to `HostDefault` and no seed
maps to `None` (consumers used private harmony, or nothing rendered).
Composers never report `HostDefault` — it is an orchestrator-level statement
about which source WON the shared channel, and it exists so hosts can key
render caches on that fact instead of the now-invalid "part has no Backing"
proxy.

### 5.8 Shared-progression carry channel (MGP-MEL-1 P7, D6=B)

**Readback.** `PartRender.sharedProgressionData` — a runtime CLONE of whatever
won the shared channel, taken after normalization and requality, with its name
preserved so it matches `sharedProgressionAssetName` (§5.7). Null when nothing
won the shared channel. Zero rng draws. It is a runtime instance, not an
asset: valid for the session, and it must never be written to disk.

**With a harmonic level (MGP-HARM-LEVEL-2, 2026-12-20).** When
`PartConfig.HarmonicLevel` arranged the shared progression, the readback carries
the progression from BEFORE the level (`ChordProgressionData.harmonicLevelSource`).
The host imposes it and sets the level again on each render, so ornaments never
pile up from loop to loop. What sounded = the readback plus that render's level.

**Host-side jam-continuity recipe.** Documented discipline; the package
mechanism is unchanged and D-ORD-GUARD stays as-is.

1. After every render, the host stores `render.sharedProgressionData`.
2. Next card is Backing WITH a harmony source and the tonality does NOT change
   → the host passes the stored progression as
   `patternOverrides[(backingMusician, Backing)]`. Precedence step 0 imposes
   and publishes it; the card contributes articulation and voicing only.
3. The tonality DOES change (the card carries a `TonalityEffect`, or adopts)
   → either let the card's harmony win (current behaviour), or "transport":
   impose the SAME stored object under the new part tonality. Degree-based
   data re-renders in the new mode for free — no transposition utility is
   needed or planned.
4. Backing played FIRST, with no prior jam harmony → unchanged: its
   progression leads.

The same recipe covers bass, melody and harmony, since all of them consume
`GetProgressionForPart`.

### 5.9 Melody guide-note cache (MGP-ALWTTT-HARMONY-1)

The per-part / per-musician melody cache is the channel by which PASS 2
(`Harmony`) follows a line composed in PASS 1 (`Melody`). Written by
`ctx.SetMelodyForPartMusician(part, musicianId, guideNotes)`; read by
`ctx.GetMelodyForPartMusician(part, musicianId)` and
`ctx.GetFirstMelodyMusicianIdForPart(part)`. Payload units are Part beats
(`SSoT_Composer_Melody_Track.md`, "Guide-note handoff").

**Lifetime.** The cache is constructed fresh **per repetition** inside
`GenerateSong`'s repetition loop, and once per call in `GenerateSinglePart`.
Nothing written during one repetition is visible to the next. Any reasoning
that depends on state carrying across repetitions is wrong.

**Which melody is followed (D-H1-5a=B).** `HarmonyTrackComposer` resolves its
target in two steps, in this order:

1. **Its own `MusicianId`**, by exact-key lookup, if the cache holds a
   non-empty melody for it. This is the SELF-HARMONY case and it is the normal
   case, not an edge: one musician holding both a Melody and a Harmony track is
   how a single voice harmonizes itself. Being an exact-key lookup, it does not
   depend on cache enumeration order.
2. Otherwise `GetFirstMelodyMusicianIdForPart` — the first Melody track in
   **track-list order** that published notes. PASS 1 composes in list order and
   the cache is insert-only, so this is stable in practice; it is nonetheless
   an ordering dependency, and a part with two melodies and a harmony musician
   who holds neither will follow whichever melody the host listed first.

With no usable melody, Harmony warns and emits an empty file. It never
fabricates a line.

**What Harmony writes back (D-H1-5b=A).** Harmony publishes its own line into
the SAME cache under its own `MusicianId`, so that a further voice could
harmonize the harmony. In the self-harmony case this REPLACES the entry the
Melody composer published under that key. This is benign for three independent
reasons, and all three must hold for it to stay benign:

1. Harmony is PASS 2, the last pass, so no non-Harmony composer reads the cache
   after the write.
2. The write swaps the list REFERENCE; the Melody composer's list is never
   mutated in place, and the Melody `MidiFile` is built before publication, so
   the rendered `mus:{id}:Melody` stem is already fixed. **Consumers hanging an
   articulatory singer off the rendered Melody stem via `RenderSinglePart` are
   therefore unaffected by this write** — stems are keyed
   `MusicianTrackKey(musicianId, role)`, and `Melody` and `Harmony` are
   distinct roles.
3. The cache is re-created per repetition and per single-part render (see
   Lifetime), so nothing leaks forward.

**Known edge, registered not fixed.** A SECOND Harmony track for the same
musician in the same part would resolve step 1 to the FIRST harmony's line and
harmonize that, not the melody. Deferred with the rest of the cache-contract
work (audit item 6).

## 6. Meter and timing rule

For package runtime rendering, the **Part time signature is authoritative**.

That rule matters for:

- metronome generation
- loop sizing
- normalization of authored data
- chord/rhythm pattern adaptation

### 6.1 Part length is a hard cap (LOOP-COMPASES-1, 2026-11-28)

`partTicks = ticksPerMeasure(Part TS) × Measures`. `GenerateOne` trims every
composed track to it (`TrimFileToLength`): notes crossing the end are cut, notes
starting at or after it are removed, and **every other event later than
`partTicks` is removed, whatever its type** (channel events and meta/text
events alike). The rendered file therefore ends at the part length; the host's
loop duration, which it reads from the last event, follows.

Before this rule only channel events were removed. The Backing track's `chd:`
chord markers of an 8-bar progression in a 4-bar part survived (bars 4 and 6),
so the loop lasted 6 bars with 2 silent ones. Parts whose authored material
fits inside the part are byte-identical. The orchestrator logs `[LOOP-1]` (under
`logGenerator`) when it drops meta events.

## 7. What this document does not define

This SSoT does not define:

- detailed backing/rhythm/melody composer internals,
- ALWTTT composition-session bridge logic,
- `MidiMusicManager` playback/cache semantics.

See the relevant composer SSoTs or cross-project reference docs.

## 8. Update triggers

Update this SSoT when:

- orchestration stages change,
- composer registration or selection changes,
- `GenContext` meaning changes,
- meter/loop/render contracts change,
- the seed-threading contract (§5.1) changes: new seed sites, a change to base-seed
  resolution, or any move of seed policy into the package,
- the tempo-resolution contract (§5.2) changes: the precedence
  (`bpmOverride ?? ExplicitBpm ?? seeded-roll`), the tempo seed's key material,
  or the split between the orchestrator's seeded roll and `MusicTheory`'s
  unseeded helper,
- the `PartRender` keying, the `mus:` tag format, the `ReportResolved` /
  `patternOverride` `GenContext` surface, or the per-render override precedence
  change (MGP-ALWTTT-DBG-1+3, §5.3),
- the consumer mix-gain contract (§5.4) changes: the per-entry emission gate,
  the composition law, the identity scale, the keying, the Rhythm exclusion,
  or the `appliedCc7ByTrack` readback shape (MGP-MIX-1),
- the rhythm onset channel changes (§5): its publish/consume shape, the
  first-publisher-wins ordering, or the empty-publication rule
  (MGP-ALWTTT-BASS-POCKET-1),
- the host-supplied default-progression channel changes (§5.5): the guard, the
  seeding site relative to the track loop, the clone/normalization discipline,
  or its extension to `GenerateSong`,
- the test-seam visibility convention (§5.6) changes, or the
  `InternalsVisibleTo` directive is repaired or removed.
- the composition-pass structure or the merge discipline (§5.7) changes: which
  roles compose in which pass, the deferred index-ordered merge, or the
  claim that chunk order follows the track list,
- the harmony-source sniff, the shared-progression precedence list, or the
  `PartRender.sharedProgressionSource` / `ResolvedSource.HostDefault` readback
  (§5.7) changes.
- the shared-progression carry channel (§5.8, MGP-MEL-1 P7) changes: the
  `PartRender.sharedProgressionData` clone point, its name preservation, its
  null semantics, or the documented host jam-continuity recipe.
