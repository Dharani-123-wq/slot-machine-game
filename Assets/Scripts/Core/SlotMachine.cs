using System;
using System.Collections.Generic;
using System.Linq;

namespace SlotGame.Core
{
    /// <summary>
    /// The reel set. Owns the strips and draws random stops; knows nothing about money or visuals.
    /// </summary>
    public sealed class SlotMachine
    {
        /// <summary>Number of rows visible in each reel window: row 0 = top, 1 = centre (pay line), 2 = bottom.</summary>
        public const int VisibleRows = 3;

        /// <summary>Index of the pay line row.</summary>
        public const int PaylineRow = 1;

        private readonly ReelStrip[] _strips;

        public SlotMachine(IEnumerable<ReelStrip> strips)
        {
            if (strips == null) throw new ArgumentNullException(nameof(strips));
            _strips = strips.ToArray();
            if (_strips.Length == 0) throw new ArgumentException("A machine needs at least one reel.", nameof(strips));
        }

        public int ReelCount
        {
            get { return _strips.Length; }
        }

        public ReelStrip GetStrip(int reelIndex)
        {
            return _strips[reelIndex];
        }

        /// <summary>
        /// Draws one random stop per reel. Each reel is independent, and every stop of a strip is equally
        /// likely, so a symbol's probability equals its share of the strip.
        /// </summary>
        public SpinOutcome Spin(IRandomSource random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));

            var stops = new int[_strips.Length];
            var payline = new SymbolType[_strips.Length];
            for (int reel = 0; reel < _strips.Length; reel++)
            {
                stops[reel] = random.Next(_strips[reel].Length);
                payline[reel] = _strips[reel].GetSymbol(stops[reel]);
            }

            return new SpinOutcome(stops, payline);
        }

        /// <summary>
        /// The symbol shown in a given row of a reel that has come to rest on <paramref name="stopIndex"/>.
        /// Row 0 = top, 1 = pay line, 2 = bottom. Symbols travel DOWN while spinning, so the symbol above
        /// the pay line is the NEXT one on the strip (index + 1) and the one below is the previous one.
        /// </summary>
        public SymbolType GetVisibleSymbol(int reelIndex, int stopIndex, int row)
        {
            return _strips[reelIndex].GetSymbol(stopIndex + (PaylineRow - row));
        }
    }
}
