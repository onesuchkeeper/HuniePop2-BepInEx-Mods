using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using Hp2BaseMod;
using Hp2BaseMod.JsonData.Photos;
using Hp2BaseMod.Utility;

namespace MidRelationshipPhotos;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("OSK.BepInEx.Hp2BaseMod", "1.0.0")]
[BepInDependency("OSK.BepInEx.Hp2BaseModTweaks", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency("OSK.BepInEx.SingleDate", BepInDependency.DependencyFlags.SoftDependency)]
internal partial class Plugin : Hp2BaseModPlugin
{
    public static ConfigEntry<bool> UnlockPhotos => _unlockPhotos;
    private static ConfigEntry<bool> _unlockPhotos;

    public static readonly string ROOT_DIR = Path.Combine(Paths.PluginPath, MyPluginInfo.PLUGIN_NAME);
    public static readonly string IMAGES_DIR = Path.Combine(ROOT_DIR, "images");
    public static readonly string PHOTOS_DIR = Path.Combine(ROOT_DIR, "Photos");

    private const int PHOTO_COUNT = 12;

    public Plugin() : base(MyPluginInfo.PLUGIN_GUID) { }

    protected override void Awake()
    {
        base.Awake();
        _unlockPhotos = Config.Bind(CONFIG_GENERAL, "Unlock All Photos", false, "If all photos should be automatically unlocked.");

        ModInterface.Events.PreDataMods += On_PreDataMods;
        ModInterface.Events.RequestUnlockedPhotos += On_RequestUnlockedPhotos;
    }

    protected override void OnLoading()
    {
        ModInterface.Log.Message("Registering credits...");
        ModInterface.RegisterCredits(TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "CreditsLogo.png"), true), [
            (
                TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "ScallyCapFan_credits.png"), true),
                TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "ScallyCapFan_credits_over.png"), true),
                "https://www.reddit.com/user/scallycapfan/"
            ),
            (
                TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "onesuchkeeper_credits_dev.png"), true),
                TextureUtility.SpriteFromPng(Path.Combine(IMAGES_DIR, "onesuchkeeper_credits_dev_over.png"), true),
                "https://linktr.ee/onesuchkeeper"
            ),
        ]);

        if (ModInterface.TryGetInterModValue("OSK.BepInEx.SingleDate", "AddGirlDatePhotos",
            out Action<RelativeId, IEnumerable<(RelativeId, float)>> addGirlDatePhotos))
        {
            RelativeId[] girlIds =
            [
                GirlId.Zoey, GirlId.Ashley, GirlId.Lola, GirlId.Lailani,
                GirlId.Sarah, GirlId.Brooke, GirlId.Jessie, GirlId.Nora,
                GirlId.Abia, GirlId.Lillian, GirlId.Candace, GirlId.Polly
            ];

            for (var i = 0; i < girlIds.Length; i++)
            {
                addGirlDatePhotos(girlIds[i], [(new RelativeId(ModId, i), 0.5f)]);
            }

            ModInterface.Log.Message($"Registered {girlIds.Length} mid-date photos with SingleDate.");
        }
        else
        {
            ModInterface.Log.Message("SingleDate not found; skipping mid-date photo registration.");
        }
    }

    private void OnDestroy()
    {
        ModInterface.Events.PreDataMods -= On_PreDataMods;
        ModInterface.Events.RequestUnlockedPhotos -= On_RequestUnlockedPhotos;
    }

    private void On_PreDataMods()
    {
        ModInterface.Log.Message("MidSingleDatePhotos: Loading photo JSON definitions...");
        PhotoJson.LoadFromDirectory(PHOTOS_DIR);
    }

    // unlock all photos
    private void On_RequestUnlockedPhotos(RequestUnlockedPhotosEventArgs args)
    {
        if (!UnlockPhotos.Value) return;

        args.UnlockedPhotos ??= new List<PhotoDefinition>();

        for (var i = 0; i < PHOTO_COUNT; i++)
        {
            args.UnlockedPhotos.Add(ModInterface.GameData.GetPhoto(new RelativeId(ModId, i)));
        }
    }
}
