using System.Collections.Generic;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace Hp2BaseMod.JsonData.Photos;

public class PhotoJson
{
    public RelativeId Id { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }

    public RelativeId? GirlPairDefinitionId { get; set; }
    public RelativeId? NextPhotoDefinitionId { get; set; }
    public bool? HasAlts { get; set; }
    public string AltFlagName { get; set; }
    public RelativeId? AltCodeDefinitionId { get; set; }

    public SpriteJson BigPhotoCensored { get; set; }
    public SpriteJson BigPhotoUncensored { get; set; }
    public SpriteJson BigPhotoWet { get; set; }
    public SpriteJson BigPhotoCensoredAlt { get; set; }
    public SpriteJson BigPhotoUncensoredAlt { get; set; }
    public SpriteJson BigPhotoWetAlt { get; set; }

    public SpriteJson ThumbnailCensored { get; set; }
    public SpriteJson ThumbnailUncensored { get; set; }
    public SpriteJson ThumbnailWet { get; set; }
    public SpriteJson ThumbnailCensoredAlt { get; set; }
    public SpriteJson ThumbnailUncensoredAlt { get; set; }
    public SpriteJson ThumbnailWetAlt { get; set; }

    public PhotoJson() { }

    public static PhotoJson FromDefinition(PhotoDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= GameDataJsonUtility.SafeModData();

        SpriteJson GetAt(List<Sprite> list, int idx)
            => list != null && idx >= 0 && idx < list.Count ? SpriteJson.FromUnity(list[idx]) : null;

        return new PhotoJson
        {
            Id = GameDataJsonUtility.GetId(def, modData),
            GirlPairDefinitionId = GameDataJsonUtility.GetIdOrNull(def.girlPairDefinition, modData),
            NextPhotoDefinitionId = GameDataJsonUtility.GetIdOrNull(def.nextPhotoDefinition, modData),
            HasAlts = def.hasAlts,
            AltFlagName = def.altFlagName,
            AltCodeDefinitionId = GameDataJsonUtility.GetIdOrNull(def.altCodeDefinition, modData),
            BigPhotoCensored = GetAt(def.bigPhotoImages, 0),
            BigPhotoUncensored = GetAt(def.bigPhotoImages, 1),
            BigPhotoWet = GetAt(def.bigPhotoImages, 2),
            BigPhotoCensoredAlt = GetAt(def.bigPhotoImages, 3),
            BigPhotoUncensoredAlt = GetAt(def.bigPhotoImages, 4),
            BigPhotoWetAlt = GetAt(def.bigPhotoImages, 5),
            ThumbnailCensored = GetAt(def.thumbnailImages, 0),
            ThumbnailUncensored = GetAt(def.thumbnailImages, 1),
            ThumbnailWet = GetAt(def.thumbnailImages, 2),
            ThumbnailCensoredAlt = GetAt(def.thumbnailImages, 3),
            ThumbnailUncensoredAlt = GetAt(def.thumbnailImages, 4),
            ThumbnailWetAlt = GetAt(def.thumbnailImages, 5)
        };
    }

    public IGameDataMod<PhotoDefinition> ToDataMod() => new PhotoMod(this);

    public static void LoadFromDirectory(string dir)
    {
        GameDataJsonUtility.LoadDirectory<PhotoJson>(dir, "Photo", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod());
            ModInterface.Log.Message($"DataLoader: Loaded Photo {m.Id} from '{f}'.");
        });
    }

    public static string SaveToFile(PhotoDefinition def, string dir, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        Hp2BaseMod.JsonData.Metadata.ModPathUtility.CurrentJsonDirectory = dir;
        PhotoJson model;
        try
        {
            model = FromDefinition(def);
        }
        finally
        {
            Hp2BaseMod.JsonData.Metadata.ModPathUtility.CurrentJsonDirectory = null;
        }
        model.InsertStyle = insertStyle;
        model.LoadPriority = priority;
        return GameDataJsonUtility.SaveJson(model, dir, $"photo_{model.Id.SourceId}_{model.Id.LocalId}_{def.name}");
    }

    private sealed class PhotoMod : Hp2BaseMod.GameDataInfo.DataMod, IGameDataMod<PhotoDefinition>
    {
        private readonly PhotoJson _src;

        public PhotoMod(PhotoJson src) : base(src.Id, src.InsertStyle, src.LoadPriority) => _src = src;

        public void SetData(PhotoDefinition def, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            ValidatedSet.SetValue(ref def.hasAlts, _src.HasAlts);
            ValidatedSet.SetValue(ref def.altFlagName, _src.AltFlagName, InsertStyle);
            ValidatedSet.SetValue(ref def.altCodeDefinition, gameData.GetCode(_src.AltCodeDefinitionId), InsertStyle);
            ValidatedSet.SetValue(ref def.girlPairDefinition, gameData.GetGirlPair(_src.GirlPairDefinitionId), InsertStyle);
            ValidatedSet.SetValue(ref def.nextPhotoDefinition, gameData.GetPhoto(_src.NextPhotoDefinitionId), InsertStyle);

            ValidatedSet.SetListValue(ref def.bigPhotoImages,
                new[]
                {
                    _src.BigPhotoCensored?.ToInfo(),
                    _src.BigPhotoUncensored?.ToInfo(),
                    _src.BigPhotoWet?.ToInfo(),
                    _src.BigPhotoCensoredAlt?.ToInfo(),
                    _src.BigPhotoUncensoredAlt?.ToInfo(),
                    _src.BigPhotoWetAlt?.ToInfo()
                },
                InsertStyle, gameData, assetProvider);

            ValidatedSet.SetListValue(ref def.thumbnailImages,
                new[]
                {
                    _src.ThumbnailCensored?.ToInfo(),
                    _src.ThumbnailUncensored?.ToInfo(),
                    _src.ThumbnailWet?.ToInfo(),
                    _src.ThumbnailCensoredAlt?.ToInfo(),
                    _src.ThumbnailUncensoredAlt?.ToInfo(),
                    _src.ThumbnailWetAlt?.ToInfo()
                },
                InsertStyle, gameData, assetProvider);
        }

        public void RequestInternals(AssetProvider assetProvider)
        {
            _src.BigPhotoCensored?.ToInfo()?.RequestInternals(assetProvider);
            _src.BigPhotoUncensored?.ToInfo()?.RequestInternals(assetProvider);
            _src.BigPhotoWet?.ToInfo()?.RequestInternals(assetProvider);
            _src.BigPhotoCensoredAlt?.ToInfo()?.RequestInternals(assetProvider);
            _src.BigPhotoUncensoredAlt?.ToInfo()?.RequestInternals(assetProvider);
            _src.BigPhotoWetAlt?.ToInfo()?.RequestInternals(assetProvider);
            _src.ThumbnailCensored?.ToInfo()?.RequestInternals(assetProvider);
            _src.ThumbnailUncensored?.ToInfo()?.RequestInternals(assetProvider);
            _src.ThumbnailWet?.ToInfo()?.RequestInternals(assetProvider);
            _src.ThumbnailCensoredAlt?.ToInfo()?.RequestInternals(assetProvider);
            _src.ThumbnailUncensoredAlt?.ToInfo()?.RequestInternals(assetProvider);
            _src.ThumbnailWetAlt?.ToInfo()?.RequestInternals(assetProvider);
        }
    }
}
