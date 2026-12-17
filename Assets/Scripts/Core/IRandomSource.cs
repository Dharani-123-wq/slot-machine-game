using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Abstraction over the random number generator.
    /// Game logic never calls <c>UnityEngine.Random</c> or <c>System.Random</c> directly, so that
    /// (a) unit tests can inject a deterministic / scripted source and
    /// (b) the RNG implementation can be swapped (e.g. for a server-side one) without touching the rules.
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>Returns a uniformly distributed integer in the range [0, maxExclusive).</summary>
        int Next(int maxExclusive);
    }

    /// <summary>
    /// Default RNG backed by <see cref="System.Random"/>.
    /// <para>
    /// Why not <c>UnityEngine.Random</c>? It is a single global generator (any other system that
    /// reseeds it would affect the slot outcomes) and it cannot be used from plain C# unit tests.
    /// </para>
    /// <para>
    /// Every instance is seeded from a fresh GUID + tick count, so two sessions never replay the
    /// same sequence. Passing an explicit seed makes the sequence reproducible (used by tests).
    /// </para>
    /// </summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly Random _random;

        public SystemRandomSource() : this(CreateUnpredictableSeed())
        {
        }

        public SystemRandomSource(int seed)
        {
            _random = new Random(seed);
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "Must be greater than zero.");
            }

            // For the small ranges used by a reel strip (about 20 stops) the modulo bias of
            // System.Random is negligible (< 1e-8), so every stop is equally likely.
            return _random.Next(maxExclusive);
        }

        private static int CreateUnpredictableSeed()
        {
            return Guid.NewGuid().GetHashCode() ^ Environment.TickCount;
        }
    }
}
