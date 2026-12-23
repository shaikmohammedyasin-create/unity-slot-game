using SlotGame.Core;
using SlotGame.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Event-driven HUD controller. Subscribes to GameEvents so it never polls
    /// GameManager inside Update(). Handles control locking while reels are spinning.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private PaytableUI paytableUI;
        [SerializeField] private ConfirmPopupUI resetPopupUI;

        [Header("HUD Text Fields")]
        [SerializeField] private TextMeshProUGUI balanceText;
        [SerializeField] private TextMeshProUGUI betText;
        [SerializeField] private TextMeshProUGUI lastWinText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI freeSpinsText;
        [SerializeField] private TextMeshProUGUI autoSpinButtonLabel;

        [Header("Interactive Controls")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Button leverButton;
        [SerializeField] private Button betUpButton;
        [SerializeField] private Button betDownButton;
        [SerializeField] private Button autoSpinButton;
        [SerializeField] private Button turboButton;
        [SerializeField] private Button muteButton;
        [SerializeField] private Button paytableButton;
        [SerializeField] private Button resetButton;

        private void OnEnable()
        {
            GameEvents.OnBalanceChanged += UpdateBalance;
            GameEvents.OnBetChanged += UpdateBet;
            GameEvents.OnFreeSpinsChanged += UpdateFreeSpins;
            GameEvents.OnAutoSpinCountChanged += UpdateAutoSpinLabel;
            GameEvents.OnSpinStateChanged += UpdateControlsLocked;
            GameEvents.OnSpinResolved += HandleSpinResolved;
            GameEvents.OnStatusMessage += UpdateStatus;
        }

        private void OnDisable()
        {
            GameEvents.OnBalanceChanged -= UpdateBalance;
            GameEvents.OnBetChanged -= UpdateBet;
            GameEvents.OnFreeSpinsChanged -= UpdateFreeSpins;
            GameEvents.OnAutoSpinCountChanged -= UpdateAutoSpinLabel;
            GameEvents.OnSpinStateChanged -= UpdateControlsLocked;
            GameEvents.OnSpinResolved -= HandleSpinResolved;
            GameEvents.OnStatusMessage -= UpdateStatus;
        }

        private void Start()
        {
            if (spinButton != null) spinButton.onClick.AddListener(() => gameManager.RequestSpin());
            if (leverButton != null) leverButton.onClick.AddListener(() => gameManager.RequestSpin());
            if (betUpButton != null) betUpButton.onClick.AddListener(() => gameManager.IncreaseBet());
            if (betDownButton != null) betDownButton.onClick.AddListener(() => gameManager.DecreaseBet());
            if (autoSpinButton != null) autoSpinButton.onClick.AddListener(() => gameManager.ToggleAutoSpin(5));
            if (turboButton != null) turboButton.onClick.AddListener(() => gameManager.ToggleTurbo());
            if (muteButton != null) muteButton.onClick.AddListener(() => gameManager.ToggleMute());
            if (paytableButton != null && paytableUI != null) paytableButton.onClick.AddListener(paytableUI.Show);
            if (resetButton != null && resetPopupUI != null)
            {
                resetButton.onClick.AddListener(() =>
                    resetPopupUI.Show("Reset balance and stats?", () => gameManager.ResetBalance()));
            }
        }

        private void UpdateBalance(int balance)
        {
            if (balanceText != null) balanceText.text = balance.ToString("N0");
        }

        private void UpdateBet(int bet)
        {
            if (betText != null) betText.text = bet.ToString("N0");
        }

        private void UpdateFreeSpins(int freeSpins)
        {
            if (freeSpinsText != null)
            {
                freeSpinsText.gameObject.SetActive(freeSpins > 0);
                freeSpinsText.text = $"FREE SPINS: {freeSpins}";
            }
        }

        private void UpdateAutoSpinLabel(int remaining)
        {
            if (autoSpinButtonLabel != null)
            {
                autoSpinButtonLabel.text = remaining > 0 ? $"STOP ({remaining})" : "AUTO x5";
            }
        }

        private void UpdateControlsLocked(bool isSpinning)
        {
            bool interactable = !isSpinning;
            if (spinButton != null) spinButton.interactable = interactable;
            if (leverButton != null) leverButton.interactable = interactable;
            if (betUpButton != null) betUpButton.interactable = interactable;
            if (betDownButton != null) betDownButton.interactable = interactable;
            if (resetButton != null) resetButton.interactable = interactable;
        }

        private void HandleSpinResolved(SpinResult result)
        {
            if (lastWinText != null)
            {
                lastWinText.text = result.PayoutAmount > 0 ? $"+{result.PayoutAmount:N0}" : "0";
            }
        }

        private void UpdateStatus(string message)
        {
            if (statusText != null) statusText.text = message;
        }
    }
}
