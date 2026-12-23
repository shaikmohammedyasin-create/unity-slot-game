using System.Collections;
using SlotGame.Data;
using SlotGame.Logic;
using SlotGame.Reels;
using UnityEngine;

namespace SlotGame.Core
{
    public enum GameState
    {
        Idle = 0,
        Spinning = 1,
        Evaluating = 2
    }

    /// <summary>
    /// Top-level orchestrator owning the slot machine state machine, bankroll,
    /// bet selection, RNG invocation, payout evaluation, and bonus state.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Configuration & Subsystems")]
        [SerializeField] private SlotConfig config;
        [SerializeField] private SlotMachineController slotMachine;
        [SerializeField] private AudioManager audioManager;

        [Header("Runtime Controls")]
        [SerializeField] private bool turboMode = false;

        private IRNGService _rngService;
        private PayoutEvaluator _payoutEvaluator;
        private BonusManager _bonusManager;

        private GameState _state = GameState.Idle;
        private int _balance;
        private int _betIndex;
        private int _totalSpins;
        private int _totalWins;
        private int _totalWagered;
        private int _totalWon;
        private SpinResult _pendingResult;
        private Coroutine _autoSpinRoutine;

        public GameState CurrentState => _state;
        public int Balance => _balance;
        public int CurrentBet => config.BetSteps[_betIndex];
        public int TotalSpins => _totalSpins;
        public int TotalWins => _totalWins;
        public int FreeSpinsRemaining => _bonusManager != null ? _bonusManager.FreeSpinsRemaining : 0;
        public int WinStreak => _bonusManager != null ? _bonusManager.CurrentWinStreak : 0;
        public int BestSingleWin => _bonusManager != null ? _bonusManager.BestSingleWin : 0;
        public bool TurboMode => turboMode;
        public bool IsAutoSpinActive => _bonusManager != null && _bonusManager.IsAutoSpinActive;

        private void Awake()
        {
            _rngService = new RNGService();
            _payoutEvaluator = new PayoutEvaluator();
            _bonusManager = new BonusManager();
        }

        private void Start()
        {
            if (config == null || slotMachine == null)
            {
                Debug.LogError("[GameManager] Missing SlotConfig or SlotMachineController reference.");
                return;
            }

            _balance = config.StartingBalance;
            _betIndex = config.DefaultBetIndex;
            slotMachine.Initialize(config);
            PublishFullSnapshot("Pull the lever or press SPIN!");
        }

        public void RequestSpin()
        {
            if (_state != GameState.Idle) return;

            bool isFreeSpin = _bonusManager.TryConsumeFreeSpin();
            int wager = isFreeSpin ? 0 : CurrentBet;

            if (!isFreeSpin && _balance < wager)
            {
                _bonusManager.CancelAutoSpin();
                GameEvents.RaiseAutoSpinCountChanged(0);
                GameEvents.RaiseStatusMessage("Insufficient balance! Lower bet or reset.");
                return;
            }

            _state = GameState.Spinning;
            _balance -= wager;
            _totalSpins++;
            _totalWagered += wager;

            slotMachine.ClearHighlights();
            GameEvents.RaiseBalanceChanged(_balance);
            GameEvents.RaiseFreeSpinsChanged(_bonusManager.FreeSpinsRemaining);
            GameEvents.RaiseSpinStateChanged(true);
            GameEvents.RaiseStatusMessage(isFreeSpin ? "FREE SPIN in progress..." : "Spinning...");

            // Outcome-first RNG: roll results BEFORE animation begins so visuals always match math.
            SymbolData[] rolled = _rngService.RollReels(config.Symbols, slotMachine.ReelCount);
            _pendingResult = _payoutEvaluator.Evaluate(rolled, CurrentBet);

            if (audioManager != null) audioManager.PlayLeverPull();

            slotMachine.SpinToOutcomes(
                rolled,
                turboMode,
                onTick: () => { if (audioManager != null) audioManager.PlayReelTick(); },
                onEachReelStop: () => { if (audioManager != null) audioManager.PlayReelStop(); },
                onAllStopped: HandleAllReelsStopped);
        }

        private void HandleAllReelsStopped()
        {
            _state = GameState.Evaluating;

            if (_pendingResult.PayoutAmount > 0)
            {
                _balance += _pendingResult.PayoutAmount;
                _totalWon += _pendingResult.PayoutAmount;
                _totalWins++;
            }

            if (_pendingResult.FreeSpinsAwarded > 0)
            {
                _bonusManager.AddFreeSpins(_pendingResult.FreeSpinsAwarded);
            }

            _bonusManager.RecordSpinResult(_pendingResult.PayoutAmount);

            if (_pendingResult.IsWin)
            {
                slotMachine.HighlightWinningReels(_pendingResult.WinningReelMask);
                if (audioManager != null)
                {
                    if (_pendingResult.Tier == WinTier.Jackpot || _pendingResult.Tier == WinTier.BonusTrigger)
                        audioManager.PlayJackpot();
                    else
                        audioManager.PlayWinChime();
                }
            }

            GameEvents.RaiseBalanceChanged(_balance);
            GameEvents.RaiseFreeSpinsChanged(_bonusManager.FreeSpinsRemaining);
            GameEvents.RaiseSpinResolved(_pendingResult);
            GameEvents.RaiseStatusMessage(_pendingResult.Description);

            _state = GameState.Idle;
            GameEvents.RaiseSpinStateChanged(false);

            // Schedule next spin automatically if Auto-Spin or Free Spins queue is active.
            if (_bonusManager.IsAutoSpinActive)
            {
                if (_bonusManager.TryConsumeAutoSpin())
                {
                    GameEvents.RaiseAutoSpinCountChanged(_bonusManager.AutoSpinsRemaining);
                    StartAutoSpinDelay(turboMode ? 0.35f : 0.75f);
                }
                else
                {
                    GameEvents.RaiseAutoSpinCountChanged(0);
                }
            }
        }

        private void StartAutoSpinDelay(float delay)
        {
            if (_autoSpinRoutine != null) StopCoroutine(_autoSpinRoutine);
            _autoSpinRoutine = StartCoroutine(AutoSpinDelayRoutine(delay));
        }

        private IEnumerator AutoSpinDelayRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            _autoSpinRoutine = null;
            if (_state == GameState.Idle)
            {
                RequestSpin();
            }
        }

        public void IncreaseBet()
        {
            if (_state != GameState.Idle) return;
            if (_betIndex < config.BetSteps.Length - 1)
            {
                _betIndex++;
                GameEvents.RaiseBetChanged(CurrentBet);
            }
        }

        public void DecreaseBet()
        {
            if (_state != GameState.Idle) return;
            if (_betIndex > 0)
            {
                _betIndex--;
                GameEvents.RaiseBetChanged(CurrentBet);
            }
        }

        public void ToggleAutoSpin(int spins = 5)
        {
            if (_bonusManager.IsAutoSpinActive)
            {
                _bonusManager.CancelAutoSpin();
                if (_autoSpinRoutine != null) StopCoroutine(_autoSpinRoutine);
                GameEvents.RaiseAutoSpinCountChanged(0);
            }
            else
            {
                _bonusManager.StartAutoSpin(spins);
                GameEvents.RaiseAutoSpinCountChanged(_bonusManager.AutoSpinsRemaining);
                if (_state == GameState.Idle) RequestSpin();
            }
        }

        public void ToggleTurbo()
        {
            turboMode = !turboMode;
        }

        public void ResetBalance()
        {
            if (_state != GameState.Idle) return;
            _bonusManager.ResetAll();
            _balance = config.StartingBalance;
            _betIndex = config.DefaultBetIndex;
            _totalSpins = 0;
            _totalWins = 0;
            _totalWagered = 0;
            _totalWon = 0;
            slotMachine.ClearHighlights();
            PublishFullSnapshot("Balance reset! Good luck!");
        }

        public void ToggleMute()
        {
            if (audioManager != null) audioManager.ToggleMute();
        }

        private void PublishFullSnapshot(string status)
        {
            GameEvents.RaiseBalanceChanged(_balance);
            GameEvents.RaiseBetChanged(CurrentBet);
            GameEvents.RaiseFreeSpinsChanged(_bonusManager.FreeSpinsRemaining);
            GameEvents.RaiseAutoSpinCountChanged(_bonusManager.AutoSpinsRemaining);
            GameEvents.RaiseSpinStateChanged(false);
            GameEvents.RaiseStatusMessage(status);
        }
    }
}
