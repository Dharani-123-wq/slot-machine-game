using System;
using System.Collections.Generic;
using System.Linq;

namespace SlotGame.Core
{
    /// <summary>Steps through the allowed bet sizes (e.g. 10 / 50 / 100) like the "Bet 10G / 50G / 100G" menu in the reference.</summary>
    public sealed class BetSelector
    {
        private readonly int[] _bets;
        private int _index;

        public BetSelector(IEnumerable<int> betOptions)
        {
            if (betOptions == null) throw new ArgumentNullException(nameof(betOptions));
            _bets = betOptions.Distinct().OrderBy(b => b).ToArray();
            if (_bets.Length == 0) throw new ArgumentException("Need at least one bet option.", nameof(betOptions));
        }

        /// <summary>Raised when the selected bet changes.</summary>
        public event Action<int> Changed;

        public int Current
        {
            get { return _bets[_index]; }
        }

        public bool CanIncrease
        {
            get { return _index < _bets.Length - 1; }
        }

        public bool CanDecrease
        {
            get { return _index > 0; }
        }

        public bool TryIncrease()
        {
            if (!CanIncrease) return false;
            _index++;
            RaiseChanged();
            return true;
        }

        public bool TryDecrease()
        {
            if (!CanDecrease) return false;
            _index--;
            RaiseChanged();
            return true;
        }

        /// <summary>
        /// Lowers the bet until it is affordable. If even the smallest bet is too expensive the
        /// smallest bet stays selected (the session then reports that the game is over).
        /// </summary>
        public void ClampToAffordable(int credits)
        {
            int before = _index;
            while (_index > 0 && _bets[_index] > credits) _index--;
            if (_index != before) RaiseChanged();
        }

        public int LowestBet
        {
            get { return _bets[0]; }
        }

        private void RaiseChanged()
        {
            var handler = Changed;
            if (handler != null) handler(Current);
        }
    }
}
