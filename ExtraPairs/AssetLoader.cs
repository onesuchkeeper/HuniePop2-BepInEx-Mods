using System.Collections.Generic;
using System.IO;
using BepInEx;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.JsonData.Metadata;
using UnityEngine;

namespace ExtraPairs;

/// <summary>
/// Loads sprites and audio clips from the mod's AssetBundle while remaining safe when assets are not yet present.
/// </summary>
public sealed class AssetLoader
{
    public const string BundleFileName = "extrapairs_assetbundle";

    private readonly AssetBundle _bundle;
    private int _nextDialogLineLocalId = 1;

    public AssetLoader(BaseUnityPlugin plugin)
    {
        var pluginDir = Path.GetDirectoryName(plugin.Info.Location);
        var bundlePath = Path.Combine(pluginDir ?? string.Empty, BundleFileName);

        if (File.Exists(bundlePath))
        {
            ModInterface.Log.Message($"Loading AssetBundle '{BundleFileName}'...");
            _bundle = ModAssetCatalog.GetOrLoadBundle(bundlePath);
            if (_bundle == null)
            {
                ModInterface.Log.Warning($"Failed to load AssetBundle at '{bundlePath}'.");
            }
            else
            {
                ModInterface.Log.Message($"Loaded AssetBundle '{BundleFileName}'.");
            }
        }
        else
        {
            ModInterface.Log.Warning($"AssetBundle not found at '{bundlePath}'; running without bundled textures/audio.");
        }
    }

    public Sprite LoadSprite(string assetName)
        => _bundle == null || string.IsNullOrEmpty(assetName) ? null : _bundle.LoadAsset<Sprite>(assetName);

    public AudioClip LoadAudioClip(string assetName)
        => _bundle == null || string.IsNullOrEmpty(assetName) ? null : _bundle.LoadAsset<AudioClip>(assetName);

    public IGameDefinitionInfo<Sprite> TryCreateSpriteInfo(string assetName)
    {
        var sprite = LoadSprite(assetName);
        return sprite != null ? new SpriteInfoSprite(sprite) : null;
    }

    public IGameDefinitionInfo<AudioClip> TryCreateAudioClipInfo(string assetName)
    {
        var clip = LoadAudioClip(assetName);
        return clip != null ? new AudioClipInfoRaw(clip) : null;
    }

    private sealed class AudioClipInfoRaw : IGameDefinitionInfo<AudioClip>
    {
        private readonly AudioClip _clip;

        public AudioClipInfoRaw(AudioClip clip) => _clip = clip;

        public void SetData(ref AudioClip def, GameDefinitionProvider gameDataProvider, AssetProvider assetProvider, Hp2BaseMod.Utility.InsertStyle insertStyle)
            => def = _clip;

        public void RequestInternals(AssetProvider assetProvider) { }
    }

    /// <summary>
    /// Creates a <see cref="DialogLineDataMod"/> with optional audio clip and expression.
    /// </summary>
    public DialogLineDataMod CreateDialogLine(
        string lineText,
        string audioAssetName,
        GirlExpressionType expression = GirlExpressionType.NEUTRAL,
        bool eyesClosed = false,
        bool yuri = false,
        bool assignUniqueId = false)
    {
        var line = assignUniqueId
            ? new DialogLineDataMod(new RelativeId(Plugin.ModId, _nextDialogLineLocalId++), Hp2BaseMod.Utility.InsertStyle.append)
            : new DialogLineDataMod();

        line.DialogText = lineText;
        line.Yuri = yuri;
        line.AudioClipInfo = TryCreateAudioClipInfo(audioAssetName);
        line.StartExpression = new DialogLineExpression
        {
            expressionType = expression,
            eyesClosed = eyesClosed,
            percentRead = 0f
        };
        line.EndExpression = new DialogLineExpression
        {
            expressionType = expression,
            eyesClosed = false,
            percentRead = 1f
        };
        line.Expressions = new List<DialogLineExpression>();

        return line;
    }
}
