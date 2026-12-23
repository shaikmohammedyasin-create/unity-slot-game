using UnityEngine;

namespace SlotGame.Data
{
    /// <summary>
    /// Identifies the unique type of each slot machine symbol.
    /// Used by RNGService, PayoutEvaluator, and BonusManager without fragile string comparisons.
    /// </summary>
    public enum SymbolType
    {
        Lucky7 = 0,
        Bar = 1,
        Bell = 2,
        Cherry = 3
    }

    /// <summary>
    /// ScriptableObject defining the visual sprite, probability weight, and payout rules
    /// for a single slot symbol. Storing rules in assets keeps game balance designer-friendly
    /// and strictly decoupled from reel/animation scripts.
    /// </summary>
    [CreateAssetMenu(fileName = "NewSymbolData", menuName = "Slot Game/Symbol Data", order = 1)]
    public class SymbolData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private SymbolType symbolType;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite sprite;
        [SerializeField] private Color highlightColor = Color.yellow;

        [Header("RNG Probability")]
        [Tooltip("Relative selection weight. Higher values appear more frequently on the reels.")]
        [Min(1)]
        [SerializeField] private int weight = 10;

        [Header("Payout Multipliers (x Bet)")]
        [Tooltip("Payout multiplier when all 3 reels land on this symbol.")]
        [Min(0)]
        [SerializeField] private int threeOfAKindMultiplier = 4;

        [Tooltip("Optional payout multiplier when the first 2 reels (left-to-right) match this symbol.")]
        [Min(0)]
        [SerializeField] private int leftTwoMultiplier = 0;

        [Header("Bonus Configuration")]
        [Tooltip("Number of free spins awarded when all 3 reels land on this symbol.")]
        [Min(0)]
        [SerializeField] private int freeSpinsOnThreeOfAKind = 0;

        [Tooltip("Marks this symbol as the top-tier jackpot symbol for celebratory VFX/SFX.")]
        [SerializeField] private bool isJackpotSymbol = false;

        [Tooltip("When enabled, this symbol substitutes for any regular symbol on the payline.")]
        [SerializeField] private bool isWild = false;

        public SymbolType SymbolType => symbolType;
        public string DisplayName => string.IsNullOrWhiteSpace(displayName) ? symbolType.ToString() : displayName;
        public Sprite Sprite => sprite;
        public Color HighlightColor => highlightColor;
        public int Weight => Mathf.Max(1, weight);
        public int ThreeOfAKindMultiplier => threeOfAKindMultiplier;
        public int LeftTwoMultiplier => leftTwoMultiplier;
        public int FreeSpinsOnThreeOfAKind => freeSpinsOnThreeOfAKind;
        public bool IsJackpotSymbol => isJackpotSymbol;
        public bool IsWild => isWild;

#if UNITY_EDITOR
        /// <summary>
        /// Helper used by SlotGameSetupWizard to populate asset fields cleanly in the Editor.
        /// </summary>
        public void Configure(
            SymbolType type,
            string name,
            Sprite icon,
            Color tint,
            int dropWeight,
            int threeMatchMult,
            int twoMatchMult,
            int freeSpins,
            bool jackpot)
        {
            symbolType = type;
            displayName = name;
            sprite = icon;
            highlightColor = tint;
            weight = dropWeight;
            threeOfAKindMultiplier = threeMatchMult;
            leftTwoMultiplier = twoMatchMult;
            freeSpinsOnThreeOfAKind = freeSpins;
            isJackpotSymbol = jackpot;
        }
#endif
    }
}
