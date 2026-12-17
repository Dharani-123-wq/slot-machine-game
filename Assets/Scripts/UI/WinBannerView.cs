using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Non-modal banner shown over the machine when the player wins ("YOU WIN" / "JACKPOT!").
    /// The amount counts up from 0. Hides itself after a short time so play is never blocked.
    /// </summary>
    public sealed class WinBannerView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform panel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text amountText;

        private Coroutine _routine;

        private void Awake()
        {
            canvasGroup.alpha = 0f;
        }

        public void Show(string title, int amount, float visibleSeconds)
        {
            if (_routine != null) StopCoroutine(_routine);
            titleText.text = title;
            _routine = StartCoroutine(ShowRoutine(amount, visibleSeconds));
        }

        public void HideImmediately()
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            canvasGroup.alpha = 0f;
        }

        private IEnumerator ShowRoutine(int amount, float visibleSeconds)
        {
            // Pop in.
            const float popDuration = 0.25f;
            float elapsed = 0f;
            amountText.text = "0";
            while (elapsed < popDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / popDuration);
                canvasGroup.alpha = t;
                float scale = Mathf.Lerp(0.6f, 1f, 1f - (1f - t) * (1f - t));
                panel.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            canvasGroup.alpha = 1f;
            panel.localScale = Vector3.one;

            // Count the prize up (longer for bigger prizes, but never more than 1.5 s).
            float countDuration = Mathf.Clamp(amount / 400f, 0.4f, 1.5f);
            elapsed = 0f;
            while (elapsed < countDuration)
            {
                elapsed += Time.deltaTime;
                amountText.text = "+" + Mathf.RoundToInt(Mathf.Lerp(0f, amount, elapsed / countDuration));
                yield return null;
            }

            amountText.text = "+" + amount;
            yield return new WaitForSeconds(visibleSeconds);

            // Fade out.
            const float fadeDuration = 0.3f;
            elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeDuration);
                yield return null;
            }

            canvasGroup.alpha = 0f;
            _routine = null;
        }
    }
}
