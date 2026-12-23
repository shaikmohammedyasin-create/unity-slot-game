using System;
using System.Collections;
using System.Collections.Generic;
using SlotGame.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Reels
{
    /// <summary>
    /// Animates a single vertical slot reel using recycled UI Image slots inside a RectMask2D.
    /// Guarantees smooth acceleration, continuous scrolling, outcome-first landing, and a
    /// tactile overshoot bounce when locking onto the target symbol.
    /// </summary>
    public class ReelController : MonoBehaviour
    {
        [Header("Reel Strip References")]
        [SerializeField] private RectTransform reelStrip;
        [SerializeField] private Image[] symbolSlots; // Recommended: 5 slots (center index = 2)
        [SerializeField] private int centerSlotIndex = 2;

        [Header("Highlight Feedback")]
        [SerializeField] private GameObject winHighlightFrame;

        private IReadOnlyList<SymbolData> _catalog;
        private float _symbolSpacing = 110f;
        private float _maxSpeed = 1450f;
        private float _bounceDuration = 0.16f;
        private float _bounceAmount = 14f;

        private bool _isSpinning;
        private Coroutine _spinCoroutine;
        private Coroutine _pulseCoroutine;

        public bool IsSpinning => _isSpinning;

        /// <summary>
        /// Initializes reel visuals and animation parameters from SlotConfig.
        /// </summary>
        public void Initialize(IReadOnlyList<SymbolData> catalog, SlotConfig config)
        {
            _catalog = catalog;
            _symbolSpacing = config.SymbolSpacing;
            _maxSpeed = config.MaxSpinSpeed;
            _bounceDuration = config.SettleBounceDuration;
            _bounceAmount = config.SettleBounceAmount;

            ArrangeSlotPositions();
            PopulateRandomInitialSymbols();
            SetHighlight(false);
        }

        private void ArrangeSlotPositions()
        {
            if (symbolSlots == null) return;
            for (int i = 0; i < symbolSlots.Length; i++)
            {
                if (symbolSlots[i] == null) continue;
                RectTransform rt = symbolSlots[i].rectTransform;
                float y = (centerSlotIndex - i) * _symbolSpacing;
                rt.anchoredPosition = new Vector2(0f, y);
            }
        }

        private void PopulateRandomInitialSymbols()
        {
            if (symbolSlots == null || _catalog == null || _catalog.Count == 0) return;
            for (int i = 0; i < symbolSlots.Length; i++)
            {
                SymbolData sym = _catalog[i % _catalog.Count];
                ApplySymbolToSlot(i, sym);
            }
        }

        /// <summary>
        /// Starts spinning this reel and guarantees it lands on <paramref name="targetSymbol"/>
        /// after <paramref name="duration"/> seconds.
        /// </summary>
        public void StartSpin(
            SymbolData targetSymbol,
            float duration,
            Action onTick = null,
            Action onStopped = null)
        {
            SetHighlight(false);
            if (_spinCoroutine != null) StopCoroutine(_spinCoroutine);
            _spinCoroutine = StartCoroutine(SpinRoutine(targetSymbol, duration, onTick, onStopped));
        }

        private IEnumerator SpinRoutine(
            SymbolData targetSymbol,
            float duration,
            Action onTick,
            Action onStopped)
        {
            _isSpinning = true;

            // Phase 1: Subtle anticipation kick upward before dropping into fast spin.
            float anticipationTime = 0.08f;
            float elapsed = 0f;
            Vector2 basePos = reelStrip.anchoredPosition;

            while (elapsed < anticipationTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / anticipationTime);
                reelStrip.anchoredPosition = basePos + Vector2.up * Mathf.Sin(t * Mathf.PI * 0.5f) * 14f;
                yield return null;
            }

            // Phase 2: Fast vertical wrap scrolling.
            float spinElapsed = 0f;
            float offsetY = 0f;
            float lastTickStep = 0f;

            while (spinElapsed < duration)
            {
                spinElapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(spinElapsed / duration);

                // Smoothly accelerate in first 15%, cruise, then ease down in final 35%.
                float speedFactor = progress < 0.15f
                    ? Mathf.Lerp(0.25f, 1.0f, progress / 0.15f)
                    : (progress > 0.65f
                        ? Mathf.Lerp(1.0f, 0.28f, (progress - 0.65f) / 0.35f)
                        : 1.0f);

                offsetY += _maxSpeed * speedFactor * Time.deltaTime;

                while (offsetY >= _symbolSpacing)
                {
                    offsetY -= _symbolSpacing;
                    ShiftSymbolsDownOneStep();
                    onTick?.Invoke();
                }

                reelStrip.anchoredPosition = new Vector2(basePos.x, basePos.y - offsetY);

                // Occasional safeguard so tick audio remains crisp at extreme frame rates.
                lastTickStep += Time.deltaTime;
                yield return null;
            }

            // Phase 3: Lock the exact RNG target symbol into the center window.
            ApplySymbolToSlot(centerSlotIndex, targetSymbol);
            // Populate natural-looking neighboring symbols above and below.
            for (int i = 0; i < symbolSlots.Length; i++)
            {
                if (i == centerSlotIndex) continue;
                int randomIdx = UnityEngine.Random.Range(0, _catalog.Count);
                ApplySymbolToSlot(i, _catalog[randomIdx]);
            }

            // Phase 4: Overshoot bounce and settle onto exact center coordinate.
            float bounceElapsed = 0f;
            while (bounceElapsed < _bounceDuration)
            {
                bounceElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(bounceElapsed / _bounceDuration);
                // Damped sine wave creates a crisp mechanical reel lock-in feel.
                float bounce = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * -_bounceAmount;
                reelStrip.anchoredPosition = new Vector2(basePos.x, basePos.y + bounce);
                yield return null;
            }

            reelStrip.anchoredPosition = basePos;
            _isSpinning = false;
            _spinCoroutine = null;
            onStopped?.Invoke();
        }

        private void ShiftSymbolsDownOneStep()
        {
            if (symbolSlots == null || symbolSlots.Length < 2) return;

            for (int i = symbolSlots.Length - 1; i > 0; i--)
            {
                symbolSlots[i].sprite = symbolSlots[i - 1].sprite;
            }

            SymbolData next = _catalog[UnityEngine.Random.Range(0, _catalog.Count)];
            ApplySymbolToSlot(0, next);
        }

        private void ApplySymbolToSlot(int slotIndex, SymbolData symbol)
        {
            if (symbolSlots == null || slotIndex < 0 || slotIndex >= symbolSlots.Length) return;
            if (symbolSlots[slotIndex] == null || symbol == null) return;

            symbolSlots[slotIndex].sprite = symbol.Sprite;
            symbolSlots[slotIndex].preserveAspect = true;
        }

        /// <summary>
        /// Toggles visual highlight frame and subtle breathing pulse on winning center symbol.
        /// </summary>
        public void SetHighlight(bool active)
        {
            if (winHighlightFrame != null)
            {
                winHighlightFrame.SetActive(active);
            }

            if (_pulseCoroutine != null)
            {
                StopCoroutine(_pulseCoroutine);
                _pulseCoroutine = null;
            }

            if (symbolSlots != null && centerSlotIndex < symbolSlots.Length && symbolSlots[centerSlotIndex] != null)
            {
                symbolSlots[centerSlotIndex].rectTransform.localScale = Vector3.one;
                if (active)
                {
                    _pulseCoroutine = StartCoroutine(PulseCenterSymbol());
                }
            }
        }

        private IEnumerator PulseCenterSymbol()
        {
            RectTransform rt = symbolSlots[centerSlotIndex].rectTransform;
            float t = 0f;
            while (true)
            {
                t += Time.deltaTime * 6f;
                float scale = 1f + Mathf.Sin(t) * 0.10f;
                rt.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
        }
    }
}
