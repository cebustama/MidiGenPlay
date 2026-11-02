# Research note: uncertainty × surprise jointly predict musical pleasure (Cheung et al. 2019)

**Date:** 2026-11-02 · **Class:** research (exploratory; does not define implemented behavior).
**Origin:** follow-up to `2026-11-02_Daikoku_Tanaka_Creativity_Body_Maps.md`, requested by Claudio with a design goal:
**control over what each generated music pattern transmits** (MidiGenPlay → ALWTTT composition cards).
Read from the full article (PDF printed from cell.com, pp. 1–24; pp. 25–39 are the reference list).
**Not touched:** SSoTs, `ssot_manifest.yaml`, `package.json`, changelog.

## Source

Cheung, V. K. M., Harrison, P. M. C., Meyer, L., Pearce, M. T., Haynes, J.-D. & Koelsch, S. (2019).
*Uncertainty and surprise jointly predict musical pleasure and amygdala, hippocampus, and auditory cortex activity.*
Current Biology 29(23), 4084–4092.e4. https://doi.org/10.1016/j.cub.2019.09.067
IDyOM code: https://code.soundsoftware.ac.uk/projects/idyom-project · Corpus: McGill Billboard (DDMAL).

## Method (verified)

- **Model:** IDyOM (Pearce), whose core is **PPM**, a variable-order Markov model that blends n-gram predictions of
  several orders. Two models combined by an entropy-weighted geometric mean ("BOTH"):
  - **long-term model**: trained on the corpus (the listener's lifetime exposure; here 745 Billboard Hot 100 songs,
    1958–1991, ~80,000 chords; 10-fold cross-validation);
  - **short-term model**: trained incrementally on the current song (what the listener learns while listening).
  - Single viewpoint: the alphabet is the chord symbol including **scale degree, chord type and inversion**.
- **Per chord:** surprise `I(e_i) = −log2 P(e_i | context)`; uncertainty `H(e_i) = −Σ_e P(e | context) log2 P(e | context)`,
  i.e. the expected surprise before the chord sounds. In the stimuli the two were uncorrelated (r = −0.02).
- **Stimuli:** 30 real progressions (30–38 chords, 1,039 chords), transposed to C, melody and original rhythm removed,
  2.4 s per chord, jazz guitar + acoustic guitar + marimba, plus one of three neutral drum loops. Each progression starts
  on the tonic and ends on a perfect or plagal cadence, and contains chords from all four quadrants
  (high/low surprise × high/low uncertainty, top/bottom 40 %).
- **Exp. 1 (behaviour):** 39 adults (Leipzig), continuous pleasantness slider, chord by chord. Linear mixed model with
  AR(1) for autocorrelation and **acoustic covariates** (sensory dissonance, spectral centroid, spectral complexity).
- **Exp. 2 (fMRI):** 40 other adults, same stimuli, "attend to how each chord fits".

## Results (verified)

| Predictor of chord pleasantness (standardized β) | β | p |
| --- | --- | --- |
| Uncertainty | −0.143 | 2.3 × 10⁻¹⁰ |
| Surprise | −0.327 | 6.6 × 10⁻⁸ |
| Uncertainty × surprise | −0.124 | 0.00025 |
| Sensory dissonance (control) | −0.251 | 1.4 × 10⁻⁵ |

Marginal R² = 0.476 (includes the acoustic covariates and the excerpt-level ratings).

**Shape:** a **saddle**, not a single inverted U (Fig. 2B–C).
- **Low uncertainty + high surprise → most pleasant**: a clear expectation, then broken (the "deceptive" move).
- **High uncertainty + low surprise → pleasant**: lost, then given something that makes sense (resolution).
- **High uncertainty + high surprise → least pleasant**: lost, and surprised again (chaos).
- Low + low is neutral.
- On average surprise lowers pleasure; *where* it falls depends on the uncertainty before it. At mean uncertainty,
  surprise weighs 30 % more than dissonance; at +1.5 SD uncertainty, twice as much.

**Brain:** the interaction appears in the amygdala/hippocampus and auditory cortex. The nucleus accumbens (reward)
tracks **uncertainty only**: more uncertainty, more activity ("wanting" to know what comes next), not the surprise.

## Critique (agent)

- **Much stronger than Daikoku & Tanaka 2026:** real songs, continuous ratings, acoustic controls, a published model,
  fMRI in an independent sample. This is the paper to build on.
- Ratings were **averaged across subjects** per chord; subject random effects were dropped (residuals became
  heteroscedastic). The result describes the *average listener*, not individual taste.
- Small samples (39 + 40), German students; style limited to US pop 1958–1991. The authors say surprise is
  **relative to the corpus**: a chord that is surprising in pop may be normal in jazz.
- Chords only: no melody, no rhythm variation, no timbre. In a real song those dimensions also carry expectation.

## 💡 What this gives MidiGenPlay (agent, not decided)

1. **Two numbers per chord, computable offline:** with a transition table (n-gram/PPM) trained on a corpus — the
   package's own progression library, Music Lab's index, or the Billboard corpus — every authored progression gets a
   **curve** of surprise and uncertainty per step. No runtime model needed: it can be metadata baked at authoring time
   (fits normalize → preview → apply/save and determinism).
2. **"What it transmits" as a target in the U × S plane,** not a mood label:
   - *Expectation broken* (low U → high S): the "wow" moment. Pleasant.
   - *Resolution* (high U → low S): relief, home. Pleasant.
   - *Familiar* (low U, low S): calm, beautiful (consistent with Daikoku & Tanaka 2026: predictable = beauty/valence).
   - *Lost* (high U, high S): tension, unease. Useful for villains or chaos, unpleasant by design.
3. **Shape over time matters more than averages:** build U up, then deliver a high-S chord at the cadence — that is
   a designable dramaturgy (tension → payoff). The 2.4 s per chord and cadence constraint in the stimuli match
   what MidiGenPlay already generates (isochronous chords).
4. **Accumbens tracks uncertainty:** sustained uncertainty builds "wanting" (anticipation), which could map to a
   gameplay meter of anticipation distinct from immediate pleasure.
5. **Short-term model = repetition:** repeating a progression lowers its surprise; the second time a surprising turn
   is less surprising. A song that repeats a loop four times "wears out" its surprise — a reason for variation.

## Related (cited in the article, verified as references)

- Pearce, M. T. (2018). Statistical learning and probabilistic prediction in music cognition: mechanisms of stylistic
  enculturation. *Ann. N. Y. Acad. Sci.* — the IDyOM review.
- Gold, B. P., Mas-Herrero, E., Zeighami, Y. et al. (2019). Musical reward prediction errors engage the nucleus
  accumbens and motivate learning. *PNAS* 116, 3310–3315.
- Koelsch, S., Vuust, P. & Friston, K. (2019). Predictive processes and the peculiar case of music. *Trends Cogn. Sci.* 23, 63–77.
- Salimpoor, V. N. et al. (2011). Anatomically distinct dopamine release during anticipation and experience of peak
  emotion to music. *Nat. Neurosci.* 14, 257–262.
- Huron, D. (2006). *Sweet Anticipation.* MIT Press · Meyer, L. B. (1956). *Emotion and Meaning in Music.*
- Moss, F. C. et al. (2019). Statistical characteristics of tonal harmony: a corpus study of Beethoven's string quartets. *PLoS ONE*.

**Status:** seed. Design proposal pending a read of the current progression system.
