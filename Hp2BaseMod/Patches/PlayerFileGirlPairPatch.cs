using HarmonyLib;

namespace Hp2BaseMod;

[HarmonyPatch(typeof(PlayerFileGirlPair))]
internal static class PlayerFileGirlPairPatch
{
    [HarmonyPatch(nameof(PlayerFileGirlPair.RelationshipLevelUp))]
    [HarmonyPrefix]
    private static bool RelationshipLevelUp_Prefix(PlayerFileGirlPair __instance)
    {
        var pairDef = __instance.girlPairDefinition;
        if (pairDef == null) return true;

        // Vanilla RelationshipLevelUp expects both girlDefinitionOne and girlDefinitionTwo to be populated.
        // For pairings with fewer than 2 girls (e.g. 0 or 1 girl via ExpandedGirlPairDefinition.SetGirls),
        // handle level progression without dereferencing missing slots.
        if (pairDef.girlDefinitionOne != null && pairDef.girlDefinitionTwo != null)
        {
            return true;
        }

        if (pairDef.specialPair) return false;

        switch (__instance.relationshipType)
        {
            case GirlPairRelationshipType.UNKNOWN:
                __instance.relationshipType = pairDef.introductionPair
                    ? GirlPairRelationshipType.ATTRACTED
                    : GirlPairRelationshipType.COMPATIBLE;
                break;
            case GirlPairRelationshipType.COMPATIBLE:
                __instance.relationshipType = GirlPairRelationshipType.ATTRACTED;
                break;
            case GirlPairRelationshipType.ATTRACTED:
                __instance.relationshipType = GirlPairRelationshipType.LOVERS;
                break;
        }

        return false;
    }
}
