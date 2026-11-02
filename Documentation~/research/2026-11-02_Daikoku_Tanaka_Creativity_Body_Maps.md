# Research note: surprise, uncertainty and the "feeling of creativity" in 4-chord progressions

**Date:** 2026-11-02 · **Class:** research (exploratory; does not define implemented behavior).
**Origin:** capture by Claudio (Instagram post by an aggregator account, then the full article as PDF,
read in full, 24 pages). Logged in `D:\Projects\_comun\capturas\registro.md`.
**Not touched:** SSoTs, `ssot_manifest.yaml`, `package.json`, changelog.

## Source

Daikoku, T. & Tanaka, M. (2026). *Body maps for feeling of creativity in musical chord progression.*
Thinking Skills and Creativity 60, 102103. https://doi.org/10.1016/j.tsc.2025.102103 (open access, CC BY).
Stimuli: https://osf.io/cyqhd/ · Results: https://osf.io/nw572/

## What they did (verified in the PDF)

- **353 Japanese adults**, online (Gorilla), each heard **8 types** of 4-chord progressions
  (92 progressions in total; 500 ms per chord; GM Electric Piano 1).
- Each chord has two numbers from a statistical-learning model trained on the **McGill Billboard corpus**
  (890 US pop songs; transitions P(next | current)):
  - **surprise** = information content, −log P(chord | previous): how unexpected the chord that just sounded is;
  - **uncertainty** = entropy of the next-chord distribution: how many options are open before it sounds.
  - "High"/"low" = top / bottom 20 % of the data.
- Design 2 × (2 × 2): chords 1–3 either predictable (sLuL) or unpredictable (sHuH); the 4th chord in one of
  four combinations. Examples from Fig. 1: `G C G C` (all predictable), `G C G Csus4` (surprise at the end),
  `C Am BbM7 Am7` (uncertainty at the end).
- After each one: clicks on a body silhouette (up to 100) and 1–9 ratings of **feeling creative**
  ("to what extent did this make *you* feel creative"), beauty, valence and arousal; plus the Body Perception
  Questionnaire (interoceptive sensibility).

## What they found, with sizes

| Result | Strength | Reading |
| --- | --- | --- |
| Beauty and valence are highest for fully predictable progressions | strong (Friedman χ² = 70.3 and 108, p < .001) | **the most solid finding** |
| Arousal rises with uncertainty/surprise; peak in sHuH → sLuH | strong (χ² = 154, p < .001) | solid |
| Feeling of creativity differs by progression type; higher with sustained uncertainty | weak (χ² = 20, p = .006; medians ≈ 5 in every condition, Fig. 2) | in a second ANOVA the type effect is **not significant (p = .886)** |
| People who click on the heart rate creativity higher | tiny (d = 0.118, η²p = 0.002) | the same heart effect appears for beauty (d = 0.117), valence and arousal: **not specific to creativity** |
| Heart clicks ↔ creativity only in `predictable → surprising end` (sLuL-sHuL) | rs = 0.134, p = .024 | 2 significant of 16 correlations; fragile |

## Critique (agent)

- The abstract and the title are stronger than the data. The robust result is the **old** one
  (predictable = beautiful and pleasant), already in Daikoku, Tanaka & Yamawaki 2024 (iScience).
- The ANOVA with heart/no-heart treats the 2,824 trials as independent (353 × 8): repeated measures from the
  same people, so the p-values are optimistic.
- Surprise was learned from **US pop**, the listeners are **Japanese**; nobody checked that the model's
  "surprise" is the listener's surprise. The authors admit the single culture and the artificial stimuli.
- Self-report on a silhouette is not a measured heartbeat.

## 💡 Possible use here (agent, not decided)

1. **Two measurable knobs for chord progressions**: compute surprise (IC) and uncertainty (entropy) for each
   step of a progression from a transition table (Billboard, Hooktheory, or MidiGenPlay's own progression
   library). Gives a numeric "predictability curve" per progression — a more defensible mood axis than the
   unverified emotion maps in `Bookmarks_Findings_Emotion_Progressions_Rhythm_2026-10-27.md` §1.
2. **Design rule, with the robust part only**: predictable = beauty/valence; unpredictable = arousal.
   A consumer (ALWTTT) could ask for "calm/beautiful" vs "tense/energising" and the generator would pick
   progressions by their IC/entropy profile, not by a hand-written mood label.
3. Daikoku 2024 (Sci. Rep., improvisation) measures how uncertainty and prediction error evolve over time in
   jazz improvisations — relevant if the melody composer ever gets a "how surprising" parameter.

## Related line of research

From the article's own bibliography (verified as cited there):
- Daikoku, Tanaka & Yamawaki (2024). Bodily maps of uncertainty and surprise in musical chord progression and
  the underlying emotional response. *iScience* 27(4). doi:10.1016/j.isci.2024.109498 — the predecessor.
- Cheung et al. (2019). Uncertainty and surprise jointly predict musical pleasure… *Current Biology* 29(23).
  doi:10.1016/j.cub.2019.09.067 — pleasure peaks at low uncertainty + high surprise, or the reverse.
- Daikoku, Wiggins & Nagai (2021). Statistical properties of musical creativity. *Frontiers in Neuroscience*
  15, 640412. doi:10.3389/fnins.2021.640412.
- Daikoku (2024). Temporal dynamics of uncertainty and prediction error in musical improvisation across
  different periods. *Scientific Reports* 14, 22297.
- Daikoku & Tanaka (2024). Protocol to visualize a bodily map of musical uncertainty and prediction.
  *STAR Protocols* 5(4), 103473 — the reproducible method.
- Nummenmaa et al. (2014). Bodily maps of emotions. *PNAS* 111(2). doi:10.1073/pnas.1321664111.
- Putkinen et al. (2024). Bodily maps of musical sensations across cultures. *PNAS* 121(5), e2308859121.
- Witek et al. (2025). Body maps of the sensation of musical groove. *PNAS Nexus* 4(10). doi:10.1093/pnasnexus/pgaf306.

Outside the article (agent's knowledge, not checked in this session):
- Huron, D. (2006). *Sweet Anticipation: Music and the Psychology of Expectation.* MIT Press.
- Pearce, M. — IDyOM, the reference model of musical expectation (IC and entropy per note).
- Gold et al. (2019). Predictability and uncertainty in the pleasure of music: a reward for learning?
  *Journal of Neuroscience*.

## Links

- ALWTTT: `ALWTTT25/Docs/reference/ideas/2026-11-capturas.md`
- Music Lab: `Music Lab/Composición/2026-11-capturas.md`

**Status:** seed.
