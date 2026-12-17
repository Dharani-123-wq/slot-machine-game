using System;
using System.Collections.Generic;
using System.Linq;

namespace SlotGame.Core
{
    /// <summary>
    /// The RNG's decision for one spin: which stop of each reel strip ends up on the pay line.
    /// It is decided BEFORE the reels start to animate; the animation only reveals it.
    /// </summary>
    public sealed class SpinOutcome
    {
        private readonly int[] _stopIndices;
        private readonly SymbolType[] _paylineSymbols;

        public SpinOutcome(int[] stopIndices, SymbolType[] paylineSymbols)
        {
            if (stopIndices == null) throw new ArgumentNullException(nameof(stopIndices));
            if (paylineSymbols == null) throw new ArgumentNullException(nameof(paylineSymbols));
            if (stopIndices.Length != paylineSymbols.Length)
            {
                throw new ArgumentException("Stops and symbols must describe the same reels.");
            }

            _stopIndices = (int[])stopIndices.Clone();
            _paylineSymbols = (SymbolType[])paylineSymbols.Clone();
        }

        /// <summary>For each reel: the strip index that rests on the pay line.</summary>
        public IReadOnlyList<int> StopIndices
        {
            get { return _stopIndices; }
        }

        /// <summary>For each reel: the symbol on the pay line (centre row).</summary>
        public IReadOnlyList<SymbolType> PaylineSymbols
        {
            get { return _paylineSymbols; }
        }

        /// <summary>True when every reel shows the same symbol on the pay line.</summary>
        public bool AllSymbolsMatch
        {
            get { return _paylineSymbols.All(s => s == _paylineSymbols[0]); }
        }

        /// <summary>
        /// True when the first two reels match but the last one does not (yet): the classic
        /// "anticipation" moment. The view uses this to make the last reel spin a little longer.
        /// </summary>
        public bool HasAnticipation
        {
            get
            {
                return _paylineSymbols.Length >= 3 &&
                       _paylineSymbols.Take(_paylineSymbols.Length - 1).All(s => s == _paylineSymbols[0]);
            }
        }
    }
}
