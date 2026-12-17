using System;
using System.Collections;
using SlotGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// The three reels plus the pay-line marker. Plays the "reveal" of an already-decided
    /// <see cref="SpinOutcome"/> and the win celebration. Contains no game rules.
    /// </summary>
    public sealed class SlotMachineView : MonoBehaviour
    {
        [SerializeField] private SlotGameConfig config;
        [SerializeField] private ReelView[] reels = new ReelView[SlotRules.ReelCount];

        [Tooltip("Thin line across the centre row that shows which row counts.")]
        [SerializeField] private Image paylineMarker;

        private static readonly Color PaylineIdleColor = new Color(1f, 0.25f, 0.2f, 0.35f);
        private static readonly Color PaylineWinColor = new Color(1f, 0.95f, 0.3f, 1f);

        /// <summary>Raised each time a reel comes to rest (argument = reel index). Used for the "thunk" sound.</summary>
        public event Action<int> ReelStopped;

        /// <summary>Raised when the last reel is being held back for suspense.</summary>
        public event Action AnticipationStarted;

        public bool IsSpinning { get; private set; }

        public void Initialize(SlotMachine machine, System.Random cosmeticRandom)
        {
            for (int i = 0; i < reels.Length; i++)
            {
                ReelStrip strip = machine.GetStrip(i);

                // The picture shown before the first spin is purely cosmetic, so a separate RNG is fine.
                reels[i].Initialize(config, strip, cosmeticRandom.Next(strip.Length));

                int reelIndex = i;
                reels[i].Stopped += _ =>
                {
                    var handler = ReelStopped;
                    if (handler != null) handler(reelIndex);
                };
            }

            SetPaylineIdle();
        }

        /// <summary>
        /// Spins all reels and stops them one after another on the stops dictated by <paramref name="outcome"/>.
        /// Yield on this from a coroutine; it finishes when the last reel has come to rest.
        /// </summary>
        public IEnumerator PlaySpin(SpinOutcome outcome)
        {
            IsSpinning = true;
            SetPaylineIdle();

            foreach (ReelView reel in reels) reel.StartSpin();

            yield return new WaitForSeconds(config.firstReelStopDelay);

            for (int i = 0; i < reels.Length; i++)
            {
                bool isLastReel = i == reels.Length - 1;
                if (isLastReel && outcome.HasAnticipation)
                {
                    // First two reels match: hold the last one back and flash the pay line (classic suspense).
                    var handler = AnticipationStarted;
                    if (handler != null) handler();
                    yield return PulsePaylineMarker(config.anticipationDelay);
                }

                reels[i].RequestStop(outcome.StopIndices[i]);

                if (!isLastReel) yield return new WaitForSeconds(config.reelStopInterval);
            }

            // Wait for the deceleration + bounce of the final reel(s).
            while (AnyReelMoving()) yield return null;

            IsSpinning = false;
        }

        /// <summary>Flashes the pay line and pulses the three winning symbols for <paramref name="duration"/> seconds.</summary>
        public IEnumerator PlayWinCelebration(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                // 4 pulses per second.
                float wave = 0.5f + 0.5f * Mathf.Sin(elapsed * Mathf.PI * 8f);
                paylineMarker.color = Color.Lerp(PaylineIdleColor, PaylineWinColor, wave);
                foreach (ReelView reel in reels) reel.PulsePayline(1f + 0.18f * wave);

                yield return null;
            }

            StopCelebration();
        }

        /// <summary>Returns the pay line and symbols to their resting look (called when a new spin starts).</summary>
        public void StopCelebration()
        {
            foreach (ReelView reel in reels) reel.ResetPulse();
            SetPaylineIdle();
        }

        private IEnumerator PulsePaylineMarker(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float wave = 0.5f + 0.5f * Mathf.Sin(elapsed * Mathf.PI * 6f);
                paylineMarker.color = Color.Lerp(PaylineIdleColor, PaylineWinColor, wave);
                yield return null;
            }

            SetPaylineIdle();
        }

        private void SetPaylineIdle()
        {
            paylineMarker.color = PaylineIdleColor;
        }

        private bool AnyReelMoving()
        {
            foreach (ReelView reel in reels)
            {
                if (reel.IsMoving) return true;
            }

            return false;
        }
    }
}
