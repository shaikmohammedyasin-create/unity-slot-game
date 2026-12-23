using UnityEngine;

namespace SlotGame.Logic
{
    /// <summary>
    /// Tracks creative bonus features: Free Spins balance, winning streak,
    /// and Auto-Spin queue count. Kept independent from UI and Reel animation.
    /// </summary>
    public sealed class BonusManager
    {
        public int FreeSpinsRemaining { get; private set; }
        public int AutoSpinsRemaining { get; private set; }
        public int CurrentWinStreak { get; private set; }
        public int BestSingleWin { get; private set; }

        public bool IsUsingFreeSpin => FreeSpinsRemaining > 0;
        public bool IsAutoSpinActive => AutoSpinsRemaining > 0;

        /// <summary>
        /// Attempts to consume 1 free spin. Returns true if a free spin was used
        /// (meaning the player should NOT be charged their bet for this spin).
        /// </summary>
        public bool TryConsumeFreeSpin()
        {
            if (FreeSpinsRemaining <= 0)
            {
                return false;
            }

            FreeSpinsRemaining--;
            return true;
        }

        public void AddFreeSpins(int count)
        {
            if (count > 0)
            {
                FreeSpinsRemaining += count;
            }
        }

        public void StartAutoSpin(int count)
        {
            AutoSpinsRemaining = Mathf.Max(0, count);
        }

        public void CancelAutoSpin()
        {
            AutoSpinsRemaining = 0;
        }

        public bool TryConsumeAutoSpin()
        {
            if (AutoSpinsRemaining <= 0)
            {
                return false;
            }

            AutoSpinsRemaining--;
            return true;
        }

        public void RecordSpinResult(int payoutAmount)
        {
            if (payoutAmount > 0)
            {
                CurrentWinStreak++;
                if (payoutAmount > BestSingleWin)
                {
                    BestSingleWin = payoutAmount;
                }
            }
            else
            {
                CurrentWinStreak = 0;
            }
        }

        public void ResetAll()
        {
            FreeSpinsRemaining = 0;
            AutoSpinsRemaining = 0;
            CurrentWinStreak = 0;
            BestSingleWin = 0;
        }
    }
}
