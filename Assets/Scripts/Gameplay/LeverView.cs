using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// The pull lever on the right of the machine.
    /// <para>
    /// The art provides two poses: the lever standing up (ball on top) and the lever pulled down (only the
    /// ball visible). To animate between them the "up" sprite is squashed vertically around the base of its
    /// shaft - which looks like the lever swinging towards the camera, with the ball travelling down the
    /// shaft - and is swapped for the "down" sprite at the end. Releasing plays the same thing backwards
    /// with a little spring.
    /// </para>
    /// </summary>
    public sealed class LeverView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private RectTransform leverUp;     // pivot is set to the base of the shaft by the scene builder
        [SerializeField] private Image leverDownImage;
        [SerializeField] private float pullDuration = 0.18f;
        [SerializeField] private float holdDuration = 0.08f;
        [SerializeField] private float releaseDuration = 0.28f;

        [Tooltip("The scale at which the squashed lever is swapped for the 'pulled' sprite.")]
        [SerializeField] private float swapScale = 0.12f;

        private bool _interactable = true;

        /// <summary>Raised when the player clicks the lever.</summary>
        public event Action Clicked;

        public bool IsAnimating { get; private set; }

        public void SetInteractable(bool value)
        {
            _interactable = value;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!_interactable) return;
            var handler = Clicked;
            if (handler != null) handler();
        }

        /// <summary>Plays pull -> hold -> release. Completes when the lever is back up.</summary>
        public IEnumerator Pull()
        {
            IsAnimating = true;
            leverDownImage.enabled = false;

            // Pull: shaft squashes, ball slides down.
            yield return AnimateScale(1f, swapScale, pullDuration, Ease.InQuad);

            leverUp.gameObject.SetActive(false);
            leverDownImage.enabled = true;
            yield return new WaitForSeconds(holdDuration);

            // Release: show the shaft again and let it spring back up with a small overshoot.
            leverDownImage.enabled = false;
            leverUp.gameObject.SetActive(true);
            yield return AnimateScale(swapScale, 1f, releaseDuration, Ease.OutBack);

            SetScale(1f);
            IsAnimating = false;
        }

        private IEnumerator AnimateScale(float from, float to, float duration, Func<float, float> ease)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                SetScale(Mathf.LerpUnclamped(from, to, ease(t)));
                yield return null;
            }

            SetScale(to);
        }

        private void SetScale(float y)
        {
            leverUp.localScale = new Vector3(1f, y, 1f);
        }

        /// <summary>Small easing helpers shared by the lever animation.</summary>
        private static class Ease
        {
            public static float InQuad(float t)
            {
                return t * t;
            }

            public static float OutBack(float t)
            {
                const float c1 = 1.70158f;
                const float c3 = c1 + 1f;
                float p = t - 1f;
                return 1f + c3 * p * p * p + c1 * p * p;
            }
        }
    }
}
