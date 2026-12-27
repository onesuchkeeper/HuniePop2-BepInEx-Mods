using System.IO;
using BepInEx;
using Hp2BaseMod;
using Hp2BaseMod.Utility;

namespace HiraganaLogo;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("OSK.BepInEx.Hp2BaseMod", "1.0.0")]
public partial class Plugin : Hp2BaseModPlugin
{
    private static readonly string PLUGIN_DIR = Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME);
    private static readonly string IMAGES_DIR = Path.Combine(PLUGIN_DIR, "images");

    public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void OnLoading()
    {
        ModInterface.Log.Message("Registering credits and Hiragana title logo...");
        ModInterface.RegisterCredits(TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "CreditsLogo.png"), true), [
            (
                TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "silverwoodwork_credits_art.png"), true),
                TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "silverwoodwork_credits_art_over.png"), true),
                "https://twitter.com/silverwoodwork"
            ),
            (
                TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "onesuchKeeper_credits_dev.png"), true),
                TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "onesuchKeeper_credits_dev_over.png"), true),
                "https://linktr.ee/onesuchkeeper"
            ),
        ]);

        ModInterface.RegisterTitleLogo(TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "logo.png"), true));
    }
}
