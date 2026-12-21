using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.Cutscenes;

public class CutsceneJson
{
    public RelativeId Id { get; set; }
    public string Name { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }
    public CutsceneCleanUpType? CleanUpType { get; set; }
    public List<CutsceneStepJson> Steps { get; set; } = new();

    public CutsceneJson() { }

    public static CutsceneJson FromDefinition(CutsceneDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= ModInterface.Data;

        return new CutsceneJson
        {
            Id = modData != null ? modData.GetDataId(def) : new RelativeId(-1, def.id),
            Name = def.name,
            InsertStyle = InsertStyle.replace,
            LoadPriority = 0,
            CleanUpType = def.cleanUpType,
            Steps = def.steps?.Select(s => CutsceneStepJson.FromDefinition(s, modData)).ToList() ?? new()
        };
    }

    public CutsceneDataMod ToDataMod()
    {
        return new CutsceneDataMod(Id, InsertStyle, LoadPriority)
        {
            Name = Name,
            CleanUpType = CleanUpType,
            Steps = Steps?.Select(s => s.ToInfo()).ToList()
        };
    }

    public void ApplyToDefinition(
        CutsceneDefinition def,
        GameDefinitionProvider gameDataProvider = null,
        AssetProvider assetProvider = null)
    {
        if (def == null) return;
        gameDataProvider ??= ModInterface.GameData;
        assetProvider ??= ModInterface.Assets;

        ToDataMod().SetData(def, gameDataProvider, assetProvider);
    }
}
