using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace Hp2BaseMod.JsonData.Energy;

public class EnergyJson
{
    public RelativeId Id { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }

    public string TextMaterialName { get; set; }
    public ColorJson TextColor { get; set; }
    public ColorJson OutlineColor { get; set; }
    public ColorJson ShadowColor { get; set; }
    public ColorJson SurgeColor { get; set; }

    public GirlExpressionType? SurgeExpression { get; set; }
    public bool? SurgeEyesClosed { get; set; }
    public GirlExpressionType? NegSurgeExpression { get; set; }
    public bool? NegSurgeEyesClosed { get; set; }
    public GirlExpressionType? BossSurgeExpression { get; set; }
    public bool? BossSurgeEyesClosed { get; set; }

    public List<SpriteJson> SurgeSprites { get; set; } = new();
    public List<SpriteJson> BurstSprites { get; set; } = new();
    public List<SpriteJson> TrailSprites { get; set; } = new();
    public List<SpriteJson> SplashSprites { get; set; } = new();

    public EnergyJson() { }

    public static EnergyJson FromDefinition(EnergyDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        return new EnergyJson
        {
            Id = GameDataJsonUtility.GetId(def, modData),
            TextMaterialName = def.textMaterial != null ? def.textMaterial.name : null,
            TextColor = ColorJson.FromUnity(def.textColor),
            OutlineColor = ColorJson.FromUnity(def.outlineColor),
            ShadowColor = ColorJson.FromUnity(def.shadowColor),
            SurgeColor = ColorJson.FromUnity(def.surgeColor),
            SurgeExpression = def.surgeExpression,
            SurgeEyesClosed = def.surgeEyesClosed,
            NegSurgeExpression = def.negSurgeExpression,
            NegSurgeEyesClosed = def.negSurgeEyesClosed,
            BossSurgeExpression = def.bossSurgeExpression,
            BossSurgeEyesClosed = def.bossSurgeEyesClosed,
            SurgeSprites = def.surgeSprites?.Select(SpriteJson.FromUnity).ToList() ?? new(),
            BurstSprites = def.burstSprites?.Select(SpriteJson.FromUnity).ToList() ?? new(),
            TrailSprites = def.trailSprites?.Select(SpriteJson.FromUnity).ToList() ?? new(),
            SplashSprites = def.splashSprites?.Select(SpriteJson.FromUnity).ToList() ?? new()
        };
    }

    public IGameDataMod<EnergyDefinition> ToDataMod() => new EnergyMod(this);

    public static void LoadFromDirectory(string dir)
    {
        GameDataJsonUtility.LoadDirectory<EnergyJson>(dir, "Energy", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod());
            ModInterface.Log.Message($"DataLoader: Loaded Energy {m.Id} from '{f}'.");
        });
    }

    public static string SaveToFile(EnergyDefinition def, string dir, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        Hp2BaseMod.JsonData.Metadata.ModPathUtility.CurrentJsonDirectory = dir;
        EnergyJson model;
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
        return GameDataJsonUtility.SaveJson(model, dir, $"energy_{model.Id.SourceId}_{model.Id.LocalId}");
    }

    private sealed class EnergyMod : Hp2BaseMod.GameDataInfo.DataMod, IGameDataMod<EnergyDefinition>
    {
        private readonly EnergyJson _src;

        public EnergyMod(EnergyJson src) : base(src.Id, src.InsertStyle, src.LoadPriority) => _src = src;

        public void SetData(EnergyDefinition def, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            ValidatedSet.SetValue(ref def.surgeExpression, _src.SurgeExpression);
            ValidatedSet.SetValue(ref def.surgeEyesClosed, _src.SurgeEyesClosed);
            ValidatedSet.SetValue(ref def.negSurgeExpression, _src.NegSurgeExpression);
            ValidatedSet.SetValue(ref def.negSurgeEyesClosed, _src.NegSurgeEyesClosed);
            ValidatedSet.SetValue(ref def.bossSurgeExpression, _src.BossSurgeExpression);
            ValidatedSet.SetValue(ref def.bossSurgeEyesClosed, _src.BossSurgeEyesClosed);

            if (!string.IsNullOrWhiteSpace(_src.TextMaterialName))
            {
                var mat = Resources.FindObjectsOfTypeAll<Material>()
                    .FirstOrDefault(m => m != null && string.Equals(m.name, _src.TextMaterialName, StringComparison.Ordinal))
                    ?? assetProvider?.GetInternalAsset<Material>(_src.TextMaterialName);
                if (mat != null) def.textMaterial = mat;
            }

            if (_src.TextColor != null) def.textColor = _src.TextColor.ToUnity();
            if (_src.OutlineColor != null) def.outlineColor = _src.OutlineColor.ToUnity();
            if (_src.ShadowColor != null) def.shadowColor = _src.ShadowColor.ToUnity();
            if (_src.SurgeColor != null) def.surgeColor = _src.SurgeColor.ToUnity();

            ValidatedSet.SetListValue(ref def.surgeSprites, _src.SurgeSprites?.Select(s => s?.ToInfo()).ToList(), InsertStyle, gameData, assetProvider);
            ValidatedSet.SetListValue(ref def.burstSprites, _src.BurstSprites?.Select(s => s?.ToInfo()).ToList(), InsertStyle, gameData, assetProvider);
            ValidatedSet.SetListValue(ref def.trailSprites, _src.TrailSprites?.Select(s => s?.ToInfo()).ToList(), InsertStyle, gameData, assetProvider);
            ValidatedSet.SetListValue(ref def.splashSprites, _src.SplashSprites?.Select(s => s?.ToInfo()).ToList(), InsertStyle, gameData, assetProvider);
        }

        public void RequestInternals(AssetProvider assetProvider)
        {
            if (!string.IsNullOrWhiteSpace(_src.TextMaterialName))
            {
                assetProvider.RequestInternal(typeof(Material), _src.TextMaterialName);
            }
            _src.SurgeSprites?.ForEach(s => s?.ToInfo().RequestInternals(assetProvider));
            _src.BurstSprites?.ForEach(s => s?.ToInfo().RequestInternals(assetProvider));
            _src.TrailSprites?.ForEach(s => s?.ToInfo().RequestInternals(assetProvider));
            _src.SplashSprites?.ForEach(s => s?.ToInfo().RequestInternals(assetProvider));
        }
    }
}
