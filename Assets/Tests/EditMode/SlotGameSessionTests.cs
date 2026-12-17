using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public class SlotGameSessionTests
    {
        private SlotRules _rules;

        [SetUp]
        public void SetUp()
        {
            _rules = SlotRules.CreateDefault();
        }

        [Test]
        public void NewSession_StartsIdleWithStartingCredits()
        {
            var session = new SlotGameSession(_rules, new SystemRandomSource(1));

            Assert.AreEqual(SessionState.Idle, session.State);
            Assert.AreEqual(1000, session.Wallet.Credits);
            Assert.AreEqual(10, session.Bets.Current);
        }

        [Test]
        public void StartSpin_DeductsBetImmediately_AndPaysOutOnlyOnComplete()
        {
            var session = new SlotGameSession(_rules, TestData.AllReelsStopOn(_rules, SymbolType.Cherry));
            SpinOutcome outcome;
            SpinResult result;

            Assert.IsTrue(session.TryStartSpin(out outcome, out result));

            Assert.AreEqual(SessionState.Spinning, session.State);
            Assert.AreEqual(990, session.Wallet.Credits, "bet is paid up front");
            Assert.IsTrue(result.IsWin);
            Assert.AreEqual(40, result.Payout);

            session.CompleteSpin();

            Assert.AreEqual(1030, session.Wallet.Credits, "990 + 10 x 4 cherry payout");
            Assert.AreEqual(SessionState.Idle, session.State);
        }

        [Test]
        public void LosingSpin_PaysNothing()
        {
            var session = new SlotGameSession(_rules, TestData.MixedStops(_rules));
            SpinOutcome outcome;
            SpinResult result;

            session.TryStartSpin(out outcome, out result);
            session.CompleteSpin();

            Assert.IsFalse(result.IsWin);
            Assert.AreEqual(990, session.Wallet.Credits);
        }

        [Test]
        public void CannotStartASecondSpinWhileSpinning()
        {
            var session = new SlotGameSession(_rules, new SystemRandomSource(5));
            SpinOutcome outcome;
            SpinResult result;
            session.TryStartSpin(out outcome, out result);
            int creditsAfterFirst = session.Wallet.Credits;

            Assert.IsFalse(session.TryStartSpin(out outcome, out result));
            Assert.AreEqual(creditsAfterFirst, session.Wallet.Credits);
        }

        [Test]
        public void CannotSpinWithABetThePlayerCannotAfford()
        {
            var session = new SlotGameSession(_rules, new SystemRandomSource(5), 60);
            session.Bets.TryIncrease();
            session.Bets.TryIncrease(); // bet 100 > 60 credits
            SpinOutcome outcome;
            SpinResult result;

            Assert.IsFalse(session.CanSpin);
            Assert.IsFalse(session.TryStartSpin(out outcome, out result));
            Assert.AreEqual(60, session.Wallet.Credits, "a refused spin must not cost anything");
            Assert.AreEqual(SessionState.Idle, session.State);
        }

        [Test]
        public void GameOver_WhenCreditsFallBelowTheSmallestBet()
        {
            var session = new SlotGameSession(_rules, TestData.MixedStops(_rules), 15);
            SpinOutcome outcome;
            SpinResult result;

            session.TryStartSpin(out outcome, out result); // 15 - 10 = 5, loses
            session.CompleteSpin();

            Assert.AreEqual(SessionState.GameOver, session.State);
            Assert.IsFalse(session.CanSpin);
            Assert.IsFalse(session.TryStartSpin(out outcome, out result));
        }

        [Test]
        public void Restart_RestoresBankrollAndUnlocksTheMachine()
        {
            var session = new SlotGameSession(_rules, TestData.MixedStops(_rules), 15);
            SpinOutcome outcome;
            SpinResult result;
            session.TryStartSpin(out outcome, out result);
            session.CompleteSpin();

            session.Restart();

            Assert.AreEqual(SessionState.Idle, session.State);
            Assert.AreEqual(_rules.StartingCredits, session.Wallet.Credits);
        }

        [Test]
        public void BetIsLoweredAutomatically_WhenAWinIsNotEnoughToKeepBettingHigh()
        {
            var session = new SlotGameSession(_rules, TestData.MixedStops(_rules), 110);
            session.Bets.TryIncrease();
            session.Bets.TryIncrease(); // bet 100
            SpinOutcome outcome;
            SpinResult result;

            session.TryStartSpin(out outcome, out result); // 110 - 100 = 10, loses
            session.CompleteSpin();

            Assert.AreEqual(10, session.Bets.Current);
            Assert.AreEqual(SessionState.Idle, session.State);
        }

        [Test]
        public void StateChanged_FiresOnTransitions()
        {
            var session = new SlotGameSession(_rules, new SystemRandomSource(9));
            int transitions = 0;
            session.StateChanged += _ => transitions++;
            SpinOutcome outcome;
            SpinResult result;

            session.TryStartSpin(out outcome, out result); // Idle -> Spinning
            session.CompleteSpin();                         // Spinning -> Idle

            Assert.AreEqual(2, transitions);
        }
    }
}
