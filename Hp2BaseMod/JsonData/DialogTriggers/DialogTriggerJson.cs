using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.JsonData.Cutscenes;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.DialogTriggers;

public class DialogTriggerGirlLinesJson
{
    public RelativeId GirlId { get; set; }
    public List<DialogLineJson> Lines { get; set; } = new();
}

public class DialogTriggerJson
{
    public RelativeId Id { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }
    public DialogTriggerForceType? ForceType { get; set; }
    public RelativeId? ResponseTriggerDefinitionId { get; set; }
    public int? Priority { get; set; }
    public List<DialogTriggerGirlLinesJson> LinesByGirl { get; set; }

    public DialogTriggerJson() { }

    public static DialogTriggerJson FromDefinition(DialogTriggerDefinition def, ModData modData = null, bool includeLines = false)
    {
        if (def == null) return null;
        modData ??= GameDataJsonUtility.SafeModData();

        var json = new DialogTriggerJson
        {
            Id = GameDataJsonUtility.GetId(def, modData),
            ForceType = def.forceType,
            ResponseTriggerDefinitionId = GameDataJsonUtility.GetIdOrNull(def.responseTriggerDefinition, modData),
            Priority = def.priority
        };

        if (includeLines && def.dialogLineSets != null && Game.Data?.Girls != null)
        {
            json.LinesByGirl = new List<DialogTriggerGirlLinesJson>();
            var girls = Game.Data.Girls.GetAll();
            if (girls != null)
            {
                foreach (var g in girls)
                {
                    if (g == null) continue;
                    var gid = GameDataJsonUtility.GetId(g, modData);
                    if (!ExpandedGirlDefinition.DialogTriggerIndexes.TryGetIndex(gid, out var slotIdx)) continue;
                    if (slotIdx < 0 || slotIdx >= def.dialogLineSets.Count) continue;
                    var lineSet = def.dialogLineSets[slotIdx];
                    if (lineSet?.dialogLines == null || lineSet.dialogLines.Count == 0) continue;

                    json.LinesByGirl.Add(new DialogTriggerGirlLinesJson
                    {
                        GirlId = gid,
                        Lines = lineSet.dialogLines.Select(l => DialogLineJson.FromDefinition(l)).ToList()
                    });
                }
            }
        }

        return json;
    }

    public IGameDataMod<DialogTriggerDefinition> ToDataMod() => new DialogTriggerMod(this);

    public static void LoadFromDirectory(string dir)
    {
        GameDataJsonUtility.LoadDirectory<DialogTriggerJson>(dir, "DialogTrigger", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod());
            ModInterface.Log.Message($"DataLoader: Loaded DialogTrigger {m.Id} from '{f}'.");
        });
    }

    public static string SaveToFile(DialogTriggerDefinition def, string dir, bool includeLines = true, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        Hp2BaseMod.JsonData.Metadata.ModPathUtility.CurrentJsonDirectory = dir;
        DialogTriggerJson model;
        try
        {
            model = FromDefinition(def, includeLines: includeLines);
        }
        finally
        {
            Hp2BaseMod.JsonData.Metadata.ModPathUtility.CurrentJsonDirectory = null;
        }
        model.InsertStyle = insertStyle;
        model.LoadPriority = priority;
        return GameDataJsonUtility.SaveJson(model, dir, $"dialogtrigger_{model.Id.SourceId}_{model.Id.LocalId}_{def.name}");
    }

    private sealed class DialogTriggerMod : Hp2BaseMod.GameDataInfo.DataMod, IGameDataMod<DialogTriggerDefinition>
    {
        private readonly DialogTriggerJson _src;

        public DialogTriggerMod(DialogTriggerJson src) : base(src.Id, src.InsertStyle, src.LoadPriority) => _src = src;

        public void SetData(DialogTriggerDefinition def, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            ValidatedSet.SetValue(ref def.forceType, _src.ForceType);
            ValidatedSet.SetValue(ref def.priority, _src.Priority);
            ValidatedSet.SetValue(ref def.responseTriggerDefinition,
                gameData.GetDialogTrigger(_src.ResponseTriggerDefinitionId), InsertStyle);

            if (_src.LinesByGirl != null)
            {
                var exp = def.GetExpansion();
                foreach (var entry in _src.LinesByGirl)
                {
                    if (entry?.Lines == null) continue;
                    var lineSet = exp.GetLineSetOrNew(def, entry.GirlId);
                    lineSet.dialogLines ??= new List<DialogLine>();
                    while (lineSet.dialogLines.Count < entry.Lines.Count)
                    {
                        lineSet.dialogLines.Add(new DialogLine());
                    }

                    for (int i = 0; i < entry.Lines.Count; i++)
                    {
                        if (entry.Lines[i] == null) continue;
                        if (lineSet.dialogLines[i] == null) lineSet.dialogLines[i] = new DialogLine();
                        entry.Lines[i].ToDataMod(entry.GirlId).SetData(lineSet.dialogLines[i], gameData, assetProvider);
                    }
                }
            }
        }

        public void RequestInternals(AssetProvider assetProvider)
        {
            if (_src.LinesByGirl == null) return;
            foreach (var entry in _src.LinesByGirl)
            {
                if (entry?.Lines == null) continue;
                foreach (var line in entry.Lines)
                {
                    line?.ToDataMod(entry.GirlId)?.RequestInternals(assetProvider);
                }
            }
        }
    }
}
