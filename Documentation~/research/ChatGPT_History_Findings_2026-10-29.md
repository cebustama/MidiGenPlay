# Research note: MidiGenPlay ideas recovered from Claudio's ChatGPT history

**Date:** 2026-10-29 · **Class:** research (exploratory; does not define implemented behavior).
**Source:** Claudio's ChatGPT history (3,431 conversations, Dec 2022 – Oct 2026; `D:\Projects\chats-chatgpt`,
outside this repo). Numbers `i` are rows of that project's `catalogo.csv`. Every idea below was **checked
against Claudio's own messages**; the model's answers were not reviewed. Anything marked **[inferred]** is the
note author's reading.
**Not touched:** SSoTs, `ssot_manifest.yaml`, `package.json`, changelog. If any idea is adopted, promote it into
the right SSoT through a batch and record it in `changelog-ssot.md`.
**Not checked:** whether any of these already exists in `Runtime/`. Grep before acting.

## Ideas

| i | Date | Claudio's idea |
| --- | --- | --- |
| 887 | 2024-12-23 | Five core human emotions, then "which characteristics make a song sound each of these emotions", in chords, intervals, progressions, inversions and melodies, tabulated. Then: describe a piano backing track as parameters. Origin of the emotion assets (see `Bookmarks_Findings_Emotion_Progressions_Rhythm_2026-10-27.md`). |
| 1174 | 2025-04-04 | Research how sonatas, fugues and other period forms handle harmony, melody and patterns, and apply it to ALWTTT's MIDI songs. |
| 835 | 2024-11-29 | Per-instrument note ranges: the song generator should take a min/max note (or a set of ranges) per MIDI Instrument SO; and check whether MPTK can read a preset's useful range from code. |
| 1624 | 2025-08-06 | Pan each band instrument by its side of the stage, plus a *Monster Train 2*-style "Advance": a musician at the back should move forward before a solo. (Game side: ALWTTT note `Docs/reference/ideas/2026-10-29_desde_chatgpt.md`.) |
| 1881 | 2025-10-02 | Three new Track Roles beyond Backing and Rhythm: **Bassline** (root, fifth and octave of each chord), **Melody**, and **Harmony**, which pairs with an existing Melody and replicates it at an interval (the fifth, or the next chord tone from the progression). Then "implement the minimal harmony next". |
| 2294 | 2025-12-06 | Bass pattern editor: if a progression asset is loaded, preview with it; if not, the grid is written in **chord degrees**, generic, like the chord progression grid. |
| 2112, 2237 | 2025-11-12, 2025-12-01 | Reuse the melodic phrase system for bass lines, maybe harmonies and rhythm fills; define minimal incremental tests, starting with one note per phrase. |
| 2329 | 2025-12-10 | Whistle as a character instrument (MIDI-style, *Mario 64* Koopa race as reference); vibrato via LFO/pitch bend at composition time (DryWetMIDI) or playback (MPTK); how close the soundfont + DryWetMIDI + MPTK pipeline can get to an analog synth. |
| 3293 | 2026-03-24 | Emulate the "MIDI slap bass" of *Street Fighter Alpha 2*'s player-select theme with soundfonts; asked for a technical requirements report. |

**[inferred]** 1881 and 2112 describe the same direction the package later took (roles and reusable
phrases). They are useful as design-intent history, not as open requests. 835, 1624, 2329 and 3293 read as
open requests from the game side; check `reference/cross-project/ALWTTT/` before treating any as new.
