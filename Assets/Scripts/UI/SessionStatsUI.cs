using System.Collections.Generic;
using System.Text;
using SlotGame.Core;
using SlotGame.Logic;
using TMPro;
using UnityEngine;

namespace SlotGame.UI
{
    /// <summary>
    /// Displays live session analytics (Total Spins, Win Rate, Live Session RTP %,
    /// Win Streak) plus a rolling history of the most recent 6 spins.
    /// </summary>
    public class SessionStatsUI : MonoBehaviour
    {
        private const int MaxHistoryEntries = 6;

        [SerializeField] private GameManager gameManager;
        [SerializeField] private TextMeshProUGUI liveStatsText;
        [SerializeField] private TextMeshProUGUI historyLogText;

        private readonly Queue<string> _history = new Queue<string>();
        private int _sessionWagered;
        private int _sessionWon;
        private int _sessionSpins;
        private int _sessionWins;

        private void OnEnable() => GameEvents.OnSpinResolved += HandleSpinResolved;
        private void OnDisable() => GameEvents.OnSpinResolved -= HandleSpinResolved;

        private void HandleSpinResolved(SpinResult result)
        {
            _sessionSpins++;
            int bet = gameManager != null ? gameManager.CurrentBet : 25;
            _sessionWagered += bet;
            _sessionWon += result.PayoutAmount;
            if (result.PayoutAmount > 0) _sessionWins++;

            string tag = result.PayoutAmount > 0 ? $"+{result.PayoutAmount:N0}" : "0";
            string entry = $"#{_sessionSpins}: {result.Symbols[0].DisplayName} | {result.Symbols[1].DisplayName} | {result.Symbols[2].DisplayName} -> {tag}";
            _history.Enqueue(entry);
            while (_history.Count > MaxHistoryEntries) _history.Dequeue();

            RefreshUI();
        }

        private void RefreshUI()
        {
            if (liveStatsText != null)
            {
                float rtp = _sessionWagered > 0 ? (_sessionWon / (float)_sessionWagered) * 100f : 0f;
                float hitRate = _sessionSpins > 0 ? (_sessionWins / (float)_sessionSpins) * 100f : 0f;
                liveStatsText.text = $"Spins: {_sessionSpins}  •  Hit Rate: {hitRate:0.0}%  •  Session RTP: {rtp:0.0}%";
            }

            if (historyLogText != null)
            {
                var sb = new StringBuilder();
                foreach (string line in _history) sb.AppendLine(line);
                historyLogText.text = sb.ToString();
            }
        }
    }
}
