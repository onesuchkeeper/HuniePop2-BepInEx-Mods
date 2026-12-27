using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using Hp2BaseMod.Extension;

namespace DataLoader.CustomDate;

/// <summary>
/// Validation and participant/setup builder helpers for launching any registered
/// <see cref="PuzzleTypeDescriptor"/> from <see cref="CustomDateOverlay"/>.
/// </summary>
public static class CustomDateSetupHelper
{
    public static bool TryValidate(PuzzleSetup setup, PuzzleTypeDescriptor descriptor, out string error)
    {
        if (setup == null)
        {
            error = "Missing puzzle setup.";
            return false;
        }

        if (ReferenceEquals(setup.Location, null))
        {
            error = "Select a date location.";
            return false;
        }

        if (setup.Location.backgrounds == null || setup.Location.backgrounds.Count == 0)
        {
            error = $"Location '{setup.Location.locationName}' has no background sprites.";
            return false;
        }

        var req = descriptor?.InputRequirement ?? PuzzleInputRequirement.TwoGirls;
        switch (req)
        {
            case PuzzleInputRequirement.None:
                break;

            case PuzzleInputRequirement.SingleGirl:
                if (ReferenceEquals(setup.SingleGirl, null))
                {
                    error = "Select a character for this puzzle type.";
                    return false;
                }
                break;

            case PuzzleInputRequirement.Pair:
            case PuzzleInputRequirement.TwoGirls:
                var left = setup.LeftGirl;
                var right = setup.RightGirl;
                if ((ReferenceEquals(left, null) || ReferenceEquals(right, null)) && !ReferenceEquals(setup.Pair, null))
                {
                    PuzzleSetup.ResolveGirlsFromPair(setup.Pair, setup.SidesFlipped, out var pLeft, out var pRight);
                    left ??= pLeft;
                    right ??= pRight;
                }

                if (ReferenceEquals(left, null) || ReferenceEquals(right, null))
                {
                    error = "Select both Left and Right characters (or pick by pair).";
                    return false;
                }
                break;

            case PuzzleInputRequirement.ManyPairs:
                var pairs = setup.Pairs;
                var minPairs = Math.Max(1, descriptor?.MinPairs ?? 1);
                var maxPairs = descriptor?.MaxPairs ?? 0;

                if (pairs == null || pairs.Count < minPairs)
                {
                    error = $"Add at least {minPairs} pair(s) for '{descriptor?.Name ?? "this puzzle type"}'.";
                    return false;
                }

                if (maxPairs > 0 && pairs.Count > maxPairs)
                {
                    error = $"At most {maxPairs} pair(s) are allowed for '{descriptor?.Name ?? "this puzzle type"}'.";
                    return false;
                }

                for (int i = 0; i < pairs.Count; i++)
                {
                    var entry = pairs[i];
                    if (entry == null)
                    {
                        error = $"Pair #{i + 1} is empty.";
                        return false;
                    }

                    entry.ResolveGirls(out var eLeft, out var eRight);
                    if (ReferenceEquals(eLeft, null) || ReferenceEquals(eRight, null))
                    {
                        error = $"Pair #{i + 1} is missing Left or Right character.";
                        return false;
                    }
                }
                break;

            case PuzzleInputRequirement.GirlPool:
                var distinctCount = setup.GirlPool == null
                    ? 0
                    : setup.GirlPool.Where(g => !ReferenceEquals(g, null)).Distinct().Count();
                var minGirls = Math.Max(2, descriptor?.MinGirls ?? 2);
                var maxGirls = descriptor?.MaxGirls ?? 0;

                if (distinctCount < minGirls)
                {
                    error = $"Select at least {minGirls} distinct characters in the pool for '{descriptor?.Name ?? "this puzzle type"}'.";
                    return false;
                }

                if (maxGirls > 0 && distinctCount > maxGirls)
                {
                    error = $"At most {maxGirls} characters are allowed in the pool for '{descriptor?.Name ?? "this puzzle type"}'.";
                    return false;
                }
                break;
        }

        error = null;
        return true;
    }

    public static void ResolveDepartTarget(
        PuzzleSetup setup,
        PuzzleTypeDescriptor descriptor,
        IReadOnlyList<GirlPairDefinition> allPairs,
        out GirlPairDefinition departPair,
        out bool departSidesFlipped)
    {
        departPair = null;
        departSidesFlipped = false;

        if (setup == null) return;

        var req = descriptor?.InputRequirement ?? PuzzleInputRequirement.TwoGirls;
        switch (req)
        {
            case PuzzleInputRequirement.Pair:
            case PuzzleInputRequirement.TwoGirls:
                if (!ReferenceEquals(setup.Pair, null))
                {
                    PuzzleSetup.ResolveGirlsFromPair(setup.Pair, setup.SidesFlipped, out var pLeft, out var pRight);
                    if ((ReferenceEquals(setup.LeftGirl, null) || ReferenceEquals(setup.LeftGirl, pLeft))
                        && (ReferenceEquals(setup.RightGirl, null) || ReferenceEquals(setup.RightGirl, pRight)))
                    {
                        departPair = setup.Pair;
                        departSidesFlipped = setup.SidesFlipped;
                    }
                }
                break;

            case PuzzleInputRequirement.SingleGirl:
                if (!ReferenceEquals(setup.SingleGirl, null) && allPairs != null)
                {
                    departPair = allPairs.FirstOrDefault(p =>
                        !ReferenceEquals(p, null)
                        && !ReferenceEquals(p.girlDefinitionOne, null)
                        && p.girlDefinitionOne.specialCharacter
                        && ReferenceEquals(p.girlDefinitionTwo, setup.SingleGirl));
                }
                break;

            case PuzzleInputRequirement.None:
                if (setup.PuzzleTypeId == PuzzleStateId.Tutorial && allPairs != null)
                {
                    // Tutorial always forces the Lola & Kyu pairing.
                    var lola = ModInterface.GameData?.GetGirl(GirlId.Lola);
                    var kyu = ModInterface.GameData?.GetGirl(GirlId.Kyu);
                    departPair = allPairs.FirstOrDefault(p =>
                        !ReferenceEquals(p, null)
                        && ((ReferenceEquals(p.girlDefinitionOne, lola) && ReferenceEquals(p.girlDefinitionTwo, kyu))
                            || (ReferenceEquals(p.girlDefinitionOne, kyu) && ReferenceEquals(p.girlDefinitionTwo, lola))))
                        ?? allPairs.FirstOrDefault(p =>
                            !ReferenceEquals(p, null)
                            && p.specialPair
                            && !ReferenceEquals(p.girlDefinitionOne, null)
                            && !ReferenceEquals(p.girlDefinitionTwo, null)
                            && (!p.girlDefinitionOne.specialCharacter || !p.girlDefinitionTwo.specialCharacter));
                    departSidesFlipped = departPair != null && departPair.introSidesFlipped;
                }
                break;

            case PuzzleInputRequirement.ManyPairs:
            case PuzzleInputRequirement.GirlPool:
            default:
                departPair = null;
                departSidesFlipped = false;
                break;
        }
    }

    public static IReadOnlyList<PuzzleCutsceneSlot> GetCutsceneSlotsForType(RelativeId puzzleTypeId)
    {
        var all = (PuzzleCutsceneSlot[])Enum.GetValues(typeof(PuzzleCutsceneSlot));
        var priority = new List<PuzzleCutsceneSlot> { PuzzleCutsceneSlot.Intro };

        if (puzzleTypeId == PuzzleStateId.Tutorial)
        {
            priority.Add(PuzzleCutsceneSlot.TutorialDate);
            priority.Add(PuzzleCutsceneSlot.AttractedSuccess);
            priority.Add(PuzzleCutsceneSlot.BonusNewRound);
            priority.Add(PuzzleCutsceneSlot.BonusSuccess);
            priority.Add(PuzzleCutsceneSlot.Success);
            priority.Add(PuzzleCutsceneSlot.Failure);
        }
        else if (puzzleTypeId == PuzzleStateId.Nonstop)
        {
            priority.Add(PuzzleCutsceneSlot.NonstopSuccess);
            priority.Add(PuzzleCutsceneSlot.NonstopNewRound);
            priority.Add(PuzzleCutsceneSlot.Success);
            priority.Add(PuzzleCutsceneSlot.Failure);
        }
        else if (puzzleTypeId == PuzzleStateId.Boss)
        {
            priority.Add(PuzzleCutsceneSlot.BossSuccess);
            priority.Add(PuzzleCutsceneSlot.BossNewRound);
            priority.Add(PuzzleCutsceneSlot.BossBonusNewRound);
            priority.Add(PuzzleCutsceneSlot.BossBonusSuccess);
            priority.Add(PuzzleCutsceneSlot.Failure);
        }
        else
        {
            priority.Add(PuzzleCutsceneSlot.Success);
            priority.Add(PuzzleCutsceneSlot.Failure);
            priority.Add(PuzzleCutsceneSlot.CompatibleSuccess);
            priority.Add(PuzzleCutsceneSlot.AttractedSuccess);
            priority.Add(PuzzleCutsceneSlot.BonusNewRound);
            priority.Add(PuzzleCutsceneSlot.BonusSuccess);
        }

        foreach (var slot in all)
        {
            if (!priority.Contains(slot)) priority.Add(slot);
        }

        return priority;
    }

    public static string GetCutsceneSlotLabel(PuzzleCutsceneSlot slot) => slot switch
    {
        PuzzleCutsceneSlot.Intro => "Intro Cutscene",
        PuzzleCutsceneSlot.Success => "Success Cutscene",
        PuzzleCutsceneSlot.CompatibleSuccess => "Compatible Level-Up",
        PuzzleCutsceneSlot.AttractedSuccess => "Attracted / Pre-Sex",
        PuzzleCutsceneSlot.BonusNewRound => "Bonus New Round",
        PuzzleCutsceneSlot.BonusSuccess => "Bonus Round Success",
        PuzzleCutsceneSlot.Failure => "Failure Cutscene",
        PuzzleCutsceneSlot.NonstopSuccess => "Non-Stop Success",
        PuzzleCutsceneSlot.NonstopNewRound => "Non-Stop New Round",
        PuzzleCutsceneSlot.BossSuccess => "Boss Round Success",
        PuzzleCutsceneSlot.BossNewRound => "Boss New Round",
        PuzzleCutsceneSlot.BossBonusNewRound => "Boss Bonus New Round",
        PuzzleCutsceneSlot.BossBonusSuccess => "Boss Bonus Success",
        PuzzleCutsceneSlot.TutorialDate => "Tutorial Scripted Date",
        _ => slot.ToString()
    };

    /// <summary>
    /// Collects the distinct participating characters in display order for the given setup and input requirement.
    /// </summary>
    public static List<(GirlDefinition girl, string roleHint)> CollectParticipatingCharacters(
        PuzzleSetup setup,
        PuzzleTypeDescriptor descriptor)
    {
        var list = new List<(GirlDefinition girl, string roleHint)>();
        if (setup == null) return list;

        var req = descriptor?.InputRequirement ?? PuzzleInputRequirement.TwoGirls;
        switch (req)
        {
            case PuzzleInputRequirement.SingleGirl:
                if (!ReferenceEquals(setup.SingleGirl, null))
                {
                    list.Add((setup.SingleGirl, "Date Character"));
                }
                break;

            case PuzzleInputRequirement.Pair:
            case PuzzleInputRequirement.TwoGirls:
                var left = setup.LeftGirl;
                var right = setup.RightGirl;
                if ((ReferenceEquals(left, null) || ReferenceEquals(right, null)) && !ReferenceEquals(setup.Pair, null))
                {
                    PuzzleSetup.ResolveGirlsFromPair(setup.Pair, setup.SidesFlipped, out var pLeft, out var pRight);
                    left ??= pLeft;
                    right ??= pRight;
                }
                if (!ReferenceEquals(left, null)) list.Add((left, "Left"));
                if (!ReferenceEquals(right, null) && !ReferenceEquals(right, left))
                {
                    list.Add((right, "Right"));
                }
                break;

            case PuzzleInputRequirement.ManyPairs:
                if (setup.Pairs != null)
                {
                    var rolesByGirl = new Dictionary<GirlDefinition, List<string>>();
                    var orderedGirls = new List<GirlDefinition>();

                    for (int i = 0; i < setup.Pairs.Count; i++)
                    {
                        var entry = setup.Pairs[i];
                        if (entry == null) continue;
                        entry.ResolveGirls(out var eLeft, out var eRight);

                        void AddRole(GirlDefinition g, string tag)
                        {
                            if (ReferenceEquals(g, null)) return;
                            if (!rolesByGirl.TryGetValue(g, out var tags))
                            {
                                tags = new List<string>();
                                rolesByGirl[g] = tags;
                                orderedGirls.Add(g);
                            }
                            tags.Add(tag);
                        }

                        AddRole(eLeft, $"R{i + 1} L");
                        AddRole(eRight, $"R{i + 1} R");
                    }

                    foreach (var g in orderedGirls)
                    {
                        list.Add((g, string.Join(", ", rolesByGirl[g])));
                    }
                }
                break;

            case PuzzleInputRequirement.GirlPool:
                if (setup.GirlPool != null)
                {
                    var seen = new HashSet<GirlDefinition>();
                    foreach (var g in setup.GirlPool)
                    {
                        if (!ReferenceEquals(g, null) && seen.Add(g))
                        {
                            list.Add((g, "Pool"));
                        }
                    }
                }
                break;
        }

        return list;
    }

    public static bool IsDateLocation(LocationDefinition loc)
    {
        if (ReferenceEquals(loc, null)) return false;
        if (ModInterface.Data != null)
        {
            var exp = loc.GetExpansion();
            if (exp != null)
            {
                return exp.AllowNormal || exp.AllowNonStop || loc.locationType == LocationType.DATE;
            }
        }
        return loc.locationType == LocationType.DATE;
    }

    public static IReadOnlyList<GirlOutfitSubDefinition> GetOutfitsForGirl(GirlDefinition girl)
    {
        if (ReferenceEquals(girl, null)) return Array.Empty<GirlOutfitSubDefinition>();
        try
        {
            var body = girl.GetExpansion()?.GetCurrentBody();
            if (body?.Outfits != null && body.Outfits.Count > 0) return body.Outfits;
        }
        catch
        {
            // Save state may not be initialized in tests.
        }

        if (ModInterface.Data != null)
        {
            var expBody = girl.GetExpansion()?.Bodies?.Values?.FirstOrDefault(b => b != null && b.Outfits?.Count > 0);
            if (expBody?.Outfits != null) return expBody.Outfits;
        }

        return (IReadOnlyList<GirlOutfitSubDefinition>)girl.outfits ?? Array.Empty<GirlOutfitSubDefinition>();
    }

    public static IReadOnlyList<GirlHairstyleSubDefinition> GetHairstylesForGirl(GirlDefinition girl)
    {
        if (ReferenceEquals(girl, null)) return Array.Empty<GirlHairstyleSubDefinition>();
        try
        {
            var body = girl.GetExpansion()?.GetCurrentBody();
            if (body?.Hairstyles != null && body.Hairstyles.Count > 0) return body.Hairstyles;
        }
        catch
        {
            // Save state may not be initialized in tests.
        }

        if (ModInterface.Data != null)
        {
            var expBody = girl.GetExpansion()?.Bodies?.Values?.FirstOrDefault(b => b != null && b.Hairstyles?.Count > 0);
            if (expBody?.Hairstyles != null) return expBody.Hairstyles;
        }

        return (IReadOnlyList<GirlHairstyleSubDefinition>)girl.hairstyles ?? Array.Empty<GirlHairstyleSubDefinition>();
    }
}
