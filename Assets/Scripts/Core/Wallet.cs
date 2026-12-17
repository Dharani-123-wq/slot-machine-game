using System;

namespace SlotGame.Core
{
    /// <summary>The player's credit balance. All changes go through here and raise <see cref="Changed"/>.</summary>
    public sealed class Wallet
    {
        public Wallet(int startingCredits)
        {
            if (startingCredits < 0) throw new ArgumentOutOfRangeException(nameof(startingCredits));
            Credits = startingCredits;
        }

        /// <summary>Raised after every change with the new balance (the UI listens to this).</summary>
        public event Action<int> Changed;

        public int Credits { get; private set; }

        public bool CanAfford(int amount)
        {
            return amount >= 0 && Credits >= amount;
        }

        /// <summary>Removes <paramref name="amount"/> credits. Returns false (and changes nothing) if the balance is too low.</summary>
        public bool TrySpend(int amount)
        {
            if (!CanAfford(amount)) return false;
            Set(Credits - amount);
            return true;
        }

        public void Add(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Use TrySpend to remove credits.");
            Set(checked(Credits + amount));
        }

        /// <summary>Replaces the balance, e.g. when restarting the game or loading a saved value.</summary>
        public void Reset(int credits)
        {
            if (credits < 0) throw new ArgumentOutOfRangeException(nameof(credits));
            Set(credits);
        }

        private void Set(int value)
        {
            Credits = value;
            var handler = Changed;
            if (handler != null) handler(Credits);
        }
    }
}
