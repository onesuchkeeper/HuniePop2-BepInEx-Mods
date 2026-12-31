using Xunit;

namespace Hp2BaseMod.Tests;

public class StartupGuardPatchesTests
{
    [Fact]
    public void PlatformManagerPatches_ShouldDeferSyncAchievements_DefersUntilDataLoadedAndOutOfLoading()
    {
        Assert.True(PlatformManagerPatches.ShouldDeferSyncAchievements(false, null));
        Assert.True(PlatformManagerPatches.ShouldDeferSyncAchievements(false, new GameStateTitle()));
        Assert.True(PlatformManagerPatches.ShouldDeferSyncAchievements(true, new GameStateLoading()));

        Assert.False(PlatformManagerPatches.ShouldDeferSyncAchievements(true, null));
        Assert.False(PlatformManagerPatches.ShouldDeferSyncAchievements(true, new GameStateTitle()));
    }
}
