using System;

namespace SlotGame.Core
{
    public enum SessionState
    {
        /// <summary>Waiting for the player; a spin can be started if the balance allows it.</summary>
        Idle,

        /// <summary>A spin has been paid for and its result decided; the reels are animating.</summary>
        Spinning,

        /// <summary>The player cannot afford even the smallest bet.</summary>
        GameOver
    }

    /// <summary>
    /// The rules engine / state machine of one play session. Pure C# - no Unity types - so the whole
    /// game flow is covered by fast EditMode unit tests.
    /// <para>
    /// Flow: <see cref="TryStartSpin"/> (bet is deducted, outcome + payout decided) -> the view animates
    /// -> <see cref="CompleteSpin"/> (payout is credited, state returns to Idle or GameOver).
    /// Deciding the result BEFORE the animation guarantees the visuals can never influence fairness
    /// and prevents "exploits" such as quitting mid-animation to dodge a loss.
    /// </para>
    /// </summary>
    public sealed class SlotGameSession
    {
        private readonly SlotRules _rules;
        private readonly SlotMachine _machine;
        private readonly IRandomSource _random;
        private readonly WinEvaluator _evaluator;

        private SpinResult _pendingResult;

        public SlotGameSession(SlotRules rules, IRandomSource random)
            : this(rules, random, rules.StartingCredits)
        {
        }

        public SlotGameSession(SlotRules rules, IRandomSource random, int startingCredits)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (random == null) throw new ArgumentNullException(nameof(random));

            _rules = rules;
            _random = random;
            _evaluator = new WinEvaluator(rules.PayTable);

            var strips = new ReelStrip[SlotRules.ReelCount];
            for (int i = 0; i < strips.Length; i++) strips[i] = rules.BuildReelStrip();
            _machine = new SlotMachine(strips);

            Wallet = new Wallet(startingCredits);
            Bets = new BetSelector(rules.BetOptions);
            Bets.ClampToAffordable(Wallet.Credits);
            State = ResolveIdleOrGameOver();
        }

        /// <summary>Raised whenever <see cref="State"/> changes.</summary>
        public event Action<SessionState> StateChanged;

        public SlotRules Rules
        {
            get { return _rules; }
        }

        public SlotMachine Machine
        {
            get { return _machine; }
        }

        public Wallet Wallet { get; private set; }
        public BetSelector Bets { get; private set; }
        public SessionState State { get; private set; }

        /// <summary>Result of the most recently STARTED spin (valid once <see cref="TryStartSpin"/> returned true).</summary>
        public SpinResult LastResult
        {
            get { return _pendingResult; }
        }

        public bool CanSpin
        {
            get { return State == SessionState.Idle && Wallet.CanAfford(Bets.Current); }
        }

        /// <summary>
        /// Pays the bet, draws the outcome and evaluates it. Returns false (and changes nothing) when a
        /// spin is already running, the game is over, or the balance cannot cover the current bet.
        /// </summary>
        public bool TryStartSpin(out SpinOutcome outcome, out SpinResult result)
        {
            outcome = null;
            result = default(SpinResult);
            if (!CanSpin) return false;

            int bet = Bets.Current;
            if (!Wallet.TrySpend(bet)) return false;

            outcome = _machine.Spin(_random);
            result = _evaluator.Evaluate(outcome, bet);
            _pendingResult = result;
            SetState(SessionState.Spinning);
            return true;
        }

        /// <summary>Called by the view once the reels have stopped: credits the payout and re-opens the machine.</summary>
        public void CompleteSpin()
        {
            if (State != SessionState.Spinning) return;

            if (_pendingResult.IsWin) Wallet.Add(_pendingResult.Payout);

            // The balance may have dropped below the selected bet - step the bet down automatically.
            Bets.ClampToAffordable(Wallet.Credits);
            SetState(ResolveIdleOrGameOver());
        }

        /// <summary>Starts over with a fresh bankroll (the "Yes" button of the game-over popup).</summary>
        public void Restart()
        {
            Wallet.Reset(_rules.StartingCredits);
            Bets.ClampToAffordable(Wallet.Credits);
            SetState(ResolveIdleOrGameOver());
        }

        private SessionState ResolveIdleOrGameOver()
        {
            return Wallet.CanAfford(Bets.LowestBet) ? SessionState.Idle : SessionState.GameOver;
        }

        private void SetState(SessionState newState)
        {
            if (State == newState) return;
            State = newState;
            var handler = StateChanged;
            if (handler != null) handler(State);
        }
    }
}
