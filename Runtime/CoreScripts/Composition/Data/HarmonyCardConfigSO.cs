using UnityEngine;

namespace MidiGenPlay.Composition
{
    [CreateAssetMenu(menuName = "ALWTTT/Cards/HarmonyCardConfig")]
    public class HarmonyCardConfigSO : TrackStyleBundleSO
    {
        public HarmonicLeadingConfig leadingOverride;
        public HarmonyStrategyId strategyIdOverride;

        [Header("The voice's rule (MGP-BASS-RULE-2)")]
        [Tooltip("When the part's melody sings by a rule (Figure.Rule), in 4/4: this voice sings the same " +
                 "line a little later, a canon, instead of harmonizing it. Off, or no such melody: nothing changes.")]
        public bool ruleCanon = false;
        [Tooltip("Canon only: how long after the voice it comes in. A bass in canon enters as far again after it.")]
        public RuleEntry ruleEntry = RuleEntry.OneBar;
    }
}
