namespace SlotGame.Core
{
    /// <summary>The financial result of one spin, produced by <see cref="WinEvaluator"/>.</summary>
    public struct SpinResult
    {
        public SpinResult(int bet, bool isWin, SymbolType winningSymbol, int multiplier, int payout, bool isJackpot)
        {
            Bet = bet;
            IsWin = isWin;
            WinningSymbol = winningSymbol;
            Multiplier = multiplier;
            Payout = payout;
            IsJackpot = isJackpot;
        }

        /// <summary>Credits staked on this spin.</summary>
        public int Bet { get; private set; }

        /// <summary>True when all reels matched on the pay line.</summary>
        public bool IsWin { get; private set; }

        /// <summary>The matched symbol. Only meaningful when <see cref="IsWin"/> is true.</summary>
        public SymbolType WinningSymbol { get; private set; }

        /// <summary>Pay-table multiplier that applied (0 when the spin lost).</summary>
        public int Multiplier { get; private set; }

        /// <summary>Credits won (bet x multiplier). 0 when the spin lost.</summary>
        public int Payout { get; private set; }

        /// <summary>True when the top-paying symbol landed on all reels.</summary>
        public bool IsJackpot { get; private set; }

        public static SpinResult Lost(int bet)
        {
            return new SpinResult(bet, false, default(SymbolType), 0, 0, false);
        }
    }
}
