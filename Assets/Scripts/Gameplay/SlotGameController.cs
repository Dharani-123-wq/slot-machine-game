using System.Collections;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Glue between the pure game logic (<see cref="SlotGameSession"/>) and the views.
    /// <para>
    /// Spin flow:
    /// 1. input (SPIN button / lever / Space) -> <see cref="RequestSpin"/>
    /// 2. the session pays the bet and decides the outcome (instantly, before any animation)
    /// 3. <see cref="SpinRoutine"/> plays lever -> reels -> win celebration
    /// 4. the session credits the payout and unlocks the machine.
    /// The controller owns no rules; it only sequences visuals, sound and input locking.
    /// </para>
    /// </summary>
    public sealed class SlotGameController : MonoBehaviour
    {
        [SerializeField] private SlotGameConfig config;
        [SerializeField] private SlotMachineView machineView;
        [SerializeField] private LeverView lever;
        [SerializeField] private HudView hud;
        [SerializeField] private PopupView popup;
        [SerializeField] private WinBannerView winBanner;
        [SerializeField] private AudioManager audioManager;

        private SlotGameSession _session;
        private Coroutine _celebration;
        private int _lastShownCredits;

        private void Awake()
        {
            SlotRules rules = config.BuildRules();

            // If the saved balance can no longer pay the smallest bet, start a fresh bankroll instead.
            int saved = CreditsStore.Load(rules.StartingCredits);
            if (saved < rules.BetOptions[0]) saved = rules.StartingCredits;

            _session = new SlotGameSession(rules, new SystemRandomSource(), saved);
        }

        private void Start()
        {
            machineView.Initialize(_session.Machine, new System.Random());

            // Wire the views to the model.
            _session.Wallet.Changed += OnCreditsChanged;
            _session.Bets.Changed += _ => RefreshControls();
            _session.StateChanged += _ => RefreshControls();

            hud.SpinPressed += RequestSpin;
            hud.BetIncreasePressed += () => ChangeBet(true);
            hud.BetDecreasePressed += () => ChangeBet(false);
            hud.ResetPressed += AskToRestart;
            lever.Clicked += RequestSpin;
            popup.ButtonPressed += audioManager.PlayClick;
            machineView.ReelStopped += _ => audioManager.PlayReelStop();

            _lastShownCredits = _session.Wallet.Credits;
            hud.SetCredits(_lastShownCredits, false);
            hud.SetLastWin(0);
            RefreshControls();

            if (_session.State == SessionState.GameOver) ShowGameOver();
            else hud.SetStatus("Pull the lever or press SPACE");
        }

        private void Update()
        {
            // Keyboard shortcut (legacy Input Manager, the default for a new Unity project).
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) RequestSpin();
        }

        /// <summary>Starts a spin if the rules allow it. Safe to call at any time (e.g. from a held key).</summary>
        public void RequestSpin()
        {
            if (popup.IsOpen) return;

            SpinOutcome outcome;
            SpinResult result;
            if (!_session.TryStartSpin(out outcome, out result))
            {
                if (_session.State == SessionState.Idle) hud.SetStatus("Not enough credits for this bet - lower it");
                return;
            }

            StartCoroutine(SpinRoutine(outcome, result));
        }

        private IEnumerator SpinRoutine(SpinOutcome outcome, SpinResult result)
        {
            // Clear the previous win celebration.
            if (_celebration != null) StopCoroutine(_celebration);
            machineView.StopCelebration();
            winBanner.HideImmediately();
            hud.SetLastWin(0);
            hud.SetStatus("Good luck!");

            // Lever pull and reel start overlap slightly so the reels start when the lever hits the bottom.
            audioManager.PlayLeverPull();
            StartCoroutine(lever.Pull());
            yield return new WaitForSeconds(0.18f);

            audioManager.StartSpinLoop();
            yield return machineView.PlaySpin(outcome);
            audioManager.StopSpinLoop();

            // Reels are at rest: now (and only now) the payout is credited.
            _session.CompleteSpin();

            if (result.IsWin)
            {
                hud.SetLastWin(result.Payout);
                hud.SetStatus(result.IsJackpot ? "JACKPOT!!!" : "You win!");
                audioManager.PlayWin(result.IsJackpot);
                winBanner.Show(result.IsJackpot ? "JACKPOT!" : "YOU WIN!", result.Payout, result.IsJackpot ? 2.5f : 1.2f);
                _celebration = StartCoroutine(machineView.PlayWinCelebration(result.IsJackpot ? 3f : 1.6f));
            }
            else
            {
                hud.SetStatus("No luck - try again!");
                audioManager.PlayLose();
            }

            CreditsStore.Save(_session.Wallet.Credits);
            if (_session.State == SessionState.GameOver) ShowGameOver();
        }

        private void ChangeBet(bool increase)
        {
            if (_session.State != SessionState.Idle) return;
            audioManager.PlayClick();

            // The model refuses to leave its range; the UI additionally disables the buttons at the ends.
            if (increase) _session.Bets.TryIncrease();
            else _session.Bets.TryDecrease();
        }

        private void AskToRestart()
        {
            if (popup.IsOpen) return;
            audioManager.PlayClick();
            popup.Show("RESTART?", "Start over with " + _session.Rules.StartingCredits + " credits?", RestartGame, null);
        }

        private void ShowGameOver()
        {
            hud.SetStatus("Game over");
            popup.Show("OUT OF CREDITS", "Play again with " + _session.Rules.StartingCredits + " credits?", RestartGame, null);
        }

        private void RestartGame()
        {
            if (_celebration != null) StopCoroutine(_celebration);
            machineView.StopCelebration();
            winBanner.HideImmediately();
            _session.Restart();
            CreditsStore.Save(_session.Wallet.Credits);
            hud.SetLastWin(0);
            hud.SetStatus("Pull the lever or press SPACE");
        }

        private void OnCreditsChanged(int credits)
        {
            // Animate upward changes (wins); show spends instantly so the bet feels like it leaves immediately.
            hud.SetCredits(credits, credits > 0 && credits > _lastShownCredits);
            _lastShownCredits = credits;
        }

        /// <summary>Single place that decides which buttons are usable, from the current session state.</summary>
        private void RefreshControls()
        {
            bool idle = _session.State == SessionState.Idle;
            bool spinning = _session.State == SessionState.Spinning;

            hud.SetBet(_session.Bets.Current);
            hud.SetControls(
                canSpin: idle,
                canReset: !spinning,
                canIncreaseBet: idle && _session.Bets.CanIncrease,
                canDecreaseBet: idle && _session.Bets.CanDecrease);
            lever.SetInteractable(idle);
        }
    }
}
