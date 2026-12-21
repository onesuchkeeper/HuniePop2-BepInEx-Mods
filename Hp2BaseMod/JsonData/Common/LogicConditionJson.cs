using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;

namespace Hp2BaseMod.JsonData.Common;

public class LogicConditionJson
{
    public LogicConditionType? Type { get; set; }
    public NumberComparisonType? ComparisonType { get; set; }
    public ClockDaytimeType? DaytimeType { get; set; }
    public DollOrientationType? DollOrientation { get; set; }
    public PuzzleAffectionType? AffectionType { get; set; }
    public PuzzleResourceType? ResourceType { get; set; }
    public SettingDifficulty? SettingDifficulty { get; set; }
    public PuzzleStatusType? DateType { get; set; }
    public string StringValue { get; set; }
    public int? IntValue { get; set; }
    public bool? Inverse { get; set; }
    public bool? BoolValue { get; set; }
    public RelativeId? LocationDefinitionId { get; set; }
    public RelativeId? GirlPairDefinitionId { get; set; }
    public RelativeId? GirlDefinitionId { get; set; }
    public RelativeId? ItemDefinitionId { get; set; }

    public LogicConditionJson() { }

    public static LogicConditionJson FromDefinition(LogicCondition def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= ModInterface.Data;

        return new LogicConditionJson
        {
            Type = def.type,
            ComparisonType = def.comparisonType,
            DaytimeType = def.daytimeType,
            DollOrientation = def.dollOrientation,
            AffectionType = def.affectionType,
            ResourceType = def.resourceType,
            SettingDifficulty = def.settingDifficulty,
            DateType = def.dateType,
            StringValue = def.stringValue,
            IntValue = def.intValue,
            Inverse = def.inverse,
            BoolValue = def.boolValue,
            LocationDefinitionId = GetIdOrNull(def.locationDefinition, modData),
            GirlPairDefinitionId = GetIdOrNull(def.girlPairDefinition, modData),
            GirlDefinitionId = GetIdOrNull(def.girlDefinition, modData),
            ItemDefinitionId = GetIdOrNull(def.itemDefinition, modData)
        };
    }

    public IGameDefinitionInfo<LogicCondition> ToInfo() => new LogicConditionInfo
    {
        Type = Type,
        ComparisonType = ComparisonType,
        DaytimeType = DaytimeType,
        DollOrientation = DollOrientation,
        AffectionType = AffectionType,
        ResourceType = ResourceType,
        SettingDifficulty = SettingDifficulty,
        DateType = DateType,
        StringValue = StringValue,
        IntValue = IntValue,
        Inverse = Inverse,
        BoolValue = BoolValue,
        LocationDefinitionID = LocationDefinitionId,
        GirlPairDefinitionID = GirlPairDefinitionId,
        GirlDefinitionID = GirlDefinitionId,
        ItemDefinitionID = ItemDefinitionId
    };

    private static RelativeId? GetIdOrNull(Definition def, ModData modData)
    {
        if (def == null) return null;
        return modData != null ? modData.GetDataId(def) : new RelativeId(-1, def.id);
    }
}
