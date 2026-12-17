using System;
using System.Collections.Generic;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Designer-facing settings (a ScriptableObject asset, see Assets/Data/SlotGameConfig.asset).
    /// Everything a designer may want to tune - symbols, reel composition, pay table, bets and the
    /// feel of the reel animation - lives here, so no gameplay value is hard-coded in a MonoBehaviour.
    /// <see cref="BuildRules"/> converts the data into the engine-free <see cref="SlotRules"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "SlotGameConfig", menuName = "Slot Game/Game Config")]
    public sealed class SlotGameConfig : ScriptableObject
    {
        [Serializable]
        public sealed class SymbolEntry
        {
            public SymbolType symbol;
            public Sprite sprite;

            [Tooltip("How many of the strip's stops show this symbol. More stops = more frequent.")]
            [Min(0)] public int stopsOnReel = 1;

            [Tooltip("Credits won per credit bet when all reels show this symbol. 0 = never pays.")]
            [Min(0)] public int payoutMultiplier;
        }

        [Header("Economy")]
        [Min(1)] public int startingCredits = 1000;
        public int[] betOptions = { 10, 50, 100 };

        [Header("Symbols, reel composition and pay table")]
        public SymbolEntry[] symbols = new SymbolEntry[0];

        [Header("Reel animation (all distances are in symbol cells, speeds in cells / second)")]
        [Tooltip("Top speed of a spinning reel.")]
        [Min(1f)] public float cruiseSpeed = 11f;

        [Tooltip("Seconds a reel needs to reach its top speed after the lever is pulled.")]
        [Min(0.01f)] public float accelerationTime = 0.35f;

        [Tooltip("Symbols that scroll by while a reel slows down to its final stop (minimum 3).")]
        [Min(3)] public int decelerationCells = 4;

        [Tooltip("How far (in cells) a reel overshoots its stop before springing back - the 'bounce'.")]
        [Range(0f, 0.4f)] public float overshoot = 0.14f;

        [Tooltip("Seconds the spring-back takes.")]
        [Min(0.01f)] public float settleTime = 0.16f;

        [Header("Spin timing (seconds)")]
        [Tooltip("Time all reels spin before the first one starts to stop.")]
        public float firstReelStopDelay = 0.9f;

        [Tooltip("Gap between one reel starting to stop and the next.")]
        public float reelStopInterval = 0.45f;

        [Tooltip("Extra suspense before the last reel stops when the first two reels already match.")]
        public float anticipationDelay = 1.2f;

        public Sprite GetSprite(SymbolType symbol)
        {
            foreach (SymbolEntry entry in symbols)
            {
                if (entry.symbol == symbol) return entry.sprite;
            }

            Debug.LogWarning("SlotGameConfig has no sprite for symbol " + symbol, this);
            return null;
        }

        /// <summary>Converts the serialized data into the pure-C# rules used by the game logic.</summary>
        public SlotRules BuildRules()
        {
            var stops = new Dictionary<SymbolType, int>();
            var pays = new Dictionary<SymbolType, int>();

            foreach (SymbolEntry entry in symbols)
            {
                if (entry.stopsOnReel > 0) stops[entry.symbol] = entry.stopsOnReel;
                if (entry.payoutMultiplier > 0) pays[entry.symbol] = entry.payoutMultiplier;
            }

            return new SlotRules(startingCredits, betOptions, stops, new PayTable(pays));
        }
    }
}
