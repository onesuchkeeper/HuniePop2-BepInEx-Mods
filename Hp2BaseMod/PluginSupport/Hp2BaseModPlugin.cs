// Hp2BaseMod 2026, By OneSuchKeeper

using BepInEx;

#pragma warning disable BepInEx001

namespace Hp2BaseMod;

/// <summary>
/// Base class for Hp2BaseMod plugins.
/// 
/// Provides automatic registration for:
/// Interop methods (via [InteropMethod] on methods)
/// UI handlers (via [UiHandler] on classes)
/// Data mods (via [DataMod] on classes)
/// 
/// Your plugin class must be declared as 'partial' to use these features.
/// </summary>
public abstract partial class Hp2BaseModPlugin : BaseUnityPlugin
{
    public const string CONFIG_GENERAL = "general";

    /// <summary>
    /// The unique mod ID assigned by ModInterface.
    /// </summary>
    public int ModId { get; private set; }

    private bool _hasInitialized = false;

    /// <summary>
    /// Initializes the plugin with automatic config registration.
    /// Config properties are registered immediately.
    /// Interop methods and UI handlers are registered on first Awake() call,
    /// and data mods are registered on PreDataMods.
    /// </summary>
    /// <param name="pluginGuid">The BepInEx plugin GUID (typically MyPluginInfo.PLUGIN_GUID)</param>
    protected Hp2BaseModPlugin(string pluginGuid)
    {
        ModId = ModInterface.GetSourceId(pluginGuid);
    }

    /// <summary>
    /// Called by Unity when the plugin is loaded.
    /// Registers interop methods and UI handlers on first call, and schedules data mod registration for PreDataMods.
    /// Override this method to add your own initialization, but make sure to call base.Awake()!
    /// </summary>
    protected virtual void Awake()
    {
        if (!_hasInitialized)
        {
            _hasInitialized = true;

            using (ModInterface.Log.MakeIndent())
            {
                // Register interop methods and UI handlers (ModInterface.Log is available now)
                RegisterInteropMethods();
                RegisterUiHandlers();
            }

            ModInterface.Events.PreDataMods += OnPreDataMods;
        }
    }

    private void OnPreDataMods()
    {
        ModInterface.Events.PreDataMods -= OnPreDataMods;

        var pluginName = Info?.Metadata?.Name ?? GetType().Namespace;
        using (ModInterface.Log.MakeIndent($"{pluginName}: Loading"))
        {
            OnLoading();
            RegisterDataMods();
        }
    }

    /// <summary>
    /// Called during the startup loading state immediately before <see cref="RegisterDataMods"/>.
    /// Override to defer asset bundle, JSON, texture, and data-mod loading out of <see cref="Awake"/>.
    /// </summary>
    protected virtual void OnLoading()
    {
        // No-op by default
    }

    /// <summary>
    /// Registers interop methods. Override this if you need custom registration logic.
    /// The source generator provides an override if [InteropMethod] methods exist.
    /// </summary>
    protected virtual void RegisterInteropMethods()
    {
        // No-op by default
    }

    /// <summary>
    /// Registers UI handlers. Override this if you need custom registration logic.
    /// The source generator provides an override if [UiHandler] classes exist.
    /// </summary>
    protected virtual void RegisterUiHandlers()
    {
        // No-op by default
    }

    /// <summary>
    /// Registers data mods. Override this if you need custom registration logic.
    /// The source generator provides an override if [DataMod] classes exist.
    /// </summary>
    protected virtual void RegisterDataMods()
    {
        // No-op by default
    }
}