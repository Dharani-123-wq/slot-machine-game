using System;
using System.Collections.Generic;
using System.Linq;

namespace SlotGame.Core
{
    /// <summary>
    /// Immutable description of the game's rules: reel layout, pay table, bets and starting bankroll.
    /// This is the single place to tune the maths of the game (see also <see cref="TheoreticalReturnToPlayer"/>).
    /// </summary>
    public sealed class SlotRules
    {
        /// <summary>Number of reels. The win rule ("all slots show the same symbol") is evaluated across all of them.</summary>
        public const int ReelCount = 3;

        private readonly Dictionary<SymbolType, int> _stopsPerSymbol;

        public SlotRules(
            int startingCredits,
            IEnumerable<int> betOptions,
            IReadOnlyDictionary<SymbolType, int> stopsPerSymbol,
            PayTable payTable)
        {
            if (startingCredits <= 0) throw new ArgumentOutOfRangeException(nameof(startingCredits));
            if (betOptions == null) throw new ArgumentNullException(nameof(betOptions));
            if (stopsPerSymbol == null) throw new ArgumentNullException(nameof(stopsPerSymbol));
            if (payTable == null) throw new ArgumentNullException(nameof(payTable));

            StartingCredits = startingCredits;
            BetOptions = betOptions.Distinct().OrderBy(b => b).ToList().AsReadOnly();
            if (BetOptions.Count == 0 || BetOptions.Any(b => b <= 0))
            {
                throw new ArgumentException("Need at least one positive bet option.", nameof(betOptions));
            }

            _stopsPerSymbol = stopsPerSymbol
                .Where(p => p.Value > 0)
                .ToDictionary(p => p.Key, p => p.Value);
            if (_stopsPerSymbol.Count == 0)
            {
                throw new ArgumentException("The reel needs at least one symbol.", nameof(stopsPerSymbol));
            }

            PayTable = payTable;
        }

        public int StartingCredits { get; private set; }
        public IReadOnlyList<int> BetOptions { get; private set; }
        public PayTable PayTable { get; private set; }

        /// <summary>Total number of stops on one reel strip.</summary>
        public int StripLength
        {
            get { return _stopsPerSymbol.Values.Sum(); }
        }

        /// <summary>Number of stops a symbol occupies on every reel (0 if it is not on the reel).</summary>
        public int StopsOf(SymbolType symbol)
        {
            int count;
            return _stopsPerSymbol.TryGetValue(symbol, out count) ? count : 0;
        }

        public IReadOnlyDictionary<SymbolType, int> StopsPerSymbol
        {
            get { return _stopsPerSymbol; }
        }

        /// <summary>Creates a fresh (identical) strip for one reel.</summary>
        public ReelStrip BuildReelStrip()
        {
            return ReelStrip.FromComposition(_stopsPerSymbol);
        }

        /// <summary>
        /// Exact theoretical RTP (return to player): the average payout per credit bet.
        /// P(symbol on every reel) = (stops / stripLength) ^ ReelCount, so
        /// RTP = sum over symbols of P x multiplier. Used to sanity-check the tuning in tests.
        /// </summary>
        public double TheoreticalReturnToPlayer()
        {
            double total = StripLength;
            return _stopsPerSymbol.Sum(p =>
                Math.Pow(p.Value / total, ReelCount) * PayTable.GetMultiplier(p.Key));
        }

        /// <summary>Exact probability that a single spin wins anything.</summary>
        public double TheoreticalHitFrequency()
        {
            double total = StripLength;
            return _stopsPerSymbol
                .Where(p => PayTable.GetMultiplier(p.Key) > 0)
                .Sum(p => Math.Pow(p.Value / total, ReelCount));
        }

        /// <summary>
        /// The shipped tuning: a 20-stop strip, three bets and a ~98% RTP.
        /// <code>
        /// Symbol   stops   P(3 in a row)   pays   contributes to RTP
        /// Cherry     7      4.29 %          x4     17.2 %
        /// Bar        6      2.70 %          x10    27.0 %
        /// Bell       4      0.80 %          x25    20.0 %
        /// Seven      3      0.34 %          x100   33.8 %   (JACKPOT)
        /// </code>
        /// </summary>
        public static SlotRules CreateDefault()
        {
            var stops = new Dictionary<SymbolType, int>
            {
                { SymbolType.Cherry, 7 },
                { SymbolType.Bar, 6 },
                { SymbolType.Bell, 4 },
                { SymbolType.Seven, 3 }
            };

            var pays = new Dictionary<SymbolType, int>
            {
                { SymbolType.Cherry, 4 },
                { SymbolType.Bar, 10 },
                { SymbolType.Bell, 25 },
                { SymbolType.Seven, 100 }
            };

            return new SlotRules(1000, new[] { 10, 50, 100 }, stops, new PayTable(pays));
        }
    }
}
