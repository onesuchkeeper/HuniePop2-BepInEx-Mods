using System;
using System.Collections.Generic;
using DataLoader.CustomDate;
using Hp2BaseMod;
using UnityEngine;
using Xunit;

namespace DataLoader.Tests;

public class CustomDateTests
{
    private static GirlDefinition MakeGirl(string name, int baggageCount = 0, bool special = false)
    {
        var girl = (GirlDefinition)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(GirlDefinition));
        girl.girlName = name;
        girl.specialCharacter = special;
        girl.baggageItemDefs = new List<ItemDefinition>();
        for (int i = 0; i < baggageCount; i++)
        {
            var ail = (AilmentDefinition)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(AilmentDefinition));
            var item = (ItemDefinition)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(ItemDefinition));
            item.itemName = $"{name}_Baggage_{i}";
            item.ailmentDefinition = ail;
            girl.baggageItemDefs.Add(item);
        }
        return girl;
    }

    private static GirlPairDefinition MakePair(GirlDefinition one, GirlDefinition two)
    {
        var pair = (GirlPairDefinition)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(GirlPairDefinition));
        pair.girlDefinitionOne = one;
        pair.girlDefinitionTwo = two;
        return pair;
    }

    private static LocationDefinition MakeLocation(string name, bool withBg = true)
    {
        var loc = (LocationDefinition)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(LocationDefinition));
        loc.locationName = name;
        loc.locationType = LocationType.DATE;
        loc.backgrounds = new List<Sprite>();
        if (withBg)
        {
            var sp = (Sprite)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Sprite));
            loc.backgrounds.Add(sp);
        }
        return loc;
    }

    [Fact]
    public void TryValidate_RespectsEachPuzzleInputRequirement()
    {
        var lola = MakeGirl("Lola");
        var jessie = MakeGirl("Jessie");
        var tiffany = MakeGirl("Tiffany");
        var pair = MakePair(lola, jessie);
        var loc = MakeLocation("Beach", withBg: true);

        // None
        var noneDesc = new PuzzleTypeDescriptor { Name = "Tutorial", InputRequirement = PuzzleInputRequirement.None };
        Assert.True(CustomDateSetupHelper.TryValidate(new PuzzleSetup { Location = loc }, noneDesc, out _));

        // SingleGirl
        var singleDesc = new PuzzleTypeDescriptor { Name = "Single Date", InputRequirement = PuzzleInputRequirement.SingleGirl };
        Assert.False(CustomDateSetupHelper.TryValidate(new PuzzleSetup { Location = loc }, singleDesc, out _));
        Assert.True(CustomDateSetupHelper.TryValidate(new PuzzleSetup { Location = loc, SingleGirl = lola }, singleDesc, out _));

        // Pair (also accepts any 2 girls without requiring GirlPairDefinition)
        var pairDesc = new PuzzleTypeDescriptor { Name = "Normal Date", InputRequirement = PuzzleInputRequirement.Pair };
        Assert.False(CustomDateSetupHelper.TryValidate(new PuzzleSetup { Location = loc }, pairDesc, out _));
        Assert.True(CustomDateSetupHelper.TryValidate(new PuzzleSetup { Location = loc, Pair = pair }, pairDesc, out _));
        Assert.True(CustomDateSetupHelper.TryValidate(new PuzzleSetup { Location = loc, LeftGirl = lola, RightGirl = tiffany }, pairDesc, out _));

        // TwoGirls
        var twoDesc = new PuzzleTypeDescriptor { Name = "Custom Date", InputRequirement = PuzzleInputRequirement.TwoGirls };
        Assert.False(CustomDateSetupHelper.TryValidate(new PuzzleSetup { Location = loc, LeftGirl = lola }, twoDesc, out _));
        Assert.True(CustomDateSetupHelper.TryValidate(new PuzzleSetup { Location = loc, LeftGirl = lola, RightGirl = tiffany }, twoDesc, out _));

        // ManyPairs (MinPairs = 2 for Boss)
        var bossDesc = new PuzzleTypeDescriptor { Name = "Boss", InputRequirement = PuzzleInputRequirement.ManyPairs, MinPairs = 2 };
        var bossSetup = new PuzzleSetup
        {
            Location = loc,
            Pairs = new List<PuzzlePairEntry>
            {
                new() { Pair = pair }
            }
        };
        Assert.False(CustomDateSetupHelper.TryValidate(bossSetup, bossDesc, out _));
        bossSetup.Pairs.Add(new PuzzlePairEntry { LeftGirl = tiffany, RightGirl = lola });
        Assert.True(CustomDateSetupHelper.TryValidate(bossSetup, bossDesc, out _));

        // GirlPool (MinGirls = 2 for Non-Stop)
        var poolDesc = new PuzzleTypeDescriptor { Name = "Non-Stop", InputRequirement = PuzzleInputRequirement.GirlPool, MinGirls = 2 };
        var poolSetup = new PuzzleSetup { Location = loc, GirlPool = new List<GirlDefinition> { lola, lola } };
        Assert.False(CustomDateSetupHelper.TryValidate(poolSetup, poolDesc, out _)); // Duplicate counts as 1 distinct girl
        poolSetup.GirlPool.Add(jessie);
        Assert.True(CustomDateSetupHelper.TryValidate(poolSetup, poolDesc, out _));
    }

    [Fact]
    public void CollectParticipatingCharacters_DeduplicatesAndLabelsManyPairs()
    {
        var lola = MakeGirl("Lola");
        var jessie = MakeGirl("Jessie");
        var tiffany = MakeGirl("Tiffany");
        var pair = MakePair(lola, jessie);

        var manyDesc = new PuzzleTypeDescriptor { Name = "Non-Stop", InputRequirement = PuzzleInputRequirement.ManyPairs };
        var setup = new PuzzleSetup
        {
            Pairs = new List<PuzzlePairEntry>
            {
                new() { Pair = pair },
                new() { LeftGirl = tiffany, RightGirl = lola }
            }
        };

        var chars = CustomDateSetupHelper.CollectParticipatingCharacters(setup, manyDesc);
        Assert.Equal(3, chars.Count);
        Assert.Same(lola, chars[0].girl);
        Assert.Equal("R1 L, R2 R", chars[0].roleHint);
        Assert.Same(jessie, chars[1].girl);
        Assert.Equal("R1 R", chars[1].roleHint);
        Assert.Same(tiffany, chars[2].girl);
        Assert.Equal("R2 L", chars[2].roleHint);
    }

    [Fact]
    public void ResolveDepartTarget_MapsSingleGirlToSinglePairWhenPresent()
    {
        var nobody = MakeGirl("Nobody", special: true);
        var lola = MakeGirl("Lola");
        var jessie = MakeGirl("Jessie");
        var normalPair = MakePair(lola, jessie);
        var singlePair = MakePair(nobody, lola);

        var singleDesc = new PuzzleTypeDescriptor { Name = "Single Date", InputRequirement = PuzzleInputRequirement.SingleGirl };
        var setup = new PuzzleSetup { SingleGirl = lola };

        CustomDateSetupHelper.ResolveDepartTarget(
            setup,
            singleDesc,
            new[] { normalPair, singlePair },
            out var departPair,
            out var flipped);

        Assert.Same(singlePair, departPair);
        Assert.False(flipped);
    }

    [Fact]
    public void ResolveDepartTarget_TwoGirlsWithoutPair_UsesNullPair_AndWithMatchingPairUsesPair()
    {
        var lola = MakeGirl("Lola");
        var jessie = MakeGirl("Jessie");
        var tiffany = MakeGirl("Tiffany");
        var pair = MakePair(lola, jessie);
        var desc = new PuzzleTypeDescriptor { Name = "Normal Date", InputRequirement = PuzzleInputRequirement.TwoGirls };

        var noPairSetup = new PuzzleSetup { LeftGirl = lola, RightGirl = tiffany };
        CustomDateSetupHelper.ResolveDepartTarget(noPairSetup, desc, new[] { pair }, out var dPair1, out _);
        Assert.Null(dPair1);

        var matchedSetup = new PuzzleSetup { LeftGirl = lola, RightGirl = jessie, Pair = pair };
        CustomDateSetupHelper.ResolveDepartTarget(matchedSetup, desc, new[] { pair }, out var dPair2, out var dFlip2);
        Assert.Same(pair, dPair2);
        Assert.False(dFlip2);
    }

    [Fact]
    public void GetCutsceneSlotsForType_IncludesAllEnumSlotsAndPrioritizesRelevantOnes()
    {
        var allValues = (PuzzleCutsceneSlot[])Enum.GetValues(typeof(PuzzleCutsceneSlot));
        var tutSlots = CustomDateSetupHelper.GetCutsceneSlotsForType(PuzzleStateId.Tutorial);
        var normalSlots = CustomDateSetupHelper.GetCutsceneSlotsForType(PuzzleStateId.Normal);

        Assert.Equal(allValues.Length, tutSlots.Count);
        Assert.Equal(allValues.Length, normalSlots.Count);
        Assert.Equal(PuzzleCutsceneSlot.Intro, tutSlots[0]);
        Assert.Equal(PuzzleCutsceneSlot.TutorialDate, tutSlots[1]);
        Assert.Equal(PuzzleCutsceneSlot.Intro, normalSlots[0]);
        Assert.Equal(PuzzleCutsceneSlot.Success, normalSlots[1]);
    }

    [Fact]
    public void ResolveAilmentDefinitions_HandlesAllModesAndDifficulties()
    {
        var girl = MakeGirl("Tiffany", baggageCount: 3);
        var learned = new List<int> { 0, 2 };
        var extraAilment = (AilmentDefinition)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(AilmentDefinition));

        // None
        var none = PuzzleSetup.ResolveAilmentDefinitions(
            girl, learned, 1,
            new PuzzleCharacterSetup { BaggageMode = PuzzleBaggageMode.None },
            SettingDifficulty.HARD);
        Assert.Empty(none);

        // Specific (item + extra ailment)
        var specific = PuzzleSetup.ResolveAilmentDefinitions(
            girl, learned, 0,
            new PuzzleCharacterSetup
            {
                BaggageMode = PuzzleBaggageMode.Specific,
                SpecificBaggageItems = new List<ItemDefinition> { girl.baggageItemDefs[1] },
                SpecificAilments = new List<AilmentDefinition> { extraAilment }
            },
            SettingDifficulty.EASY);
        Assert.Equal(2, specific.Count);
        Assert.Same(girl.baggageItemDefs[1].ailmentDefinition, specific[0]);
        Assert.Same(extraAilment, specific[1]);

        // AllGirlBaggage
        var all = PuzzleSetup.ResolveAilmentDefinitions(
            girl, learned, 0,
            new PuzzleCharacterSetup { BaggageMode = PuzzleBaggageMode.AllGirlBaggage },
            SettingDifficulty.EASY);
        Assert.Equal(3, all.Count);

        // Default - Easy => empty
        var defEasy = PuzzleSetup.ResolveAilmentDefinitions(
            girl, learned, 1,
            new PuzzleCharacterSetup { BaggageMode = PuzzleBaggageMode.Default },
            SettingDifficulty.EASY);
        Assert.Empty(defEasy);

        // Default - Normal => activeBaggageIndex entry
        var defNormal = PuzzleSetup.ResolveAilmentDefinitions(
            girl, learned, 1,
            new PuzzleCharacterSetup { BaggageMode = PuzzleBaggageMode.Default },
            SettingDifficulty.NORMAL);
        Assert.Single(defNormal);
        Assert.Same(girl.baggageItemDefs[2].ailmentDefinition, defNormal[0]);

        // Default - Hard => all learned baggages
        var defHard = PuzzleSetup.ResolveAilmentDefinitions(
            girl, learned, 0,
            new PuzzleCharacterSetup { BaggageMode = PuzzleBaggageMode.Default },
            SettingDifficulty.HARD);
        Assert.Equal(2, defHard.Count);
        Assert.Same(girl.baggageItemDefs[0].ailmentDefinition, defHard[0]);
        Assert.Same(girl.baggageItemDefs[2].ailmentDefinition, defHard[1]);
    }

    [Fact]
    public void HubCustomDateOptionHandler_RespectsDeveloperUiVisibility()
    {
        var prevOverride = Plugin.DeveloperUiHiddenOverride;
        try
        {
            Plugin.DeveloperUiHiddenOverride = null;
            Assert.False(Plugin.IsDeveloperUiHidden);

            var visibleArgs = new PopulateHubOptionsArgs();
            HubCustomDateOptionHandler.OnPopulateHubOptions(visibleArgs);
            Assert.Single(visibleArgs.Options);
            Assert.Equal("Custom Date", visibleArgs.Options[0].Label);

            Plugin.DeveloperUiHiddenOverride = true;
            Assert.True(Plugin.IsDeveloperUiHidden);

            var hiddenArgs = new PopulateHubOptionsArgs();
            HubCustomDateOptionHandler.OnPopulateHubOptions(hiddenArgs);
            Assert.Empty(hiddenArgs.Options);

            Plugin.DeveloperUiHiddenOverride = false;
            var shownAgainArgs = new PopulateHubOptionsArgs();
            HubCustomDateOptionHandler.OnPopulateHubOptions(shownAgainArgs);
            Assert.Single(shownAgainArgs.Options);
        }
        finally
        {
            Plugin.DeveloperUiHiddenOverride = prevOverride;
        }
    }
}
