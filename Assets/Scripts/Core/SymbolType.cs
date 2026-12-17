namespace SlotGame.Core
{
    /// <summary>
    /// Every symbol that can appear on a reel.
    /// The numeric values are stable on purpose: they are serialized by the
    /// <c>SlotGameConfig</c> ScriptableObject, so do not re-order existing entries.
    /// </summary>
    public enum SymbolType
    {
        Seven = 0,
        Cherry = 1,
        Bell = 2,
        Bar = 3
    }
}
