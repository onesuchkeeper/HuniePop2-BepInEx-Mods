using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo;

namespace Hp2BaseMod;

[Expansion(typeof(GirlPairDefinition), HasModId = true)]
public partial class ExpandedGirlPairDefinition
{
    [HarmonyPatch(typeof(GirlPairDefinition))]
    private static class Patch
    {
        [HarmonyPatch(nameof(GirlPairDefinition.HasGirlDef))]
        [HarmonyPrefix]
        private static bool HasGirlDef(GirlPairDefinition __instance, GirlDefinition girlDefinition, ref bool __result)
        {
            __result = ExpandedGirlPairDefinition.Get(__instance).ContainsGirl(girlDefinition);
            return false;
        }
    }

    /// <summary>
    /// Maps a pair's id to its style info.
    /// </summary>
    public PairStyleInfo PairStyle;

    /// <summary>
    /// Optional custom UI provider controlling how this pairing renders in UI slots and bars.
    /// </summary>
    public IGirlPairUiProvider UiProvider;

    /// <summary>
    /// Optional pool of sex date locations for this pairing. When non-empty, sex dates can pick from this pool
    /// instead of only <see cref="GirlPairDefinition.sexLocationDefinition"/>.
    /// </summary>
    public List<LocationDefinition> SexLocationPool = new();

    /// <summary>
    /// Custom default failure cutscene
    /// </summary>
    public RelativeId CutsceneNormalFailureId = RelativeId.Default;

    /// <summary>
    /// Custom default success cutscene
    /// </summary>
    public RelativeId CutsceneNormalSuccessId = RelativeId.Default;

    /// <summary>
    /// Custom compatible success cutscene
    /// </summary>
    public RelativeId CutsceneNormalCompatibleSuccessId = RelativeId.Default;

    /// <summary>
    /// Custom attracted success cutscene
    /// </summary>
    public RelativeId CutsceneNormalAttractedSuccessId = RelativeId.Default;

    /// <summary>
    /// Custom bonus new round cutscene
    /// </summary>
    public RelativeId CutsceneNormalBonusNewRoundId = RelativeId.Default;

    /// <summary>
    /// Custom bonus new round cutscene
    /// </summary>
    public RelativeId CutsceneNormalBonusSuccessId = RelativeId.Default;

    private List<GirlDefinition> _explicitGirls;
    private List<GirlDefinition> _explicitGirlsReversed;
    private readonly List<GirlDefinition> _fallbackGirls = new(2);
    private GirlDefinition _cachedGirlOne;
    private GirlDefinition _cachedGirlTwo;

    /// <summary>
    /// Explicitly sets the ordered list of girls involved in this pairing (supports 0, 1, 2, or N girls).
    /// Pass null to fall back to <see cref="GirlPairDefinition.girlDefinitionOne"/> and <see cref="GirlPairDefinition.girlDefinitionTwo"/>.
    /// </summary>
    public void SetGirls(IEnumerable<GirlDefinition> girls)
    {
        if (girls == null)
        {
            _explicitGirls = null;
            _explicitGirlsReversed = null;
            return;
        }

        _explicitGirls = girls.Where(x => !ReferenceEquals(x, null)).ToList();
        _explicitGirlsReversed = new List<GirlDefinition>(_explicitGirls);
        _explicitGirlsReversed.Reverse();
    }

    /// <summary>
    /// Returns the ordered list of girls involved in this pairing.
    /// </summary>
    public IReadOnlyList<GirlDefinition> GetGirls(bool sidesFlipped = false)
    {
        if (_explicitGirls != null)
        {
            return sidesFlipped ? _explicitGirlsReversed : _explicitGirls;
        }

        var one = _core.girlDefinitionOne;
        var two = _core.girlDefinitionTwo;
        if (!ReferenceEquals(one, _cachedGirlOne)
            || !ReferenceEquals(two, _cachedGirlTwo)
            || (_fallbackGirls.Count == 0 && (!ReferenceEquals(one, null) || !ReferenceEquals(two, null))))
        {
            _cachedGirlOne = one;
            _cachedGirlTwo = two;
            _fallbackGirls.Clear();
            if (!ReferenceEquals(one, null)) _fallbackGirls.Add(one);
            if (!ReferenceEquals(two, null) && !ReferenceEquals(two, one)) _fallbackGirls.Add(two);
        }

        if (!sidesFlipped || _fallbackGirls.Count <= 1)
        {
            return _fallbackGirls;
        }

        // 2-girl reversed list without mutating cached order
        return new[] { _fallbackGirls[1], _fallbackGirls[0] };
    }

    /// <summary>
    /// Returns true if <paramref name="girlDefinition"/> is involved in this pairing.
    /// </summary>
    public bool ContainsGirl(GirlDefinition girlDefinition)
    {
        if (ReferenceEquals(girlDefinition, null)) return false;

        var girls = GetGirls();
        for (var i = 0; i < girls.Count; i++)
        {
            if (ReferenceEquals(girls[i], girlDefinition) || girls[i] == girlDefinition) return true;
        }

        return false;
    }

    /// <summary>
    /// Gets the pairing's display names, respecting <see cref="UiProvider"/> if present and otherwise joining all involved girls.
    /// </summary>
    public string GetNames(bool sidesFlipped, string separator = " & ")
    {
        var custom = UiProvider?.GetDisplayNames(_core, sidesFlipped);
        if (custom != null) return custom;

        var girls = GetGirls(sidesFlipped);
        if (girls.Count == 0) return string.Empty;
        if (girls.Count == 1) return girls[0].girlName;

        return string.Join(separator, girls.Select(x => x.girlName));
    }

    /// <summary>
    /// Selects a sex location for this pairing from <see cref="SexLocationPool"/>, falling back to <see cref="GirlPairDefinition.sexLocationDefinition"/>.
    /// </summary>
    public LocationDefinition GetSexLocation(Func<LocationDefinition, bool> predicate = null)
    {
        if (SexLocationPool != null && SexLocationPool.Count > 0)
        {
            var candidates = predicate == null
                ? SexLocationPool.Where(x => !ReferenceEquals(x, null)).ToList()
                : SexLocationPool.Where(x => !ReferenceEquals(x, null) && predicate(x)).ToList();

            if (candidates.Count == 1)
            {
                return candidates[0];
            }

            if (candidates.Count > 1)
            {
                return candidates.GetRandom();
            }
        }

        var fallback = _core.sexLocationDefinition;
        return !ReferenceEquals(fallback, null) && (predicate == null || predicate(fallback))
            ? fallback
            : null;
    }

    /// <summary>
    /// Returns true if <paramref name="location"/> is a valid sex location for this pairing (either <see cref="GirlPairDefinition.sexLocationDefinition"/> or in <see cref="SexLocationPool"/>).
    /// </summary>
    public bool IsSexLocation(LocationDefinition location)
    {
        if (ReferenceEquals(location, null)) return false;
        if (ReferenceEquals(location, _core.sexLocationDefinition) || location == _core.sexLocationDefinition) return true;
        return SexLocationPool != null && SexLocationPool.Any(x => ReferenceEquals(x, location) || x == location);
    }
}
