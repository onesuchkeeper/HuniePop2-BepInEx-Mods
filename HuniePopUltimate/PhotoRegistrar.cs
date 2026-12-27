using System.IO;
using System.Linq;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace HuniePopUltimate;

internal static class PhotoRegistrar
{
    public static (bool hasKyu, bool hasThankYou) RegisterPhotos(PluginConfig config, AssetBundle assetBundle)
    {
        var hasKyu = RegisterKyuOldPhoto(config, assetBundle);
        RegisterAudrey10thPhoto(assetBundle);
        RegisterDacPhotos(config);
        var hasThankYou = RegisterThankYouPhoto(config);

        return (hasKyu, hasThankYou);
    }

    private static bool RegisterKyuOldPhoto(PluginConfig config, AssetBundle assetBundle)
    {
        var dacDir = Path.Combine(config.HuniePopDir.Value, Plugin.DAC_DIR);

        var kyuPhotoDir = Path.Combine(dacDir, "Photos", "Kyu");
        if (!Directory.Exists(kyuPhotoDir)) return false;

        var censoredTexture = new TextureInfoExternal(
            Path.Combine(kyuPhotoDir, "Old Bedroom1.jpg"),
            true);

        var wetTexture = new TextureInfoExternal(
            Path.Combine(kyuPhotoDir, "Old Bedroom2.jpg"),
            true);

        var thumbSteps = TextureUtility.CreatePhotoThumbnailSteps(2400, 1800);

        ModInterface.DataMod.AddDataMod(new PhotoDataMod(Photos.KyuOld, InsertStyle.replace)
        {
            Name = "HPU_Kyu_OldPhoto",
            ThumbnailCensored = CreateThumbnail("HPU_Kyu_OldPhoto_Thumbnail_Censored", "kyu_old_thumb_censored.png", censoredTexture, thumbSteps),
            ThumbnailWet = CreateThumbnail("HPU_Kyu_OldPhoto_Thumbnail_Wet", "kyu_old_thumb_wet.png", wetTexture, thumbSteps),

            BigPhotoCensored = new NamedSpriteInfo("HPU_Kyu_OldPhoto_Censored", censoredTexture, ownsTexture: true),
            BigPhotoWet = new NamedSpriteInfo("HPU_Kyu_OldPhoto_Wet", wetTexture, ownsTexture: true),
        });

        return true;
    }

    private static void RegisterAudrey10thPhoto(AssetBundle assetBundle)
    {
        ModInterface.DataMod.AddDataMod(new PhotoDataMod(Photos.Audrey10th, InsertStyle.replace)
        {
            Name = "HPU_Audrey_10thAnniversary",
            BigPhotoUncensored = CreateBundleSprite(
                assetBundle,
                "hp_10th_anniversary_audrey_dry",
                "HPU_Audrey_10thAnniversary_Uncensored"),

            ThumbnailUncensored = CreateBundleSprite(
                assetBundle,
                "audrey_10th_thumb_uncensored",
                "HPU_Audrey_10thAnniversary_Thumbnail_Uncensored"),

            BigPhotoWet = CreateBundleSprite(
                assetBundle,
                "hp_10th_anniversary_audrey_wet",
                "HPU_Audrey_10thAnniversary_Wet"),

            ThumbnailWet = CreateBundleSprite(
                assetBundle,
                "audrey_10th_thumb_wet",
                "HPU_Audrey_10thAnniversary_Thumbnail_Wet"),
        });
    }

    private static void RegisterDacPhotos(PluginConfig config)
    {
        var dacDir = Path.Combine(config.HuniePopDir.Value, Plugin.DAC_DIR);

        Photos.HpDacPromoPhotoCount = RegisterPhotoDirectory(
            Path.Combine(dacDir, "Promo"),
            Photos.HpDacPromoPhotoBase,
            "Promo",
            2400,
            1800);

        Photos.HpDacProfilePhotoCount = RegisterPhotoDirectory(
            Path.Combine(dacDir, "Profiles"),
            Photos.HpDacProfilePhotoBase,
            "Profile",
            1200,
            675);

        Photos.HpDacArtTestPhotoCount = RegisterPhotoDirectory(
            Path.Combine(dacDir, "Misc", "Art Test"),
            Photos.HpDacArtTestPhotoBase,
            "ArtTest",
            2400,
            1800);

        Photos.HpDacGuestPiecePhotoCount = RegisterPhotoDirectory(
            Path.Combine(dacDir, "Misc", "Guest Piece"),
            Photos.HpDacGuestPiecePhotoBase,
            "GuestPiece",
            1915,
            2816);

        Photos.HpDacKsRewardPhotoCount = RegisterPhotoDirectory(
            Path.Combine(dacDir, "KS Rewards"),
            Photos.HpDacKsRewardPhotoBase,
            "KsReward",
            2400,
            1800);
    }

    private static bool RegisterThankYouPhoto(PluginConfig config)
    {
        var dacDir = Path.Combine(config.HuniePopDir.Value, Plugin.DAC_DIR);

        var thankYouDir = Path.Combine(dacDir, "Misc", "Thank You");
        if (!Directory.Exists(thankYouDir)) return false;

        var censoredTexture = new TextureInfoExternal(
            Path.Combine(thankYouDir, "Thank You1.jpg"),
            false);

        var uncensoredTexture = new TextureInfoExternal(
            Path.Combine(thankYouDir, "Thank You2.jpg"),
            false);

        var wetTexture = new TextureInfoExternal(
            Path.Combine(thankYouDir, "Thank You3.jpg"),
            false);

        var thumbSteps = TextureUtility.CreatePhotoThumbnailSteps(1400, 1642);

        ModInterface.DataMod.AddDataMod(new PhotoDataMod(Photos.ThankYou, InsertStyle.replace)
        {
            Name = "HPU_ThankYouPhoto",
            BigPhotoCensored = new NamedSpriteInfo("HPU_ThankYouPhoto_Censored", censoredTexture, ownsTexture: true),
            ThumbnailCensored = CreateThumbnail(
                "HPU_ThankYouPhoto_Thumbnail_Censored",
                "thankYou1_thumb.png",
                censoredTexture,
                thumbSteps),

            BigPhotoUncensored = new NamedSpriteInfo("HPU_ThankYouPhoto_Uncensored", uncensoredTexture, ownsTexture: true),
            ThumbnailUncensored = CreateThumbnail(
                "HPU_ThankYouPhoto_Thumbnail_Uncensored",
                "thankYou2_thumb.png",
                uncensoredTexture,
                thumbSteps),

            BigPhotoWet = new NamedSpriteInfo("HPU_ThankYouPhoto_Wet", wetTexture, ownsTexture: true),
            ThumbnailWet = CreateThumbnail(
                "HPU_ThankYouPhoto_Thumbnail_Wet",
                "thankYou3_thumb.png",
                wetTexture,
                thumbSteps),
        });

        return true;
    }

    private static int RegisterPhotoDirectory(
        string directory,
        int baseId,
        string category,
        float nativeWidth,
        float nativeHeight)
    {
        if (!Directory.Exists(directory)) return 0;

        var thumbSteps = TextureUtility.CreatePhotoThumbnailSteps(nativeWidth, nativeHeight);
        var count = 0;

        foreach (var file in Directory
            .EnumerateFiles(directory)
            .Where(x => x.EndsWith(".jpg")))
        {
            var id = new RelativeId(Plugin.ModId, baseId + count);
            var texture = new TextureInfoExternal(file, false);
            var assetName = $"HPU_{category}Photo_{Path.GetFileNameWithoutExtension(file)}";

            ModInterface.DataMod.AddDataMod(new PhotoDataMod(id, InsertStyle.replace)
            {
                Name = assetName,
                BigPhotoCensored = new NamedSpriteInfo(assetName, texture, ownsTexture: true),
                ThumbnailCensored = CreateThumbnail(
                    $"{assetName}_Thumbnail",
                    $"{Path.GetFileName(file)}_thumb.png",
                    texture,
                    thumbSteps),
            });

            count++;
        }

        return count;
    }

    private static IGameDefinitionInfo<Sprite> CreateBundleSprite(
        AssetBundle assetBundle,
        string bundleAssetName,
        string readableName)
    {
        var sprite = assetBundle.LoadAsset<Sprite>(bundleAssetName);
        if (sprite == null)
        {
            ModInterface.Log.Warning($"HuniePopUltimate: Missing bundle sprite '{bundleAssetName}'");
            return null;
        }

        return new NamedSpriteDefinition(readableName, new SpriteInfoSprite(sprite));
    }

    private static IGameDefinitionInfo<Sprite> CreateThumbnail(
        string assetName,
        string cacheFileName,
        ITextureInfo texture,
        ITextureRenderStep[] steps)
        => new NamedSpriteDefinition(
            assetName,
            TextureUtility.CreateCachedSpriteInfo(
                Path.Combine(Plugin.IMAGES_DIR, cacheFileName),
                texture,
                true,
                steps));
}