using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Data
{
    /// <summary>
    /// Central configuration asset holding the symbol catalog, betting limits,
    /// starting bankroll, and reel animation timing constants.
    /// </summary>
    [CreateAssetMenu(fileName = "SlotConfig", menuName = "Slot Game/Slot Config", order = 2)]
    public class SlotConfig : ScriptableObject
    {
        [Header("Symbols")]
        [SerializeField] private List<SymbolData> symbols = new List<SymbolData>();

        [Header("Bankroll & Betting")]
        [SerializeField] private int startingBalance = 1000;
        [SerializeField] private int[] betSteps = new[] { 10, 25, 50, 100, 250 };
        [SerializeField] private int defaultBetIndex = 1; // 25 credits

        [Header("Reel Animation Feel")]
        [Tooltip("Base duration (seconds) before Reel 1 begins its stop sequence.")]
        [SerializeField] private float baseSpinDuration = 0.85f;
        [Tooltip("Extra delay (seconds) added for each subsequent reel for a staggered stop.")]
        [SerializeField] private float staggerDelayPerReel = 0.42f;
        [Tooltip("Peak downward scroll speed in pixels/UI-units per second.")]
        [SerializeField] private float maxSpinSpeed = 1450f;
        [Tooltip("Vertical spacing between neighboring symbols on a reel strip.")]
        [SerializeField] private float symbolSpacing = 110f;
        [Tooltip("Duration of the subtle overshoot bounce when a reel locks in.")]
        [SerializeField] private float settleBounceDuration = 0.16f;
        [Tooltip("Amplitude of the overshoot bounce (UI units).")]
        [SerializeField] private float settleBounceAmount = 14f;

        [Header("Turbo Mode")]
        [Range(0.25f, 1.0f)]
        [SerializeField] private float turboDurationScale = 0.50f;

        public IReadOnlyList<SymbolData> Symbols => symbols;
        public int StartingBalance => startingBalance;
        public int[] BetSteps => (betSteps != null && betSteps.Length > 0) ? betSteps : new[] { 10, 25, 50, 100 };
        public int DefaultBetIndex => Mathf.Clamp(defaultBetIndex, 0, BetSteps.Length - 1);
        public float BaseSpinDuration => baseSpinDuration;
        public float StaggerDelayPerReel => staggerDelayPerReel;
        public float MaxSpinSpeed => maxSpinSpeed;
        public float SymbolSpacing => symbolSpacing;
        public float SettleBounceDuration => settleBounceDuration;
        public float SettleBounceAmount => settleBounceAmount;
        public float TurboDurationScale => turboDurationScale;

#if UNITY_EDITOR
        public void SetSymbols(List<SymbolData> newSymbols)
        {
            symbols = newSymbols;
        }
#endif
    }
}
