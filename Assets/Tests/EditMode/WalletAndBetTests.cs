using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public class WalletAndBetTests
    {
        [Test]
        public void Wallet_TrySpend_DeductsAndRaisesEvent()
        {
            var wallet = new Wallet(100);
            int lastBalance = -1;
            wallet.Changed += balance => lastBalance = balance;

            Assert.IsTrue(wallet.TrySpend(30));

            Assert.AreEqual(70, wallet.Credits);
            Assert.AreEqual(70, lastBalance);
        }

        [Test]
        public void Wallet_TrySpend_FailsWithoutChangingBalance()
        {
            var wallet = new Wallet(20);
            bool raised = false;
            wallet.Changed += _ => raised = true;

            Assert.IsFalse(wallet.TrySpend(21));

            Assert.AreEqual(20, wallet.Credits);
            Assert.IsFalse(raised);
        }

        [Test]
        public void Wallet_Add_RejectsNegativeAmounts()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new Wallet(10).Add(-1));
        }

        [Test]
        public void BetSelector_StepsThroughSortedBetsAndStopsAtTheEnds()
        {
            var bets = new BetSelector(new[] { 100, 10, 50 });

            Assert.AreEqual(10, bets.Current);
            Assert.IsFalse(bets.TryDecrease());
            Assert.IsTrue(bets.TryIncrease());
            Assert.AreEqual(50, bets.Current);
            Assert.IsTrue(bets.TryIncrease());
            Assert.AreEqual(100, bets.Current);
            Assert.IsFalse(bets.TryIncrease());
        }

        [Test]
        public void BetSelector_ClampToAffordable_LowersTheBet()
        {
            var bets = new BetSelector(new[] { 10, 50, 100 });
            bets.TryIncrease();
            bets.TryIncrease();

            bets.ClampToAffordable(60);

            Assert.AreEqual(50, bets.Current);
        }

        [Test]
        public void BetSelector_ClampToAffordable_KeepsLowestBetWhenBroke()
        {
            var bets = new BetSelector(new[] { 10, 50 });
            bets.TryIncrease();

            bets.ClampToAffordable(3);

            Assert.AreEqual(10, bets.Current);
        }
    }
}
