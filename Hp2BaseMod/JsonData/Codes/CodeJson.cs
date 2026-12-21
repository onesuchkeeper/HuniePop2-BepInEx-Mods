using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.Codes;

public class CodeJson
{
    public RelativeId Id { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }
    public CodeType? CodeType { get; set; }
    public string CodeHash { get; set; }
    public string OnMessage { get; set; }
    public string OffMessage { get; set; }
    public bool? Disabled { get; set; }

    public CodeJson() { }

    public static CodeJson FromDefinition(CodeDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        return new CodeJson
        {
            Id = GameDataJsonUtility.GetId(def, modData),
            CodeType = def.codeType,
            CodeHash = def.codeHash,
            OnMessage = def.onMessage,
            OffMessage = def.offMessage,
            Disabled = def.disabled
        };
    }

    public IGameDataMod<CodeDefinition> ToDataMod() => new CodeMod(this);

    public static void LoadFromDirectory(string dir)
    {
        GameDataJsonUtility.LoadDirectory<CodeJson>(dir, "Code", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod());
            ModInterface.Log.Message($"DataLoader: Loaded Code {m.Id} from '{f}'.");
        });
    }

    public static string SaveToFile(CodeDefinition def, string dir, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        var model = FromDefinition(def);
        model.InsertStyle = insertStyle;
        model.LoadPriority = priority;
        return GameDataJsonUtility.SaveJson(model, dir, $"code_{model.Id.SourceId}_{model.Id.LocalId}");
    }

    private sealed class CodeMod : Hp2BaseMod.GameDataInfo.DataMod, IGameDataMod<CodeDefinition>
    {
        private readonly CodeJson _src;

        public CodeMod(CodeJson src) : base(src.Id, src.InsertStyle, src.LoadPriority) => _src = src;

        public void SetData(CodeDefinition def, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            ValidatedSet.SetValue(ref def.codeType, _src.CodeType);
            ValidatedSet.SetValue(ref def.codeHash, _src.CodeHash, InsertStyle);
            ValidatedSet.SetValue(ref def.onMessage, _src.OnMessage, InsertStyle);
            ValidatedSet.SetValue(ref def.offMessage, _src.OffMessage, InsertStyle);
            ValidatedSet.SetValue(ref def.disabled, _src.Disabled);
        }

        public void RequestInternals(AssetProvider assetProvider) { }
    }
}
