// Hp2BaseMod 2026, By OneSuchKeeper

namespace Hp2BaseMod;

/// <summary>
/// Declares the participant inputs a registered puzzle type expects when configured or launched.
/// </summary>
public enum PuzzleInputRequirement
{
    /// <summary>No girl or pair inputs required (for example, a scripted puzzle).</summary>
    None,

    /// <summary>Requires 1 character (for example, Single Date).</summary>
    SingleGirl,

    /// <summary>Requires 1 girl pair (for example, Normal Date).</summary>
    Pair,

    /// <summary>Requires any 2 characters (for example, Custom Date).</summary>
    TwoGirls,

    /// <summary>Requires an ordered list of pairs or custom 2-character matchups (for example, Boss).</summary>
    ManyPairs,

    /// <summary>Selects a pool of 2 or more characters from which endless pairings are drawn (for example, Non-Stop).</summary>
    GirlPool
}

/// <summary>
/// Metadata describing a registered puzzle type (<see cref="IPuzzleStateFactory"/>).
/// </summary>
public sealed class PuzzleTypeDescriptor
{
    public RelativeId Id { get; internal set; }

    public string Name { get; set; }

    public string Description { get; set; }

    public PuzzleInputRequirement InputRequirement { get; set; } = PuzzleInputRequirement.Pair;

    /// <summary>
    /// Minimum number of pairs when <see cref="InputRequirement"/> is <see cref="PuzzleInputRequirement.ManyPairs"/>.
    /// </summary>
    public int MinPairs { get; set; } = 1;

    /// <summary>
    /// Optional maximum number of pairs when <see cref="InputRequirement"/> is <see cref="PuzzleInputRequirement.ManyPairs"/> (0 = unlimited).
    /// </summary>
    public int MaxPairs { get; set; } = 0;

    /// <summary>
    /// Minimum number of characters when <see cref="InputRequirement"/> is <see cref="PuzzleInputRequirement.GirlPool"/>.
    /// </summary>
    public int MinGirls { get; set; } = 2;

    /// <summary>
    /// Optional maximum number of characters when <see cref="InputRequirement"/> is <see cref="PuzzleInputRequirement.GirlPool"/> (0 = unlimited).
    /// </summary>
    public int MaxGirls { get; set; } = 0;

    /// <summary>Whether per-character baggage selection applies to this puzzle type.</summary>
    public bool SupportsBaggage { get; set; } = true;

    /// <summary>Whether per-character date gift inventory selection applies to this puzzle type.</summary>
    public bool SupportsInventoryItems { get; set; } = true;

    /// <summary>Whether relationship status selection applies to this puzzle type.</summary>
    public bool SupportsRelationshipStatus { get; set; } = true;

    /// <summary>Whether puzzle grid dimensions (columns/rows) can be customized for this puzzle type.</summary>
    public bool SupportsGridSize { get; set; } = true;

    /// <summary>Whether this puzzle type should appear in custom puzzle selection menus.</summary>
    public bool ShowInCustomMenu { get; set; } = true;
}
