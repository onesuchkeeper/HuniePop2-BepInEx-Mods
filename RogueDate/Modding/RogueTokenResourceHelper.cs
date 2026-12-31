using Hp2BaseMod;

namespace RogueDate.Modding;

/// <summary>
/// Shared helper for mapping between base-game puzzle affection types/resources and <see cref="RelativeId"/>s.
/// </summary>
public static class RogueTokenResourceHelper
{
    /// <summary>
    /// Converts a <see cref="PuzzleAffectionType"/> to its <see cref="PuzzleAffectionId"/> <see cref="RelativeId"/>.
    /// </summary>
    public static RelativeId AffectionTypeToRelativeId(PuzzleAffectionType type) => type switch
    {
        PuzzleAffectionType.TALENT => PuzzleAffectionId.Talent,
        PuzzleAffectionType.FLIRTATION => PuzzleAffectionId.Flirtation,
        PuzzleAffectionType.ROMANCE => PuzzleAffectionId.Romance,
        PuzzleAffectionType.SEXUALITY => PuzzleAffectionId.Sexuality,
        _ => PuzzleAffectionId.Talent
    };

    /// <summary>
    /// Converts a <see cref="PuzzleAffectionId"/> <see cref="RelativeId"/> back to <see cref="PuzzleAffectionType"/>.
    /// </summary>
    public static PuzzleAffectionType RelativeIdToAffectionType(RelativeId id)
    {
        if (id == PuzzleAffectionId.Flirtation) return PuzzleAffectionType.FLIRTATION;
        if (id == PuzzleAffectionId.Romance) return PuzzleAffectionType.ROMANCE;
        if (id == PuzzleAffectionId.Sexuality) return PuzzleAffectionType.SEXUALITY;
        return PuzzleAffectionType.TALENT;
    }

    /// <summary>
    /// Attempts to map a standard affection puzzle resource ID to its <see cref="PuzzleAffectionId"/>.
    /// </summary>
    public static bool TryGetAffectionId(RelativeId resourceId, out RelativeId affectionId)
    {
        if (resourceId == PuzzleResourceId.AffectionTalent)
        {
            affectionId = PuzzleAffectionId.Talent;
            return true;
        }
        if (resourceId == PuzzleResourceId.AffectionFlirtation)
        {
            affectionId = PuzzleAffectionId.Flirtation;
            return true;
        }
        if (resourceId == PuzzleResourceId.AffectionRomance)
        {
            affectionId = PuzzleAffectionId.Romance;
            return true;
        }
        if (resourceId == PuzzleResourceId.AffectionSexuality)
        {
            affectionId = PuzzleAffectionId.Sexuality;
            return true;
        }

        affectionId = RelativeId.Default;
        return false;
    }

    /// <summary>
    /// Returns whether <paramref name="resourceId"/> represents a standard affection token or Rogue Date's Neutral Prism token.
    /// </summary>
    public static bool IsAffectionOrPrismResource(RelativeId resourceId)
        => TryGetAffectionId(resourceId, out _) || resourceId == Ids.PuzzleResources.NeutralAffection;
}
