using System;
using System.Collections.Generic;
using SlotGame.Core;

namespace SlotGame.Tests
{
    /// <summary>
    /// Deterministic <see cref="IRandomSource"/> that replays a fixed list of values.
    /// Lets a test say "reel 0 stops at 3, reel 1 at 5, ..." and assert on the exact result.
    /// </summary>
    internal sealed class ScriptedRandomSource : IRandomSource
    {
        private readonly Queue<int> _values;

        public ScriptedRandomSource(params int[] values)
        {
            _values = new Queue<int>(values);
        }

        public int Next(int maxExclusive)
        {
            if (_values.Count == 0) throw new InvalidOperationException("ScriptedRandomSource ran out of values.");
            int value = _values.Dequeue();
            if (value < 0 || value >= maxExclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Scripted value does not fit the requested range.");
            }

            return value;
        }
    }

    internal static class TestData
    {
        /// <summary>Strip index of the first stop that shows <paramref name="symbol"/> on the default strip.</summary>
        public static int FirstStopOf(SlotRules rules, SymbolType symbol)
        {
            ReelStrip strip = rules.BuildReelStrip();
            for (int i = 0; i < strip.Length; i++)
            {
                if (strip.GetSymbol(i) == symbol) return i;
            }

            throw new InvalidOperationException("Symbol is not on the strip: " + symbol);
        }

        /// <summary>Script that makes all three reels stop on <paramref name="symbol"/>.</summary>
        public static ScriptedRandomSource AllReelsStopOn(SlotRules rules, SymbolType symbol)
        {
            int stop = FirstStopOf(rules, symbol);
            return new ScriptedRandomSource(stop, stop, stop);
        }

        /// <summary>Script that makes the reels stop on Cherry, Bar, Bell - guaranteed non-matching.</summary>
        public static ScriptedRandomSource MixedStops(SlotRules rules)
        {
            return new ScriptedRandomSource(
                FirstStopOf(rules, SymbolType.Cherry),
                FirstStopOf(rules, SymbolType.Bar),
                FirstStopOf(rules, SymbolType.Bell));
        }
    }
}
