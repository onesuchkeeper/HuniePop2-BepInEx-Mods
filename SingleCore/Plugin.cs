using BepInEx;
using Hp2BaseMod;

namespace SingleCore;

/// <summary>
/// Shared foundation plugin for solo-girl dates (used by <c>SingleDate</c> and <c>RogueDate</c>):
/// registers the canonical empty placeholder girl, solo upset girl state, and shared solo UI/puzzle helpers.
/// </summary>
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("OSK.BepInEx.Hp2BaseMod", "1.0.3")]
public partial class Plugin : Hp2BaseModPlugin
{
    private static Plugin _instance;

    /// <summary>
    /// Gets the source ID assigned to <c>SingleCore</c> by <c>Hp2BaseMod</c>.
    /// </summary>
    public static new int ModId => _instance != null ? ((Hp2BaseModPlugin)_instance).ModId : 0;

    /// <summary>
    /// Initializes a new instance of <see cref="Plugin"/>.
    /// </summary>
    public Plugin() : base(MyPluginInfo.PLUGIN_GUID)
    {
    }

    /// <inheritdoc/>
    protected override void Awake()
    {
        _instance = this;
        base.Awake();
        ModInterface.Events.PreDataMods += On_PreDataMods;
    }

    private void OnDestroy()
    {
        ModInterface.Events.PreDataMods -= On_PreDataMods;
    }

    private void On_PreDataMods()
    {
        ModInterface.Events.PreDataMods -= On_PreDataMods;
        ModInterface.DataMod.AddData(
            SingleCoreIds.PuzzleStatusGirlStates.SingleUpset,
            new TemporaryUpsetGirlState(SingleCoreIds.PuzzleStatusGirlStates.SingleUpset));
    }
}
