using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// The right-hand control panel: credits, bet selector, last win, status line and the SPIN button.
    /// A "dumb" view - it displays what the controller tells it and raises events for button presses.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private Text creditsText;
        [SerializeField] private Text betText;
        [SerializeField] private Text lastWinText;
        [SerializeField] private Text statusText;
        [SerializeField] private Button betUpButton;
        [SerializeField] private Button betDownButton;
        [SerializeField] private Button spinButton;
        [SerializeField] private Button resetButton;

        private Coroutine _creditsAnimation;
        private int _displayedCredits;

        public event Action SpinPressed;
        public event Action BetIncreasePressed;
        public event Action BetDecreasePressed;
        public event Action ResetPressed;

        private void Awake()
        {
            spinButton.onClick.AddListener(() => Raise(SpinPressed));
            betUpButton.onClick.AddListener(() => Raise(BetIncreasePressed));
            betDownButton.onClick.AddListener(() => Raise(BetDecreasePressed));
            resetButton.onClick.AddListener(() => Raise(ResetPressed));
        }

        /// <summary>Shows the balance. With <paramref name="animate"/> the number counts up/down smoothly.</summary>
        public void SetCredits(int credits, bool animate)
        {
            if (_creditsAnimation != null) StopCoroutine(_creditsAnimation);

            if (!animate || credits == _displayedCredits || !isActiveAndEnabled)
            {
                ShowCredits(credits);
                return;
            }

            _creditsAnimation = StartCoroutine(CountCredits(_displayedCredits, credits, 0.6f));
        }

        public void SetBet(int bet)
        {
            betText.text = bet.ToString();
        }

        public void SetLastWin(int amount)
        {
            lastWinText.text = amount.ToString();
        }

        public void SetStatus(string message)
        {
            statusText.text = message;
        }

        /// <summary>Enables or disables each control. The controller computes the flags from the session state.</summary>
        public void SetControls(bool canSpin, bool canReset, bool canIncreaseBet, bool canDecreaseBet)
        {
            spinButton.interactable = canSpin;
            resetButton.interactable = canReset;
            betUpButton.interactable = canIncreaseBet;
            betDownButton.interactable = canDecreaseBet;
        }

        private IEnumerator CountCredits(int from, int to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                ShowCredits(Mathf.RoundToInt(Mathf.Lerp(from, to, t)));
                yield return null;
            }

            ShowCredits(to);
            _creditsAnimation = null;
        }

        private void ShowCredits(int credits)
        {
            _displayedCredits = credits;
            creditsText.text = credits.ToString();
        }

        private static void Raise(Action handler)
        {
            if (handler != null) handler();
        }
    }
}
