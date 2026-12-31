using Hp2BaseMod;
using Hp2BaseMod.Serialization;
using RogueDate.Data;
using RogueDate.Ids;
using RogueDate.Systems;
using Xunit;

namespace RogueDate.Tests;

public class RogueSaveDataTests
{
    [Fact]
    public void SaveData_RoundTrip_RemapsAllRelativeIdsAcrossSourceChanges()
    {
        var writeResolver = new TestCatalogFactory.DictResolver(
            (0, "OSK.BepInEx.RogueDate"),
            (5, "OSK.BepInEx.HuniePopUltimate"),
            (7, "Author.RogueDateAddon"));

        var readResolver = new TestCatalogFactory.DictResolver(
            (0, "OSK.BepInEx.RogueDate"),
            (9, "OSK.BepInEx.HuniePopUltimate"),
            (14, "Author.RogueDateAddon"));

        var save = new RogueSaveData();
        var profile = save.GetOrCreateProfile(1);
        profile.IntroCutsceneSeen = true;
        profile.RunsCompleted = 2;
        profile.TryMarkChallengeCleared(new RelativeId(7, 1));
        profile.UnlockedPassiveGifts.Add(new RelativeId(0, 2));

        var catalog = TestCatalogFactory.CreateStandard(6);
        var run = RogueRunManager.StartNewRun(
            profile,
            catalog,
            new[] { Challenges.FourWings, new RelativeId(7, 1) },
            seed: 42);
        var celesteOldId = new RelativeId(5, 7);
        run.Girls.Add(new RogueGirlState
        {
            GirlId = celesteOldId,
            RelationshipLevel = 2,
            UnlockedSlots = 2
        });
        run.TryAwardWings(new RelativeId(-1, 1), celesteOldId);
        run.TryAddRelic(new RelativeId(7, 10));
        run.PendingRelicChoices.Add(new RelativeId(7, 11));
        run.PhaseId = new RelativeId(7, 20);
        run.CurrentOffers[0].SelectedDateTypeId = new RelativeId(7, 30);
        run.Shop.Stock[0].HandlerId = new RelativeId(7, 40);

        var json = DataSerializer.Serialize(save, writeResolver);
        var loaded = DataSerializer.Deserialize<RogueSaveData>(json, readResolver);
        loaded.Clean();

        var loadedProfile = loaded.GetOrCreateProfile(1);
        Assert.True(loadedProfile.IntroCutsceneSeen);
        Assert.Equal(2, loadedProfile.RunsCompleted);
        Assert.True(loadedProfile.HasClearedChallenge(new RelativeId(14, 1)));
        Assert.NotNull(loadedProfile.ActiveRun);

        var celesteNewId = new RelativeId(9, 7);
        Assert.NotNull(loadedProfile.ActiveRun.GetGirl(celesteNewId));
        Assert.True(loadedProfile.ActiveRun.HasWingsForPair(new RelativeId(-1, 1), celesteNewId));
        Assert.True(loadedProfile.ActiveRun.HasRelic(new RelativeId(14, 10)));
        Assert.Contains(new RelativeId(14, 11), loadedProfile.ActiveRun.PendingRelicChoices);
        Assert.True(loadedProfile.ActiveRun.HasChallenge(new RelativeId(14, 1)));
        Assert.Equal(new RelativeId(14, 20), loadedProfile.ActiveRun.PhaseId);
        Assert.Equal(new RelativeId(14, 30), loadedProfile.ActiveRun.CurrentOffers[0].SelectedDateTypeId);
        Assert.Equal(new RelativeId(14, 40), loadedProfile.ActiveRun.Shop.Stock[0].HandlerId);
        Assert.Equal(4, loadedProfile.ActiveRun.RequiredWings);
        Assert.Contains(new RelativeId(0, 2), loadedProfile.UnlockedPassiveGifts);
    }
}
