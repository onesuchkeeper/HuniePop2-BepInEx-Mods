using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;

namespace Hp2BaseMod.JsonData.Common;

public class LogicActionJson
{
    public LogicActionType? Type { get; set; }
    public PuzzleAffectionType? AffectionType { get; set; }
    public PuzzleResourceType? ResourceType { get; set; }
    public PuzzleGameState? PuzzleState { get; set; }
    public string StringValue { get; set; }
    public float? FloatValue { get; set; }
    public int? IntValue { get; set; }
    public bool? BoolValue { get; set; }
    public RelativeId? LocationDefinitionId { get; set; }
    public RelativeId? GirlPairDefinitionId { get; set; }
    public RelativeId? CutsceneDefinitionId { get; set; }
    public RelativeId? ItemDefinitionId { get; set; }
    public RelativeId? GirlDefinitionId { get; set; }
    public AudioKlipJson BackgroundMusic { get; set; }

    public LogicActionJson() { }

    public static LogicActionJson FromDefinition(LogicAction def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= ModInterface.Data;

        return new LogicActionJson
        {
            Type = def.type,
            AffectionType = def.affectionType,
            ResourceType = def.resourceType,
            PuzzleState = def.puzzleState,
            StringValue = def.stringValue,
            FloatValue = def.floatValue,
            IntValue = def.intValue,
            BoolValue = def.boolValue,
            LocationDefinitionId = GetIdOrNull(def.locationDefinition, modData),
            GirlPairDefinitionId = GetIdOrNull(def.girlPairDefinition, modData),
            CutsceneDefinitionId = GetIdOrNull(def.cutsceneDefinition, modData),
            ItemDefinitionId = GetIdOrNull(def.itemDefinition, modData),
            GirlDefinitionId = GetIdOrNull(def.girlDefinition, modData),
            BackgroundMusic = AudioKlipJson.FromDefinition(def.backgroundMusic)
        };
    }

    public IGameDefinitionInfo<LogicAction> ToInfo() => new LogicActionInfo
    {
        Type = Type,
        AffectionType = AffectionType,
        ResourceType = ResourceType,
        PuzzleState = PuzzleState,
        StringValue = StringValue,
        FloatValue = FloatValue,
        IntValue = IntValue,
        BoolValue = BoolValue,
        LocationDefinitionId = LocationDefinitionId,
        GirlPairDefinitionID = GirlPairDefinitionId,
        CutsceneDefinitionID = CutsceneDefinitionId,
        ItemDefinitionID = ItemDefinitionId,
        GirlDefinitionID = GirlDefinitionId,
        BackgroundMusic = BackgroundMusic?.ToInfo()
    };

    private static RelativeId? GetIdOrNull(Definition def, ModData modData)
    {
        if (def == null) return null;
        return modData != null ? modData.GetDataId(def) : new RelativeId(-1, def.id);
    }
}
