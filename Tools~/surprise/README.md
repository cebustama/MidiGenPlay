# Tools~/surprise — chord surprise and uncertainty

Offline research tool (Python 3.10+, standard library only). Unity ignores `~` folders: no `.meta`, not part of the package build.

It scores every chord of every `ChordProgressionData` asset with two numbers, after Cheung et al. 2019:

- **surprise** = information content, `−log2 P(chord | previous chords)`;
- **uncertainty** = entropy of the predictive distribution *before* the chord.

…in two flavours:

| Flavour | Model | Meaning |
| --- | --- | --- |
| **style** (`S_style`, `U_style`) | long-term model only: Billboard + own library | what a pop listener expects; persists across repetitions |
| **song** (`S_song`) | long-term + short-term model of the piece (IDyOM "BOTH") | what this listener expects after hearing the loop; repetition wears it out |

## Run

```bash
# 1) corpus (McGill Billboard 2.0, CC0), once, into the ignored cache
mkdir -p ".cache/dl" && cd ".cache/dl"
curl -sL -o salami.tar.gz "https://www.dropbox.com/s/2lvny9ves8kns4o/billboard-2.0-salami_chords.tar.gz?dl=1"
md5sum salami.tar.gz   # 6954a6fad962a111e69c9c80cb87d3a5
tar xzf salami.tar.gz && cd ../..

# 2) analysis (~20 s)
python -I chord_surprise.py --corpus .cache/dl/McGill-Billboard \
  --assets ../../../../ALWTTT25/Assets/Resources/ScriptableObjects --assets ../../Samples \
  --extra extra_progressions.txt --out out
```

Options: `--order` (PPM order bound, default 3), `--loops` (default 4), `--layer-weight` (own library in the long-term model, default 1; 0 = Billboard only), `--folds` (cross-validation for the corpus distribution, default 10).

Outputs in `out/` (ignored): `progressions.csv` (one row per progression), `chords.csv` (one row per chord per loop), `meta.json` (corpus size, thresholds).

## How it reads a progression

- Alphabet: (root in semitones from the tonic, quality family). Extensions above the seventh fold into the seventh (Dominant9 → 7); inversions dropped; consecutive repeats collapsed (harmonic rhythm is ignored).
- Mode: the single allowed tonality; else a name hint (`_Min_`, `Dorico`, `Frigio`, `Lidio`, `Mixo`, `Eolico`, `_Maj_`); else a leading `i` → Aeolian, otherwise Ionian.
- `qualityRenderPolicy` 1/2: diatonic events (accidental 0) are re-qualified for that mode, approximating RUNTIME-REQUALITY; the Functional policy raises a minor v to V.
- SECDOM (`hasAppliedTarget`): a dominant seventh a fifth above the target.
- Loops: a progression is repeated `--loops` times; if it starts and ends on the same chord, the cyclic unit drops the last one.
- Zones (style, loop 2): per chord, uncertainty and surprise against the corpus 40th/60th percentiles: **familiar** (low U, low S), **remate** (low U, high S), **resolución** (high U, low S), **desconcierto** (high U, high S); `UxSy` = in between.

## It is not IDyOM

PPM with escape C, interpolated, order bound 3, no update exclusion, no viewpoints, start symbol. Values are comparable **inside this tool**, not with the papers' absolute bits. The corpus is mostly major-key US pop (1958–1991): minor and modal progressions read as more surprising than they would to a listener of flamenco, metal or Andean music.

Background: `Documentation~/research/2026-11-02_Cheung_2019_Uncertainty_Surprise_Pleasure.md` and `…_Chord_Surprise_Measurement.md`.
