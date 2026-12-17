using System;
using System.Collections.Generic;
using System.Linq;

namespace SlotGame.Core
{
    /// <summary>
    /// The circular, ordered list of symbols printed on one physical reel.
    /// <para>
    /// A real slot machine does not pick "a random symbol" - it picks a random STOP on the strip.
    /// We model it the same way, which gives us two nice properties:
    /// 1. the probability of a symbol is exactly (stops of that symbol) / (strip length), so the
    ///    maths of the pay table can be reasoned about (and unit-tested);
    /// 2. the symbols visible above/below the pay line are the real neighbours on the strip, so the
    ///    animation lands on a consistent picture.
    /// </para>
    /// </summary>
    public sealed class ReelStrip
    {
        private readonly SymbolType[] _stops;

        public ReelStrip(IEnumerable<SymbolType> stops)
        {
            if (stops == null) throw new ArgumentNullException(nameof(stops));

            _stops = stops.ToArray();
            if (_stops.Length == 0)
            {
                throw new ArgumentException("A reel strip needs at least one stop.", nameof(stops));
            }
        }

        /// <summary>Number of stops (positions) on the strip.</summary>
        public int Length => _stops.Length;

        /// <summary>Returns the symbol at <paramref name="index"/>. The strip is circular, so any integer is valid.</summary>
        public SymbolType GetSymbol(int index)
        {
            return _stops[Wrap(index)];
        }

        /// <summary>Maps any integer (including negatives) onto [0, Length).</summary>
        public int Wrap(int index)
        {
            int wrapped = index % _stops.Length;
            return wrapped < 0 ? wrapped + _stops.Length : wrapped;
        }

        /// <summary>How many stops show the given symbol.</summary>
        public int CountOf(SymbolType symbol)
        {
            return _stops.Count(s => s == symbol);
        }

        /// <summary>
        /// Builds a strip from "symbol x count" pairs and spreads the symbols out evenly.
        /// <para>
        /// Algorithm: repeatedly place the symbol that still has the most stops left (ties are
        /// broken by enum order, so the result is deterministic) while never repeating the symbol
        /// that was just placed when an alternative exists. The result looks like a hand-designed
        /// strip - rare symbols are separated by common ones - instead of one big clump per symbol.
        /// </para>
        /// </summary>
        public static ReelStrip FromComposition(IReadOnlyDictionary<SymbolType, int> stopsPerSymbol)
        {
            if (stopsPerSymbol == null) throw new ArgumentNullException(nameof(stopsPerSymbol));
            if (stopsPerSymbol.Values.Any(count => count < 0))
            {
                throw new ArgumentException("Stop counts cannot be negative.", nameof(stopsPerSymbol));
            }

            var remaining = stopsPerSymbol
                .Where(pair => pair.Value > 0)
                .OrderBy(pair => (int)pair.Key)
                .ToDictionary(pair => pair.Key, pair => pair.Value);

            var result = new List<SymbolType>(remaining.Values.Sum());
            bool hasPrevious = false;
            SymbolType previous = default(SymbolType);

            while (remaining.Count > 0)
            {
                // Highest remaining count wins; skip the previous symbol unless it is the only one left.
                SymbolType next = remaining
                    .Where(pair => !hasPrevious || pair.Key != previous || remaining.Count == 1)
                    .OrderByDescending(pair => pair.Value)
                    .ThenBy(pair => (int)pair.Key)
                    .First().Key;

                result.Add(next);
                remaining[next]--;
                if (remaining[next] == 0) remaining.Remove(next);

                previous = next;
                hasPrevious = true;
            }

            return new ReelStrip(result);
        }
    }
}
