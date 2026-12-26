using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace Hp2BaseMod.JsonData.Locations;

public class LocationSpecialLabelJson
{
    public string LabelText { get; set; }
    public string FlagName { get; set; }
    public bool Inverse { get; set; }
}

public class LocationJson
{
    public RelativeId Id { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }

    public string LocationName { get; set; }
    public string NonStopOptionText { get; set; }
    public float? BgYOffset { get; set; }

    public AudioKlipJson BgMusic { get; set; }
    public SpriteJson FinderLocationIcon { get; set; }
    public List<SpriteJson> Backgrounds { get; set; } = new();

    public List<LocationSpecialLabelJson> SpecialLabels { get; set; } = new();
    public List<LogicBundleJson> ArriveBundleList { get; set; } = new();
    public List<LogicBundleJson> DepartBundleList { get; set; } = new();

    public List<ClockDaytimeType> DateTimes { get; set; } = new();
    public bool? AllowSim { get; set; }
    public bool? AllowNormal { get; set; }
    public bool? AllowNonStop { get; set; }
    public bool? StaticBackground { get; set; }
    public bool? PostBoss { get; set; }
    public RelativeId? DefaultStyle { get; set; }

    public LocationJson() { }

    public static LocationJson FromDefinition(LocationDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= GameDataJsonUtility.SafeModData();
        var exp = def.GetExpansion();

        return new LocationJson
        {
            Id = GameDataJsonUtility.GetId(def, modData),
            LocationName = def.locationName,
            NonStopOptionText = def.nonStopOptionText,
            BgYOffset = def.bgYOffset,
            BgMusic = AudioKlipJson.FromDefinition(def.bgMusic),
            FinderLocationIcon = SpriteJson.FromUnity(def.finderLocationIcon),
            Backgrounds = def.backgrounds?.Select(SpriteJson.FromUnity).ToList() ?? new(),
            SpecialLabels = def.specialLabels?.Select(l => new LocationSpecialLabelJson
            {
                LabelText = l.labelText,
                FlagName = l.flagName,
                Inverse = l.inverse
            }).ToList() ?? new(),
            ArriveBundleList = def.arriveBundleList?.Select(b => LogicBundleJson.FromDefinition(b, modData)).Where(x => x != null).ToList() ?? new(),
            DepartBundleList = def.departBundleList?.Select(b => LogicBundleJson.FromDefinition(b, modData)).Where(x => x != null).ToList() ?? new(),
            DateTimes = exp?.DateTimes != null ? new List<ClockDaytimeType>(exp.DateTimes) : new(),
            AllowSim = exp?.AllowSim,
            AllowNormal = exp?.AllowNormal,
            AllowNonStop = exp?.AllowNonStop,
            StaticBackground = exp?.StaticBackground,
            PostBoss = exp?.PostBoss,
            DefaultStyle = exp?.DefaultStyle
        };
    }

    public IGameDataMod<LocationDefinition> ToDataMod() => ToDataMod(null);

    public IGameDataMod<LocationDefinition> ToDataMod(IPathResolver pathResolver) => new LocationMod(this, pathResolver);

    public static void LoadFromDirectory(string dir) => LoadFromDirectory(dir, null);

    public static void LoadFromDirectory(string dir, IPathResolver pathResolver)
    {
        GameDataJsonUtility.LoadDirectory<LocationJson>(dir, "Location", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod(pathResolver));
            ModInterface.Log.Message($"DataLoader: Loaded Location {m.Id} ({m.LocationName}) from '{f}'.");
        }, pathResolver);
    }

    public static bool LoadFromFile(string file, IPathResolver pathResolver = null)
    {
        return GameDataJsonUtility.LoadFile<LocationJson>(file, "Location", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod(pathResolver));
            ModInterface.Log.Message($"DataLoader: Loaded Location {m.Id} ({m.LocationName}) from '{f}'.");
        }, pathResolver);
    }

    public static string SaveToFile(LocationDefinition def, string dir, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        Hp2BaseMod.JsonData.Metadata.ModPathUtility.CurrentJsonDirectory = dir;
        LocationJson model;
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
        return GameDataJsonUtility.SaveJson(model, dir, $"location_{model.Id.SourceId}_{model.Id.LocalId}_{model.LocationName}");
    }

    private sealed class LocationMod : Hp2BaseMod.GameDataInfo.DataMod, IGameDataMod<LocationDefinition>
    {
        private readonly LocationJson _src;
        private readonly IGameDefinitionInfo<AudioKlip> _bgMusicInfo;
        private readonly IGameDefinitionInfo<Sprite> _finderLocationIconInfo;
        private readonly List<IGameDefinitionInfo<Sprite>> _backgroundInfos;
        private readonly List<IGameDefinitionInfo<LogicBundle>> _arriveBundleInfos;
        private readonly List<IGameDefinitionInfo<LogicBundle>> _departBundleInfos;

        public LocationMod(LocationJson src, IPathResolver pathResolver)
            : base(src.Id, src.InsertStyle, src.LoadPriority)
        {
            _src = src;

            var prevResolver = ModPathUtility.CurrentPathResolver;
            if (pathResolver != null)
            {
                ModPathUtility.CurrentPathResolver = pathResolver;
            }
            try
            {
                _bgMusicInfo = _src.BgMusic?.ToInfo();
                _finderLocationIconInfo = _src.FinderLocationIcon?.ToInfo();
                _backgroundInfos = _src.Backgrounds?.Select(s => s?.ToInfo()).ToList();
                _arriveBundleInfos = _src.ArriveBundleList?.Select(b => b?.ToInfo()).ToList();
                _departBundleInfos = _src.DepartBundleList?.Select(b => b?.ToInfo()).ToList();
            }
            finally
            {
                ModPathUtility.CurrentPathResolver = prevResolver;
            }
        }

        public void SetData(LocationDefinition def, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            ValidatedSet.SetValue(ref def.locationName, _src.LocationName, InsertStyle);
            ValidatedSet.SetValue(ref def.nonStopOptionText, _src.NonStopOptionText, InsertStyle);
            ValidatedSet.SetValue(ref def.bgYOffset, _src.BgYOffset);

            var labels = _src.SpecialLabels?.Select(l => new LocationSpecialLabelSubDefinition
            {
                labelText = l.LabelText ?? string.Empty,
                flagName = l.FlagName ?? string.Empty,
                inverse = l.Inverse
            }).ToList();
            ValidatedSet.SetValue(ref def.specialLabels, labels, InsertStyle);

            ValidatedSet.SetValue(ref def.bgMusic, _bgMusicInfo, InsertStyle, gameData, assetProvider);
            ValidatedSet.SetValue(ref def.finderLocationIcon, _finderLocationIconInfo, InsertStyle, gameData, assetProvider);
            ValidatedSet.SetListValue(ref def.backgrounds, _backgroundInfos, InsertStyle, gameData, assetProvider);
            ValidatedSet.SetListValue(ref def.arriveBundleList, _arriveBundleInfos, InsertStyle, gameData, assetProvider);
            ValidatedSet.SetListValue(ref def.departBundleList, _departBundleInfos, InsertStyle, gameData, assetProvider);

            var exp = def.GetExpansion();
            ValidatedSet.SetValue(ref exp.AllowSim, _src.AllowSim);
            ValidatedSet.SetValue(ref exp.AllowNormal, _src.AllowNormal);
            ValidatedSet.SetValue(ref exp.AllowNonStop, _src.AllowNonStop);
            ValidatedSet.SetValue(ref exp.PostBoss, _src.PostBoss);
            ValidatedSet.SetValue(ref exp.StaticBackground, _src.StaticBackground);
            ValidatedSet.SetListValue(ref exp.DateTimes, _src.DateTimes, InsertStyle);
            exp.DefaultStyle = _src.DefaultStyle;
        }

        public void RequestInternals(AssetProvider assetProvider)
        {
            _bgMusicInfo?.RequestInternals(assetProvider);
            _finderLocationIconInfo?.RequestInternals(assetProvider);
            _backgroundInfos?.ForEach(s => s?.RequestInternals(assetProvider));
            _arriveBundleInfos?.ForEach(b => b?.RequestInternals(assetProvider));
            _departBundleInfos?.ForEach(b => b?.RequestInternals(assetProvider));
        }
    }
}
