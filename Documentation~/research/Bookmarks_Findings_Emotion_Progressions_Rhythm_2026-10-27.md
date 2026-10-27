# Research note: chord-emotion maps, Hooktheory and rhythm/melody ideas from Chrome bookmarks

**Date:** 2026-10-27 · **Class:** research (exploratory; does not define implemented behavior).
**Source:** Claudio's Chrome bookmark analysis (`D:\Projects\marcadores-chrome`, outside this repo). Numbers
`i` are rows of that project's `catalogo.csv`.
**Not touched:** SSoTs, `ssot_manifest.yaml`, `package.json`, changelog. If any idea here is adopted, promote
it into the right SSoT through a batch and record it in `changelog-ssot.md`.

## What is verified and what is not

- **None of the videos below has a transcript** (568, 590, 844, 849, 603). What is said about them comes from
  the title and description plus the bookmark analysis cards. Everything marked **[claim]** is the video's
  stated premise, not checked against its content. Everything marked **[inferred]** is the author's reading of
  how it could apply here.
- 664 (Hooktheory page): only the page description was captured: it announces Aria, a generative add-on for
  Hookpad. The progression list itself was **not** read.
- The repo side was checked by grep over `Documentation~` and `Runtime`: no mention of Euclidean rhythms or
  a chord-emotion table exists; the legacy `Runtime/Resources/ScriptableObjects/Patterns/Emotions/*` (10
  assets) is described in `reference/cross-project/ALWTTT/Handoff_MGP_BAGGAGE_1.md` as package-owned, alive,
  and not referenced by ALWTTT.

## 1. Emotion maps for chord progressions (568, 590, 664, 543)

| i | Source | What it claims | Status |
| --- | --- | --- | --- |
| 590 | Pur Pasteur, *Which Chord Sequences Produce Which Emotions (A Complete Map Of The Tonal System)* | Connects the seven degrees to each other and proposes "3 dimensions of harmonic movement" with emotional associations along the cycle of fifths. The PDF of the map is members-only. | [claim] |
| 568 | Alex Rome, *10 Chord Patterns for 10 Different Emotions* | Ten progressions, one per emotion (EDM-production angle). | [claim] |
| 664 | Hooktheory, *Common Chord Progressions (Theorytab)* | Popular progressions and the songs that use them; the page now also promotes Aria. | [claim] |
| 543 | *Creative Chord Choices* PDF | Diatonic seven plus "strands": secondary dominants, modal interchange, ii-V, tritone substitution, diminished, V alternatives. Same file already lives in Music Lab. | read in the bookmark analysis |

**[inferred] fit with the package.** The progression authoring already carries a tonality filter, cadence
and quality/color metadata in the import setup card (`authoring/SSoT_Authoring_Chord_Progressions.md`, CPE-META-2).
A mood layer would sit **above** that: a table `mood -> candidate Roman progressions` used by a consumer
(ALWTTT) to pick or import a progression, not a new generation path inside the composers. 590 is the more
general frame (transitions between degrees with an emotional weight), 568 a ready list of ten examples. The two
should be compared before trusting either; emotion-to-chord mappings are partly cultural and partly convention.

**Suggested next action.** Watch 568 and 590 with one question: do both agree on any mood? Keep only the
agreed ones as a draft table of 5-8 moods in Roman numerals, and format them with the
`chord-progression-importer` skill. Do not start from the legacy `Patterns/Emotions` assets without first
reading what they encode.

## 2. Rhythm: Euclidean patterns (844)

**844**, *Digging in to Euclidean Rhythms: Prime numbers, cool rhythms, and odd time signatures* (2024).
**[claim]** Euclidean rhythms come from a simple division algorithm and include a "zoo" of known world rhythms
and odd meters. **[inferred]** A Euclidean generator `E(k, n)` is deterministic by construction, which suits the
package. It is also a cheap source of patterns for odd and compound meters. It would be a **rhythm pattern
source**, parallel to the glyph DSL, not a change to the composers. It does not fix `MGP-METER-1` (the melody
running out of notes in 6/8, `planning/Backlog_Pending_Batches.md`), which is a melody problem.

**Suggested next action.** Before any design, confirm that the DSL can already express `E(3,8)`, `E(5,8)` and
`E(7,12)` by hand (they are just glyph strings); if it can, a generator is a convenience, not a capability, and
can wait until the backlog's METER-1 audit.

## 3. Melody: reduction into skeleton and ornament (849, 603)

- **849**, *How to Dissect a Melody* (Dec 2024): **[claim]** structural notes versus ornaments, "Different
  Melodies with the Same Skeleton". **[inferred]** The melody pipeline already works from a skeleton plus
  degradation (see `runtime/SSoT_Composer_Melody_Track.md`); the video's reduction could inform how
  variations keep the skeleton and change ornaments. Not verified against the SSoT.
- **603**, *Philip Glass: genius of the figured arpeggio*: **[claim]** a regular, parametrizable arpeggio figure
  with modal interchange examples. **[inferred]** A candidate backing figure; check first whether
  `ChordArticulator` arpeggio modes already cover it.

**Suggested next action.** Park both until MGP-METER-1 and the other numbered melody batches close; only then
read the melody SSoT with these two questions.

## 4. Libraries and tooling

- **609**, keijiro/Minis: Unity Input System extension for MIDI devices (README: notes with velocity above 63
  only). Consumer-side (live play in ALWTTT), not package scope. Unrelated to generation.
- **996**, MPTK (Pax Stellar): the captured text does not match the title (a stray comment). Treat as an old
  alternative to the current stack; not a source.
- **44**, Sebastian Lague on additive synthesis: audio synthesis, outside a MIDI-only package; mentioned only
  because it was tagged `midigenplay`.

## Addendum 2026-10-27: transcripts read

The videos have now been read in full (summaries in `D:\Projects\marcadores-chrome\profundo\fichas_videos.md`). Updates to the claims above:

- **590:** a degree-to-degree matrix with three motion dimensions (seconds, thirds, fourths) and an effect label per move. The labels are subjective: tag them "Inferred", not "Confirmed".
- **568:** mood recipes as degrees plus revoicing. The same neutral vi–VII–i loop changes mood depending on the melody, which argues for keeping mood partly on the melody side. The recipes are by ear, with no corpus.
- **331 (new):** a recipe for a "space" mood: tonic pedal, #IV or bVI colour chords, and reverb-heavy arpeggios.
- **849:** melody = skeleton plus layers of ornament (neighbour, passing, arpeggio, escape, displacement). This maps directly onto MGP-MEL-DEGRADE: degrading by removing layers.
- **844:** Euclidean rhythms as (steps, pulses, rotation). Relevant to the pending percussion kits and the 6/8 request.
- **603:** figured arpeggios with truncated bars (Glass).
