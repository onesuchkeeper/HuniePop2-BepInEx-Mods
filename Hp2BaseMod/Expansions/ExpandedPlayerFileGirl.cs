using System.Collections.Generic;

namespace Hp2BaseMod;

/// <summary>
/// Expansion wrapper for <see cref="PlayerFileGirl"/> exposing private learned lists.
/// </summary>
[Expansion(typeof(PlayerFileGirl))]
public partial class ExpandedPlayerFileGirl
{
    internal List<int> LearnedBaggageInternal => _learnedBaggage;
    internal List<int> LearnedFavsInternal => _learnedFavs;
}
