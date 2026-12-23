using System;
using SlotGame.Data;

namespace SlotGame.Logic
{
    /// <summary>
    /// Classifies the outcome tier of a spin for UI banners, animations, and audio cues.
    /// </summary>
    public enum WinTier
    {
        None = 0,
        SmallPair = 1,
        ThreeOfAKind = 2,
        BonusTrigger = 3,
        Jackpot = 4
    }

    /// <summary>
    /// Immutable value object describing the payout result of a single spin.
    /// </summary>
    public readonly struct SpinResult
    {
        public readonly SymbolData[] Symbols;
        public readonly int PayoutAmount;
        public readonly int Multiplier;
        public readonly int FreeSpinsAwarded;
        public readonly WinTier Tier;
        public readonly bool[] WinningReelMask;
        public readonly string Description;

        public bool IsWin => PayoutAmount > 0 || FreeSpinsAwarded > 0;

        public SpinResult(
            SymbolData[] symbols,
            int payoutAmount,
            int multiplier,
            int freeSpinsAwarded,
            WinTier tier,
            bool[] winningReelMask,
            string description)
        {
            Symbols = symbols;
            PayoutAmount = payoutAmount;
            Multiplier = multiplier;
            FreeSpinsAwarded = freeSpinsAwarded;
            Tier = tier;
            WinningReelMask = winningReelMask;
            Description = description;
        }
    }

    /// <summary>
    /// Pure, stateless payout evaluator.
    /// Primary Rule: Player wins when all reels display the exact same symbol.
    /// Bonus Rule: First 2 reels matching a symbol with LeftTwoMultiplier > 0 (e.g., Cherries)
    /// awards a consolation payout; 3x Golden Bell awards Free Spins.
    /// </summary>
    public sealed class PayoutEvaluator
    {
        public SpinResult Evaluate(SymbolData[] outcomes, int currentBet)
        {
            if (outcomes == null || outcomes.Length == 0)
            {
                throw new ArgumentException("Outcomes array cannot be null or empty.", nameof(outcomes));
            }

            if (currentBet < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(currentBet), "Bet cannot be negative.");
            }

            int reelCount = outcomes.Length;
            bool[] mask = new bool[reelCount];

            // 1. Check primary win condition: ALL reels match (supporting optional Wild substitution).
            SymbolData anchor = null;
            for (int i = 0; i < reelCount; i++)
            {
                if (!outcomes[i].IsWild)
                {
                    anchor = outcomes[i];
                    break;
                }
            }
            // If every reel is Wild, treat the first reel as the winning anchor.
            SymbolData first = anchor != null ? anchor : outcomes[0];
            bool usedWild = false;
            bool allMatch = true;
            for (int i = 0; i < reelCount; i++)
            {
                if (outcomes[i].IsWild)
                {
                    usedWild = anchor != null;
                    continue;
                }
                if (outcomes[i].SymbolType != first.SymbolType)
                {
                    allMatch = false;
                    break;
                }
            }

            if (allMatch)
            {
                for (int i = 0; i < reelCount; i++) mask[i] = true;

                int multiplier = first.ThreeOfAKindMultiplier;
                int payout = currentBet * multiplier;
                int freeSpins = first.FreeSpinsOnThreeOfAKind;

                WinTier tier = first.IsJackpotSymbol
                    ? WinTier.Jackpot
                    : (freeSpins > 0 ? WinTier.BonusTrigger : WinTier.ThreeOfAKind);

                string wildTag = usedWild ? " (WILD!)" : "";
                string label = first.IsJackpotSymbol
                    ? $"JACKPOT! 3x {first.DisplayName} (+{payout})"
                    : (freeSpins > 0
                        ? $"BONUS! 3x {first.DisplayName} (+{payout} & {freeSpins} FREE SPINS!)"
                        : $"WIN! 3x {first.DisplayName}{wildTag} (+{payout})");

                return new SpinResult(outcomes, payout, multiplier, freeSpins, tier, mask, label);
            }

            // 2. Check optional bonus rule: Left-to-right 2-of-a-kind match (e.g., 2x Cherry = 1x bet).
            if (reelCount >= 2 &&
                outcomes[0].SymbolType == outcomes[1].SymbolType &&
                outcomes[0].LeftTwoMultiplier > 0)
            {
                mask[0] = true;
                mask[1] = true;

                int multiplier = outcomes[0].LeftTwoMultiplier;
                int payout = currentBet * multiplier;
                string label = $"PAIR! 2x {outcomes[0].DisplayName} (+{payout})";

                return new SpinResult(outcomes, payout, multiplier, 0, WinTier.SmallPair, mask, label);
            }

            // 3. No winning combination.
            return new SpinResult(outcomes, 0, 0, 0, WinTier.None, mask, "No win — spin again!");
        }
    }
}
