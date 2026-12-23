using System;
using SlotGame.Data;
using UnityEngine;

namespace SlotGame.Reels
{
    /// <summary>
    /// Coordinates all slot reels so they start together and stop in a dramatic
    /// left-to-right staggered sequence. Fires callbacks on individual reel stops
    /// and once all reels finish settling.
    /// </summary>
    public class SlotMachineController : MonoBehaviour
    {
        [SerializeField] private ReelController[] reels;
        [SerializeField] private LeverAnimator leverAnimator;

        private SlotConfig _config;
        private int _reelsRemaining;
        private Action _onAllStopped;
        private Action _onEachReelStop;
        private Action _onTick;

        public int ReelCount => reels != null ? reels.Length : 0;

        public void Initialize(SlotConfig config)
        {
            _config = config;
            if (reels == null) return;

            foreach (ReelController reel in reels)
            {
                if (reel != null)
                {
                    reel.Initialize(config.Symbols, config);
                }
            }
        }

        /// <summary>
        /// Triggers the mechanical lever animation and launches all reels toward their
        /// pre-rolled RNG outcomes with staggered stop durations.
        /// </summary>
        public void SpinToOutcomes(
            SymbolData[] targets,
            bool turboMode,
            Action onTick,
            Action onEachReelStop,
            Action onAllStopped)
        {
            if (reels == null || reels.Length == 0)
            {
                onAllStopped?.Invoke();
                return;
            }

            if (targets == null || targets.Length != reels.Length)
            {
                throw new ArgumentException("Target array length must match the number of reels.");
            }

            _onTick = onTick;
            _onEachReelStop = onEachReelStop;
            _onAllStopped = onAllStopped;
            _reelsRemaining = reels.Length;

            if (leverAnimator != null)
            {
                leverAnimator.PlayPullAnimation();
            }

            float scale = turboMode ? _config.TurboDurationScale : 1f;

            for (int i = 0; i < reels.Length; i++)
            {
                float stopDuration = (_config.BaseSpinDuration + (i * _config.StaggerDelayPerReel)) * scale;
                // Only play tick sound driven by Reel 0 to avoid overlapping audio clutter.
                Action tickHandler = (i == 0) ? _onTick : null;
                reels[i].StartSpin(targets[i], stopDuration, tickHandler, HandleSingleReelStopped);
            }
        }

        private void HandleSingleReelStopped()
        {
            _onEachReelStop?.Invoke();
            _reelsRemaining--;

            if (_reelsRemaining <= 0)
            {
                Action callback = _onAllStopped;
                _onAllStopped = null;
                callback?.Invoke();
            }
        }

        public void HighlightWinningReels(bool[] mask)
        {
            if (reels == null) return;

            for (int i = 0; i < reels.Length; i++)
            {
                bool active = mask != null && i < mask.Length && mask[i];
                if (reels[i] != null)
                {
                    reels[i].SetHighlight(active);
                }
            }
        }

        public void ClearHighlights()
        {
            if (reels == null) return;
            foreach (ReelController reel in reels)
            {
                if (reel != null) reel.SetHighlight(false);
            }
        }
    }
}
