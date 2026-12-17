using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Modal Yes / No dialog built from the provided popup panel and Yes/No buttons.
    /// It is hidden with a CanvasGroup (not SetActive) so that Awake always runs and the
    /// object can be shown from code at any time.
    /// </summary>
    public sealed class PopupView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform panel;
        [SerializeField] private Text titleText;
        [SerializeField] private Text messageText;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        private Action _onYes;
        private Action _onNo;
        private Coroutine _animation;

        public bool IsOpen { get; private set; }

        /// <summary>Raised on every button press so the controller can play a click sound.</summary>
        public event Action ButtonPressed;

        private void Awake()
        {
            yesButton.onClick.AddListener(() => Close(true));
            noButton.onClick.AddListener(() => Close(false));
            SetVisible(false, 0f);
        }

        public void Show(string title, string message, Action onYes, Action onNo)
        {
            titleText.text = title;
            messageText.text = message;
            _onYes = onYes;
            _onNo = onNo;
            IsOpen = true;
            Animate(true);
        }

        private void Close(bool yes)
        {
            if (!IsOpen) return;

            IsOpen = false;
            var click = ButtonPressed;
            if (click != null) click();

            Action callback = yes ? _onYes : _onNo;
            Animate(false);
            if (callback != null) callback();
        }

        private void Animate(bool show)
        {
            if (_animation != null) StopCoroutine(_animation);
            _animation = StartCoroutine(AnimateRoutine(show));
        }

        private IEnumerator AnimateRoutine(bool show)
        {
            // Block clicks on whatever is behind the popup while it is (becoming) visible.
            canvasGroup.blocksRaycasts = show;
            canvasGroup.interactable = show;

            const float duration = 0.22f;
            float startAlpha = canvasGroup.alpha;
            float endAlpha = show ? 1f : 0f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                canvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);

                // Pop-in with a slight overshoot; pop-out simply shrinks a bit.
                float scale = show ? Mathf.LerpUnclamped(0.8f, 1f, EaseOutBack(t)) : Mathf.Lerp(1f, 0.9f, t);
                panel.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            SetVisible(show, endAlpha);
        }

        private void SetVisible(bool visible, float alpha)
        {
            canvasGroup.alpha = alpha;
            canvasGroup.blocksRaycasts = visible;
            canvasGroup.interactable = visible;
            panel.localScale = Vector3.one;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }
    }
}
