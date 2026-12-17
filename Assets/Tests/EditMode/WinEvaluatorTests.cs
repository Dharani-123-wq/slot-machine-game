using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public class WinEvaluatorTests
    {
        private SlotRules _rules;
        private WinEvaluator _evaluator;

        [SetUp]
        public void SetUp()
        {
            _rules = SlotRules.CreateDefault();
            _evaluator = new WinEvaluator(_rules.PayTable);
        }

        private static SpinOutcome Line(params SymbolType[] symbols)
        {
            // Stop indices are irrelevant for evaluation, only the pay line symbols matter.
            return new SpinOutcome(new int[symbols.Length], symbols);
        }

        [TestCase(SymbolType.Cherry, 4)]
        [TestCase(SymbolType.Bar, 10)]
        [TestCase(SymbolType.Bell, 25)]
        [TestCase(SymbolType.Seven, 100)]
        public void AllSame_PaysBetTimesMultiplier(SymbolType symbol, int multiplier)
        {
            SpinResult result = _evaluator.Evaluate(Line(symbol, symbol, symbol), 50);

            Assert.IsTrue(result.IsWin);
            Assert.AreEqual(symbol, result.WinningSymbol);
            Assert.AreEqual(multiplier, result.Multiplier);
            Assert.AreEqual(50 * multiplier, result.Payout);
        }

        [Test]
        public void OnlyTheTopSymbolIsTheJackpot()
        {
            Assert.IsTrue(_evaluator.Evaluate(Line(SymbolType.Seven, SymbolType.Seven, SymbolType.Seven), 10).IsJackpot);
            Assert.IsFalse(_evaluator.Evaluate(Line(SymbolType.Bell, SymbolType.Bell, SymbolType.Bell), 10).IsJackpot);
        }

        [Test]
        public void TwoMatchingOneDifferent_Loses()
        {
            SpinResult result = _evaluator.Evaluate(Line(SymbolType.Seven, SymbolType.Seven, SymbolType.Cherry), 100);

            Assert.IsFalse(result.IsWin);
            Assert.AreEqual(0, result.Payout);
            Assert.AreEqual(100, result.Bet);
        }

        [Test]
        public void AllDifferent_Loses()
        {
            Assert.IsFalse(_evaluator.Evaluate(Line(SymbolType.Cherry, SymbolType.Bar, SymbolType.Bell), 10).IsWin);
        }

        [Test]
        public void NonPositiveBet_IsRejected()
        {
            var line = Line(SymbolType.Cherry, SymbolType.Cherry, SymbolType.Cherry);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _evaluator.Evaluate(line, 0));
        }

        [Test]
        public void Anticipation_OnlyWhenFirstTwoMatchAndThirdDoesNot()
        {
            Assert.IsTrue(Line(SymbolType.Bell, SymbolType.Bell, SymbolType.Bar).HasAnticipation);
            Assert.IsFalse(Line(SymbolType.Bell, SymbolType.Bar, SymbolType.Bell).HasAnticipation);
            Assert.IsFalse(Line(SymbolType.Bell, SymbolType.Bar, SymbolType.Cherry).HasAnticipation);
        }
    }
}
