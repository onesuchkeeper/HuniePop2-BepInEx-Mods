using Hp2BaseMod;

namespace SingleCore;

/// <summary>
/// Canonical <see cref="RelativeId"/> definitions owned by <c>SingleCore</c>.
/// </summary>
public static class SingleCoreIds
{
    /// <summary>
    /// Girl definitions registered by <c>SingleCore</c>.
    /// </summary>
    public static class Girls
    {
        /// <summary>
        /// The invisible placeholder girl placed in the inactive doll slot during solo dates.
        /// </summary>
        public static RelativeId EmptySlot => new(Plugin.ModId, 0);
    }

    /// <summary>
    /// Puzzle status girl states registered by <c>SingleCore</c>.
    /// </summary>
    public static class PuzzleStatusGirlStates
    {
        /// <summary>
        /// Temporary upset state used on solo dates so Broken Heart matches clear on the next completed move.
        /// </summary>
        public static RelativeId SingleUpset => new(Plugin.ModId, 0);
    }
}
