using System.Collections;
using System.Collections.Generic;
using SlotGame.Core;
using SlotGame.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Handles high-impact win juice: flashing center payline, procedural UI coin/spark
    /// burst particles, and a celebratory Jackpot banner overlay. Zero external packages needed.
    /// </summary>
    public class WinEffectsController : MonoBehaviour
    {
        [Header("Payline & Jackpot Overlay")]
        [SerializeField] private Image paylineFlashImage;
        [SerializeField] private GameObject jackpotBanner;
        [SerializeField] private TextMeshProUGUI jackpotAmountText;
        [SerializeField] private RectTransform particleRoot;

        [Header("Particle Tuning")]
        [SerializeField] private Color[] burstColors = new[]
        {
            new Color(1.00f, 0.82f, 0.40f),
            new Color(0.29f, 0.87f, 0.50f),
            new Color(1.00f, 0.35f, 0.37f),
            new Color(0.35f, 0.74f, 1.00f)
        };

        private Coroutine _flashRoutine;
        private Coroutine _bannerRoutine;

        private void OnEnable() => GameEvents.OnSpinResolved += HandleSpinResolved;
        private void OnDisable() => GameEvents.OnSpinResolved -= HandleSpinResolved;

        private void Awake()
        {
            if (paylineFlashImage != null) paylineFlashImage.enabled = false;
            if (jackpotBanner != null) jackpotBanner.SetActive(false);
        }

        private void HandleSpinResolved(SpinResult result)
        {
            if (!result.IsWin) return;

            if (paylineFlashImage != null)
            {
                if (_flashRoutine != null) StopCoroutine(_flashRoutine);
                _flashRoutine = StartCoroutine(FlashPayline(result.Tier == WinTier.Jackpot ? 6 : 3));
            }

            if (particleRoot != null)
            {
                int count = result.Tier == WinTier.Jackpot ? 36 : (result.Tier == WinTier.BonusTrigger ? 24 : 14);
                StartCoroutine(SpawnCoinBurst(count));
            }

            if (result.Tier == WinTier.Jackpot && jackpotBanner != null)
            {
                if (jackpotAmountText != null) jackpotAmountText.text = $"+{result.PayoutAmount:N0}";
                if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
                _bannerRoutine = StartCoroutine(ShowJackpotBanner(2.4f));
            }
        }

        private IEnumerator FlashPayline(int flashes)
        {
            paylineFlashImage.enabled = true;
            Color baseColor = new Color(1f, 0.84f, 0.32f, 0.55f);
            for (int i = 0; i < flashes; i++)
            {
                paylineFlashImage.color = baseColor;
                yield return new WaitForSeconds(0.11f);
                paylineFlashImage.color = new Color(1f, 0.84f, 0.32f, 0.08f);
                yield return new WaitForSeconds(0.11f);
            }
            paylineFlashImage.enabled = false;
            _flashRoutine = null;
        }

        private IEnumerator ShowJackpotBanner(float seconds)
        {
            jackpotBanner.SetActive(true);
            RectTransform rt = jackpotBanner.GetComponent<RectTransform>();
            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.deltaTime;
                float s = Mathf.Lerp(0.4f, 1.05f, t / 0.22f);
                if (rt != null) rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
            yield return new WaitForSeconds(seconds);
            jackpotBanner.SetActive(false);
            _bannerRoutine = null;
        }

        private IEnumerator SpawnCoinBurst(int count)
        {
            var items = new List<(RectTransform rt, Image img, Vector2 vel, float life)>();
            for (int i = 0; i < count; i++)
            {
                GameObject dot = new GameObject("CoinSpark", typeof(RectTransform), typeof(Image));
                dot.transform.SetParent(particleRoot, false);
                RectTransform rt = dot.GetComponent<RectTransform>();
                rt.sizeDelta = Vector2.one * Random.Range(10f, 20f);
                rt.anchoredPosition = new Vector2(Random.Range(-140f, 140f), Random.Range(-20f, 20f));

                Image img = dot.GetComponent<Image>();
                img.color = burstColors[i % burstColors.Length];
                img.raycastTarget = false;

                float angle = Random.Range(0f, Mathf.PI * 2f);
                float speed = Random.Range(180f, 440f);
                items.Add((rt, img, new Vector2(Mathf.Cos(angle) * speed, Mathf.Abs(Mathf.Sin(angle)) * speed + 140f), Random.Range(0.75f, 1.25f)));
            }

            float elapsed = 0f;
            while (elapsed < 1.3f)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                for (int i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    if (item.rt == null) continue;
                    Vector2 vel = item.vel + Vector2.down * (680f * dt);
                    item.rt.anchoredPosition += vel * dt;
                    Color c = item.img.color;
                    c.a = Mathf.Clamp01(1f - (elapsed / item.life));
                    item.img.color = c;
                    items[i] = (item.rt, item.img, vel, item.life);
                }
                yield return null;
            }

            foreach (var item in items)
            {
                if (item.rt != null) Destroy(item.rt.gameObject);
            }
        }
    }
}
