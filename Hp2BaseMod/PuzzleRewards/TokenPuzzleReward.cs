// Hp2BaseMod 2026, By OneSuchKeeper

namespace Hp2BaseMod;

public class TokenPuzzleReward : IPuzzleReward
{
    public ExpandedTokenDefinition TokenDefinition { get; }

    public IPuzzleResource ResourceOverride { get; set; }

    public int ResourceValue { get; set; }

    public PuzzleStatusGirl Girl { get; }

    public bool ZeroedValue { get; set; }

    public bool Negative => ResourceValue < 0;

    public TokenDefinition ReplaceDefinition { get; set; }

    public bool ReplaceUpgraded { get; set; }

    public ItemDefinition FruitDefinition { get; set; }

    public int DisplayValue => ResourceValue;

    public TokenPuzzleReward(
        ExpandedTokenDefinition tokenDefinition,
        int resourceValue,
        PuzzleStatusGirl girl,
        IPuzzleResource resourceOverride = null)
    {
        TokenDefinition = tokenDefinition;
        ResourceValue = resourceValue;
        Girl = girl;
        ResourceOverride = resourceOverride;
    }

    public virtual void Apply(ExpandedUiPuzzleGrid puzzleGrid, ExpandedPuzzleStatus puzzleStatus)
        => (ResourceOverride ?? TokenDefinition.PuzzleResource).AddResourceValue(ResourceValue, puzzleStatus, Girl);

    public virtual (string splashText, string burstText) GetLabelText(bool bonusRound = false, bool shortVersion = false)
        => (ResourceOverride ?? TokenDefinition.PuzzleResource).GetLabelText(ResourceValue, bonusRound);
}
