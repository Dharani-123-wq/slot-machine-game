using System.Collections.Generic;
using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public class ReelStripTests
    {
        [Test]
        public void FromComposition_ProducesExactSymbolCounts()
        {
            SlotRules rules = SlotRules.CreateDefault();
            ReelStrip strip = rules.BuildReelStrip();

            Assert.AreEqual(20, strip.Length);
            Assert.AreEqual(7, strip.CountOf(SymbolType.Cherry));
            Assert.AreEqual(6, strip.CountOf(SymbolType.Bar));
            Assert.AreEqual(4, strip.CountOf(SymbolType.Bell));
            Assert.AreEqual(3, strip.CountOf(SymbolType.Seven));
        }

        [Test]
        public void FromComposition_NeverPlacesTheSameSymbolNextToItself()
        {
            ReelStrip strip = SlotRules.CreateDefault().BuildReelStrip();

            for (int i = 0; i < strip.Length; i++)
            {
                // GetSymbol wraps, so i = Length - 1 also checks the seam between last and first stop.
                Assert.AreNotEqual(strip.GetSymbol(i), strip.GetSymbol(i + 1), "Clump at stop " + i);
            }
        }

        [Test]
        public void FromComposition_IsDeterministic()
        {
            ReelStrip a = SlotRules.CreateDefault().BuildReelStrip();
            ReelStrip b = SlotRules.CreateDefault().BuildReelStrip();

            for (int i = 0; i < a.Length; i++) Assert.AreEqual(a.GetSymbol(i), b.GetSymbol(i));
        }

        [Test]
        public void GetSymbol_WrapsAroundInBothDirections()
        {
            ReelStrip strip = SlotRules.CreateDefault().BuildReelStrip();

            Assert.AreEqual(strip.GetSymbol(0), strip.GetSymbol(strip.Length));
            Assert.AreEqual(strip.GetSymbol(strip.Length - 1), strip.GetSymbol(-1));
            Assert.AreEqual(strip.GetSymbol(3), strip.GetSymbol(3 - 5 * strip.Length));
        }

        [Test]
        public void Constructor_RejectsEmptyStrip()
        {
            Assert.Throws<System.ArgumentException>(() => new ReelStrip(new SymbolType[0]));
        }

        [Test]
        public void FromComposition_IgnoresZeroCounts()
        {
            var composition = new Dictionary<SymbolType, int>
            {
                { SymbolType.Cherry, 2 },
                { SymbolType.Bell, 0 }
            };

            ReelStrip strip = ReelStrip.FromComposition(composition);

            Assert.AreEqual(2, strip.Length);
            Assert.AreEqual(0, strip.CountOf(SymbolType.Bell));
        }
    }
}
