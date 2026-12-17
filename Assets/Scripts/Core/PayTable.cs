using System;
using System.Collections.Generic;
using System.Linq;

namespace SlotGame.Core
{
    /// <summary>
    /// Maps a symbol to the multiplier paid when ALL reels show it on the pay line.
    /// Payout = bet x multiplier (the bet itself is NOT returned on top of that).
    /// </summary>
    public sealed class PayTable
    {
        private readonly Dictionary<SymbolType, int> _multipliers;

        public PayTable(IReadOnlyDictionary<SymbolType, int> multipliers)
        {
            if (multipliers == null) throw new ArgumentNullException(nameof(multipliers));
            if (multipliers.Values.Any(m => m <= 0))
            {
                throw new ArgumentException("Pay multipliers must be positive.", nameof(multipliers));
            }

            _multipliers = new Dictionary<SymbolType, int>(multipliers.ToDictionary(p => p.Key, p => p.Value));
        }

        /// <summary>The multiplier for three-of-a-kind of <paramref name="symbol"/>, or 0 if it never pays.</summary>
        public int GetMultiplier(SymbolType symbol)
        {
            int multiplier;
            return _multipliers.TryGetValue(symbol, out multiplier) ? multiplier : 0;
        }

        /// <summary>The symbol with the highest multiplier - landing it counts as the JACKPOT.</summary>
        public SymbolType JackpotSymbol
        {
            get { return _multipliers.OrderByDescending(p => p.Value).First().Key; }
        }
    }
}
