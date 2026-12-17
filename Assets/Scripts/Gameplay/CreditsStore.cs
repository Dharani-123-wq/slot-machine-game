using UnityEngine;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Persists the player's balance between visits (PlayerPrefs; on WebGL this is browser storage).
    /// Only the balance is stored - never a half-finished spin - so closing the tab mid-spin is simply
    /// treated as if that spin never happened.
    /// </summary>
    public static class CreditsStore
    {
        private const string Key = "SlotGame.Credits";

        /// <summary>The saved balance, or <paramref name="fallback"/> when nothing valid is stored.</summary>
        public static int Load(int fallback)
        {
            int saved = PlayerPrefs.GetInt(Key, -1);
            return saved >= 0 ? saved : fallback;
        }

        public static void Save(int credits)
        {
            PlayerPrefs.SetInt(Key, credits);
            PlayerPrefs.Save();
        }
    }
}
