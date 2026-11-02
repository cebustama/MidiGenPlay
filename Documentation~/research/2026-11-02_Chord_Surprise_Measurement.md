# Research note: measuring surprise and uncertainty in the progression library

**Date:** 2026-11-02 · **Class:** research (exploratory; does not define implemented behavior).
**Decision (Claudio, 2026-11-02):** corpus option **C** (Billboard as base + own library as a layer); only the
offline measurement script now, everything that touches the package or ALWTTT after the 11-Dec demo.
**Tool:** `Tools~/surprise/` (README there). **Data snapshot:** `2026-11-02_chord_surprise_results.csv`.
**Background:** `2026-11-02_Cheung_2019_Uncertainty_Surprise_Pleasure.md`, `2026-11-02_Daikoku_Tanaka_Creativity_Body_Maps.md`.
**Not touched:** SSoTs, assets, runtime, `package.json`, changelog.

## What was measured

- Corpus: McGill Billboard 2.0 (CC0), 739 unique songs, 71,233 chord changes (Cheung used 745 songs, ~80,000 chords),
  alphabet of 149 (root × quality family) symbols; 10-fold cross-validation for the corpus distribution.
- Library: 48 `ChordProgressionData` assets (43 in ALWTTT + 5 MidiGenPlay samples, tests and smokes included) + 3 Music Lab
  progressions (Axis, 50s, 12-bar minor blues) + 2 sanity probes. Each looped 4 times.
- Two flavours per chord: **style** (long-term model: what a pop listener expects; persists) and **song**
  (long-term + short-term: what this listener expects after hearing the loop; wears out).

## Validation

- **Sanity probes:** `I IV V I` → style surprise 0.82 bits (among the lowest); `I bII7 #IV vii bVI7 III` → 11.14 (among the highest).
- **Robustness:** ranking of the library by style surprise vs. order 2 (Spearman ρ = 0.95), order 4 (0.97) and
  Billboard-only long-term model (0.98). The ordering does not depend on those choices.
- **Bugs found and fixed during the run:** `#` in numerals parsed as comment; first chord scored without context
  (now a start symbol); multi-mode assets read in Ionian with authored qualities (now home mode + re-quality as
  `qualityRenderPolicy` does); a leading `vi` read as minor.
- **Not validated:** whether these numbers match what listeners feel for *these* progressions. That needs ears (see next steps).

## Results (library, sorted from most "pleasant" by Cheung's saddle to least)

Corpus reference (style): surprise mean 4.24 bits (40th–60th pct: 1.63–3.61); uncertainty mean 2.11 bits (1.89–2.31).

| Progression | Mode | S style | U style | Peak (step, chord) | Zones per step (loop 2) | S song: loop 1 → 2 → 4 |
| --- | --- | --- | --- | --- | --- | --- |
| Prog_Min_BluesSoul_i7iv7 | Aeolian | 0.07 | 0.39 | 2 (5:7) | familiar familiar familiar familiar | 1.97 → 0.02 → 0.0 |
| Prog_Maj_Blues8c | Ionian | 0.95 | 1.25 | 5 (0:7) | familiar familiar familiar familiar ULSM familiar | 2.26 → 0.7 → 0.38 |
| Prog_Maj_Prestamo_bIII | Ionian | 0.59 | 1.74 | 1 (0:maj) | UMSL familiar familiar | 3.13 → 0.37 → 0.02 |
| Prog_Maj_Periodo_IVV_8c | Ionian | 0.82 | 2.01 | 2 (5:maj) | familiar resolución familiar familiar resolución familiar | 1.66 → 0.06 → 0.0 |
| Prog_Maj_Nubarron_bVI | Ionian | 1.39 | 1.85 | 2 (8:maj) | familiar UMSM UMSL | 3.99 → 0.44 → 0.02 |
| Prog_Maj_Cincuentas_8c | Ionian | 1.31 | 2.13 | 2 (9:min) | familiar UHSM resolución UMSL | 2.35 → 0.6 → 0.03 |
| MusicLab_Cincuentas | Ionian | 1.31 | 2.13 | 2 (9:min) | familiar UHSM resolución UMSL | 2.35 → 0.6 → 0.03 |
| Prog_Maj_Ragtime_SECDOM | Ionian | 1.17 | 2.12 | 2 (9:7) | familiar UHSM UMSL familiar | 2.86 → 0.42 → 0.03 |
| Prog_Modal_Eolico_Giro | Aeolian | 2.49 | 1.78 | 2 (8:maj) | UMSM remate familiar resolución UHSM | 2.62 → 1.4 → 0.67 |
| Prog_Maj_PuertaTrasera_bVII | Ionian | 2.52 | 1.74 | 4 (10:maj) | UMSM UMSL ULSM remate | 2.79 → 1.19 → 0.09 |
| Prog_Min_RotacionVII_8c | Aeolian | 1.78 | 2.1 | 2 (10:maj) | resolución ULSM ULSM resolución | 2.82 → 0.89 → 0.07 |
| Prog_Min_ivV_T2_34_8c | Aeolian | 1.8 | 2.01 | 5 (7:maj) | familiar resolución resolución familiar UMSH | 3.15 → 0.59 → 0.18 |
| Prog_Min_ivV_T2_8c | Aeolian | 1.8 | 2.01 | 5 (7:maj) | familiar resolución resolución familiar UMSH | 3.15 → 0.59 → 0.18 |
| Prog_Maj_ViejaEscuela_8c | Ionian | 1.71 | 2.33 | 3 (2:min) | familiar UHSM UHSM UMSL | 2.87 → 0.57 → 0.03 |
| Pachelbel 8c | Ionian | 2.0 | 2.2 | 3 (9:min) | familiar UHSM desconcierto UHSM familiar UHSM resolución ULSM | 2.62 → 0.76 → 0.08 |
| Prog_Maj_Axis_8c | Ionian | 1.95 | 2.33 | 3 (9:min) | familiar resolución UHSM resolución | 3.07 → 0.76 → 0.03 |
| Prog_Maj_AxisRot_8c | Ionian | 1.95 | 2.32 | 4 (9:min) | resolución familiar resolución UHSM | 3.51 → 0.72 → 0.03 |
| MusicLab_Axis | Ionian | 1.95 | 2.33 | 3 (9:min) | familiar resolución UHSM resolución | 3.07 → 0.76 → 0.03 |
| Prog_Min_iiø7V7_8c | Aeolian | 6.1 | 1.49 | 4 (2:hdim7) | UHSM remate familiar remate UMSM | 6.0 → 3.87 → 1.49 |
| Prog_Modal_Dorico_Vamp | Dorian | 4.64 | 1.12 | 5 (5:7) | UHSM familiar familiar remate remate | 4.75 → 1.55 → 0.91 |
| Prog_Maj_Sentence_T2_8c | Ionian | 2.89 | 2.58 | 5 (2:min7) | UHSM UHSM resolución UMSL remate UHSM | 3.25 → 0.93 → 0.25 |
| Georgia_A_16c | Ionian | 4.75 | 1.53 | 11 (4:7) | ULSM desconcierto familiar remate remate desconcierto familiar familiar familiar familiar remate desconcierto UMSL ULSM | 3.39 → 1.66 → 0.68 |
| MusicLab_BluesMenor12 | Aeolian | 6.93 | 2.2 | 4 (7:7) | desconcierto UHSM UHSM remate | 6.05 → 3.79 → 0.84 |
| Georgia_A_Final_24c | Ionian | 5.33 | 1.68 | 10 (10:7) | resolución remate familiar remate desconcierto familiar familiar familiar familiar remate desconcierto UMSH familiar ULSM desconcierto desconcierto familiar remate | 4.18 → 2.0 → 1.08 |
| Prog_Modal_Mixo_SweetHome | Mixolydian | 6.85 | 1.91 | 4 (7:min7) | UHSM UMSL ULSM remate remate UMSH | 5.79 → 2.33 → 0.17 |
| Prog_Min_Andaluza | Aeolian | 4.64 | 2.24 | 4 (7:7) | familiar UHSM resolución desconcierto | 5.29 → 0.93 → 0.03 |
| Prog_Maj_Creep_IVpiv | Ionian | 5.08 | 2.39 | 4 (5:min) | UMSL desconcierto ULSM UMSH | 4.69 → 0.94 → 0.03 |
| Prog_Modal_Frigio_Descenso | Phrygian | 8.18 | 2.37 | 2 (1:maj) | ULSM remate desconcierto desconcierto desconcierto | 5.82 → 4.56 → 1.85 |
| Prog_Modal_Skel_TonicaSeptimo | Ionian | 8.02 | 1.79 | 2 (11:dim) | familiar remate ULSM desconcierto remate | 5.71 → 1.9 → 0.4 |
| Prog_Min_Napolitana_bII | Aeolian | 6.07 | 2.58 | 2 (1:maj) | UMSH desconcierto resolución resolución remate | 4.67 → 2.06 → 0.61 |
| Prog_Min_bVI_iv_V_8c | Aeolian | 7.93 | 2.25 | 3 (5:min) | resolución remate UMSH desconcierto | 6.68 → 3.08 → 0.05 |
| Prog_Modal_Skel_TonicaCuartoSegundo | Aeolian | 7.62 | 2.29 | 4 (2:hdim7) | remate desconcierto familiar desconcierto | 5.36 → 2.9 → 0.09 |
| Georgia_Bridge_16c | Ionian | 8.71 | 2.44 | 12 (11:7) | desconcierto desconcierto desconcierto UMSH UMSL remate desconcierto UMSH desconcierto UMSH desconcierto desconcierto UHSM UMSH desconcierto remate | 5.95 → 1.79 → 0.31 |
| Prog_Modal_Lidio_Flotante | Lydian | 11.48 | 3.64 | 3 (11:min7) | desconcierto desconcierto desconcierto desconcierto | 7.41 → 2.66 → 0.08 |

(`S`, `U` in bits; zones on loop 2, so the seam chord has its real predecessor; `UxSy` = between the 40th and 60th percentiles; the full per-chord data is in the CSV snapshot.)

## Findings

1. **The ranking makes musical sense.** Pop loops at the bottom (Blues soul i7–iv7, I–IV–V, Período, 50s, Axis, Ragtime with
   SECDOM: 0.1–2 bits); borrowed-chord moves in the middle (Nubarrón ♭VI, Puerta trasera ♭VII, Eólico: 1.4–2.5);
   modal and chromatic ones at the top (Napolitana ♭II, Frigio, Georgia bridge, Lidio flotante: 6–11.5).
2. **Two surprises, two design levers.** Song surprise collapses with repetition: diatonic loops drop from ~2–3 bits
   (loop 1) to ~0.5 (loop 2) and ~0 (loop 4). Modal and chromatic loops keep part of it (Frigio 5.8 → 4.6 → 1.9;
   ii°7–V7 6.0 → 3.9 → 1.5). In ALWTTT songs are loops, so after the first pass **what a card transmits comes from
   style surprise and from variation**, not from novelty.
3. **The peaks locate the "remate".** The tool finds the chord where a progression breaks a clear expectation:
   ♭VI in Eólico giro (step 2), ♭VII in Puerta trasera (step 4), IV7 in the Dorian vamp (steps 4–5),
   ii°7 in the minor ii–V (step 4). Those are the moments the saddle says listeners enjoy most.
4. **The library covers "familiar" and "resolution" well, "remate" thinly.** Few progressions have a clean
   low-uncertainty → high-surprise moment; the high-surprise ones mostly sit in "desconcierto". If a card wants to
   transmit "expectation broken", the palette needs more of those (deceptive cadences, a single borrowed chord in a
   diatonic loop).
5. **Mode bias, made visible.** The Andalusian cadence scores 4.6 bits and ends in "desconcierto" at V7: strange for
   US pop, home for a listener in Sevilla. Surprise is relative to a culture. A second corpus (flamenco, Latin
   American, metal) would change the map — and the game could even make it a mechanic (audiences from different scenes).
6. **Inventory hygiene:** the 50s progression exists three times (`Prog_Maj_Cincuentas_8c`, a Songs asset, Music Lab),
   which lowers its own surprise in the library layer a little; tests and smokes are mixed with content.

## Limitations

Not IDyOM (see the tool README); harmonic rhythm ignored; multi-mode skeletons analysed in one home mode only
(their surprise changes per mode); re-quality is an approximation of the runtime; Cheung's coefficients come from
z-scores over their stimuli, here over the corpus, so the "Cheung index" ranks but its units are not theirs.

## Next steps (after the demo; nothing scheduled)

1. **Ears first:** a blind listening test with Claudio (and the band): 8–10 progressions from the extremes and the
   middle of the table, ranked for "pleasant", "surprising", "tense". If ears and model disagree, the model loses.
2. Vocabulary of what a card transmits (familiar · remate · resolución · desconcierto · anticipación) — Claudio's call.
3. Bake the profile into `ChordProgressionData` at import (authoring metadata; normalize → preview → apply/save).
4. Weight `PaletteSelector` by distance to the card's target (CE-F1 filter seam). Determinism unchanged.
5. ALWTTT: a fifth audience taste axis that reads harmony (familiar-lovers vs remate-lovers).
