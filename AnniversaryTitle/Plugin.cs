using System.IO;
using BepInEx;
using Hp2BaseMod;
using Hp2BaseMod.Utility;

namespace AnniversaryTitle;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("OSK.BepInEx.Hp2BaseMod", "1.0.0")]
public partial class Plugin : Hp2BaseModPlugin
{
    internal static readonly string ROOT_DIR = Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME);
    internal static readonly string IMAGES_DIR = Path.Combine(ROOT_DIR, "images");
    internal static readonly string AUDIO_DIR = Path.Combine(ROOT_DIR, "audio");
    internal static bool InitialTitleAnimation = true;

    public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }

    protected override void Awake()
    {
        base.Awake();

        ModInterface.RegisterCredits(TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "CreditsLogo.png"), true), [
            (
                TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "onesuchKeeper_credits_dev.png"), true),
                TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "onesuchKeeper_credits_dev_over.png"), true),
                "https://linktr.ee/onesuchkeeper"
            )
        ]);

        ModInterface.Events.PreTitleCanvasStart += OnPreTitleCanvasStart;
        ModInterface.Events.TitleCanvasDestroyed += OnTitleCanvasDestroyed;
    }

    private void OnDestroy()
    {
        ModInterface.Events.PreTitleCanvasStart -= OnPreTitleCanvasStart;
        ModInterface.Events.TitleCanvasDestroyed -= OnTitleCanvasDestroyed;
    }

    private static void OnPreTitleCanvasStart(UiTitleCanvas canvas)
        => ExpandedUiTitleCanvas.Get(canvas).StartPre();

    private static void OnTitleCanvasDestroyed(UiTitleCanvas canvas)
    {
        ExpandedUiTitleCanvas.Get(canvas).OnDestroy();
        ExpandedUiTitleCanvas.Destroy(canvas);
    }
}
