using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public class SlotMachineTests
    {
        private SlotRules _rules;
        private SlotMachine _machine;

        [SetUp]
        public void SetUp()
        {
            _rules = SlotRules.CreateDefault();
            _machine = new SlotMachine(new[] { _rules.BuildReelStrip(), _rules.BuildReelStrip(), _rules.BuildReelStrip() });
        }

        [Test]
        public void Spin_UsesTheRandomSourceToPickStops()
        {
            SpinOutcome outcome = _machine.Spin(new ScriptedRandomSource(0, 7, 19));
            ReelStrip strip = _machine.GetStrip(0);

            CollectionAssert.AreEqual(new[] { 0, 7, 19 }, outcome.StopIndices);
            Assert.AreEqual(strip.GetSymbol(0), outcome.PaylineSymbols[0]);
            Assert.AreEqual(strip.GetSymbol(7), outcome.PaylineSymbols[1]);
            Assert.AreEqual(strip.GetSymbol(19), outcome.PaylineSymbols[2]);
        }

        [Test]
        public void Spin_AllThreeOnTheSameSymbolMatches()
        {
            SpinOutcome outcome = _machine.Spin(TestData.AllReelsStopOn(_rules, SymbolType.Bell));

            Assert.IsTrue(outcome.AllSymbolsMatch);
            Assert.AreEqual(SymbolType.Bell, outcome.PaylineSymbols[0]);
        }

        [Test]
        public void GetVisibleSymbol_RowsMatchTheStripNeighbours()
        {
            ReelStrip strip = _machine.GetStrip(0);
            const int stop = 10;

            // Symbols fall downwards: the one above the pay line is the NEXT one on the strip.
            Assert.AreEqual(strip.GetSymbol(stop + 1), _machine.GetVisibleSymbol(0, stop, 0));
            Assert.AreEqual(strip.GetSymbol(stop), _machine.GetVisibleSymbol(0, stop, SlotMachine.PaylineRow));
            Assert.AreEqual(strip.GetSymbol(stop - 1), _machine.GetVisibleSymbol(0, stop, 2));
        }

        [Test]
        public void GetVisibleSymbol_WrapsAtTheStripSeam()
        {
            ReelStrip strip = _machine.GetStrip(0);

            Assert.AreEqual(strip.GetSymbol(0), _machine.GetVisibleSymbol(0, strip.Length - 1, 0));
            Assert.AreEqual(strip.GetSymbol(strip.Length - 1), _machine.GetVisibleSymbol(0, 0, 2));
        }

        [Test]
        public void SystemRandomSource_SameSeedGivesSameSequence()
        {
            var a = new SystemRandomSource(1234);
            var b = new SystemRandomSource(1234);

            for (int i = 0; i < 100; i++) Assert.AreEqual(a.Next(20), b.Next(20));
        }

        [Test]
        public void SystemRandomSource_EveryStopIsReachableAndRoughlyEquallyLikely()
        {
            var random = new SystemRandomSource(42);
            const int draws = 200000;
            var counts = new int[20];

            for (int i = 0; i < draws; i++) counts[random.Next(20)]++;

            double expected = draws / 20.0;
            foreach (int count in counts)
            {
                // Allow +-5 % - about 10 standard deviations, so the test cannot flake with a fixed seed.
                Assert.That(count, Is.InRange(expected * 0.95, expected * 1.05));
            }
        }
    }
}
