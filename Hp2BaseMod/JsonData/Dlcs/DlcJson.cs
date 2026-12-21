using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.Dlcs;

public class DlcJson
{
    public RelativeId Id { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }
    public string DlcName { get; set; }

    public DlcJson() { }

    public static DlcJson FromDefinition(DlcDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        return new DlcJson
        {
            Id = GameDataJsonUtility.GetId(def, modData),
            DlcName = def.dlcName
        };
    }

    public IGameDataMod<DlcDefinition> ToDataMod() => new DlcMod(this);

    public static void LoadFromDirectory(string dir)
    {
        GameDataJsonUtility.LoadDirectory<DlcJson>(dir, "DLC", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod());
            ModInterface.Log.Message($"DataLoader: Loaded DLC {m.Id} ({m.DlcName}) from '{f}'.");
        });
    }

    public static string SaveToFile(DlcDefinition def, string dir, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        var model = FromDefinition(def);
        model.InsertStyle = insertStyle;
        model.LoadPriority = priority;
        return GameDataJsonUtility.SaveJson(model, dir, $"dlc_{model.Id.SourceId}_{model.Id.LocalId}_{model.DlcName}");
    }

    private sealed class DlcMod : Hp2BaseMod.GameDataInfo.DataMod, IGameDataMod<DlcDefinition>
    {
        private readonly DlcJson _src;

        public DlcMod(DlcJson src) : base(src.Id, src.InsertStyle, src.LoadPriority) => _src = src;

        public void SetData(DlcDefinition def, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            ValidatedSet.SetValue(ref def.dlcName, _src.DlcName, InsertStyle);
        }

        public void RequestInternals(AssetProvider assetProvider) { }
    }
}
