using System;
using SlotGame.Logic;

namespace SlotGame.Core
{
    /// <summary>
    /// Lightweight C# event bus keeping GameManager decoupled from UI panels and AudioManager.
    /// Subscribers register in OnEnable and unregister in OnDisable to prevent leaks.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<int> OnBalanceChanged;
        public static event Action<int> OnBetChanged;
        public static event Action<int> OnFreeSpinsChanged;
        public static event Action<int> OnAutoSpinCountChanged;
        public static event Action<bool> OnSpinStateChanged;
        public static event Action<SpinResult> OnSpinResolved;
        public static event Action<string> OnStatusMessage;

        public static void RaiseBalanceChanged(int balance) => OnBalanceChanged?.Invoke(balance);
        public static void RaiseBetChanged(int bet) => OnBetChanged?.Invoke(bet);
        public static void RaiseFreeSpinsChanged(int freeSpins) => OnFreeSpinsChanged?.Invoke(freeSpins);
        public static void RaiseAutoSpinCountChanged(int remaining) => OnAutoSpinCountChanged?.Invoke(remaining);
        public static void RaiseSpinStateChanged(bool isSpinning) => OnSpinStateChanged?.Invoke(isSpinning);
        public static void RaiseSpinResolved(SpinResult result) => OnSpinResolved?.Invoke(result);
        public static void RaiseStatusMessage(string message) => OnStatusMessage?.Invoke(message);
    }
}
