using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Pure function object that turns a <see cref="SpinOutcome"/> into a <see cref="SpinResult"/>.
    /// Win rule from the brief: the player wins only when ALL slots show the SAME symbol on the pay line.
    /// </summary>
    public sealed class WinEvaluator
    {
        private readonly PayTable _payTable;

        public WinEvaluator(PayTable payTable)
        {
            if (payTable == null) throw new ArgumentNullException(nameof(payTable));
            _payTable = payTable;
        }

        public SpinResult Evaluate(SpinOutcome outcome, int bet)
        {
            if (outcome == null) throw new ArgumentNullException(nameof(outcome));
            if (bet <= 0) throw new ArgumentOutOfRangeException(nameof(bet), "Bet must be positive.");

            if (!outcome.AllSymbolsMatch)
            {
                return SpinResult.Lost(bet);
            }

            SymbolType symbol = outcome.PaylineSymbols[0];
            int multiplier = _payTable.GetMultiplier(symbol);
            if (multiplier <= 0)
            {
                // A matching line of a symbol that is not in the pay table pays nothing.
                return SpinResult.Lost(bet);
            }

            // checked: a misconfigured huge multiplier should fail loudly instead of wrapping around.
            int payout = checked(bet * multiplier);
            return new SpinResult(bet, true, symbol, multiplier, payout, symbol == _payTable.JackpotSymbol);
        }
    }
}
