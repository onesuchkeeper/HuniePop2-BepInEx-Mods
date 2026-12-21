using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.Ailments;

public class AilmentHintJson
{
    public AilmentHintType HintType { get; set; }
    public int TriggerIndex { get; set; }
    public string PreText { get; set; }
    public string PostText { get; set; }
    public string FlagName { get; set; }
    public AilmentHintFlagType FlagType { get; set; }
    public bool BoolValue { get; set; }

    public static AilmentHintJson FromDefinition(AilmentHintSubDefinition def) => def == null ? null : new AilmentHintJson
    {
        HintType = def.hintType,
        TriggerIndex = def.triggerIndex,
        PreText = def.preText,
        PostText = def.postText,
        FlagName = def.flagName,
        FlagType = def.flagType,
        BoolValue = def.boolValue
    };

    public AilmentHintSubDefinition ToDefinition() => new()
    {
        hintType = HintType,
        triggerIndex = TriggerIndex,
        preText = PreText ?? string.Empty,
        postText = PostText ?? string.Empty,
        flagName = FlagName ?? string.Empty,
        flagType = FlagType,
        boolValue = BoolValue
    };
}

public class MoveConditionJson
{
    public MoveConditionType? Type { get; set; }
    public MoveConditionTokenType? TokenType { get; set; }
    public PuzzleResourceType? ResourceType { get; set; }
    public NumberComparisonType? Comparison { get; set; }
    public RelativeId? TokenDefinitionId { get; set; }
    public int? Val { get; set; }
    public bool? BoolValue { get; set; }
    public bool? Inverse { get; set; }

    public static MoveConditionJson FromDefinition(MoveCondition def, ModData modData = null) => def == null ? null : new MoveConditionJson
    {
        Type = def.type,
        TokenType = def.tokenType,
        ResourceType = def.resourceType,
        Comparison = def.comparison,
        TokenDefinitionId = GameDataJsonUtility.GetIdOrNull(def.tokenDefinition, modData),
        Val = def.val,
        BoolValue = def.boolValue,
        Inverse = def.inverse
    };

    public IGameDefinitionInfo<MoveCondition> ToInfo() => new MoveConditionInfo
    {
        Type = Type,
        TokenType = TokenType,
        ResourceType = ResourceType,
        Comparison = Comparison,
        TokenDefinitionID = TokenDefinitionId,
        Val = Val,
        BoolValue = BoolValue,
        Inverse = Inverse
    };
}

public class MatchConditionJson
{
    public MatchConditionType? Type { get; set; }
    public MatchConditionTokenType? TokenType { get; set; }
    public PuzzleResourceType? ResourceType { get; set; }
    public NumberComparisonType? Comparison { get; set; }
    public int? Val { get; set; }
    public RelativeId? TokenDefinitionId { get; set; }
    public bool? BoolValue { get; set; }
    public bool? Inverse { get; set; }

    public static MatchConditionJson FromDefinition(MatchCondition def, ModData modData = null) => def == null ? null : new MatchConditionJson
    {
        Type = def.type,
        TokenType = def.tokenType,
        ResourceType = def.resourceType,
        Comparison = def.comparison,
        Val = def.val,
        TokenDefinitionId = GameDataJsonUtility.GetIdOrNull(def.tokenDefinition, modData),
        BoolValue = def.boolValue,
        Inverse = def.inverse
    };

    public IGameDefinitionInfo<MatchCondition> ToInfo() => new MatchConditionInfo
    {
        Type = Type,
        TokenType = TokenType,
        ResourceType = ResourceType,
        Comparison = Comparison,
        Val = Val,
        TokenDefinitionID = TokenDefinitionId,
        BoolValue = BoolValue,
        Inverse = Inverse
    };
}

public class GirlConditionJson
{
    public GirlConditionType? Type { get; set; }
    public RelativeId? AilmentDefinitionId { get; set; }
    public bool? OtherGirl { get; set; }
    public bool? Inverse { get; set; }

    public static GirlConditionJson FromDefinition(GirlCondition def, ModData modData = null) => def == null ? null : new GirlConditionJson
    {
        Type = def.type,
        AilmentDefinitionId = GameDataJsonUtility.GetIdOrNull(def.ailmentDefinition, modData),
        OtherGirl = def.otherGirl,
        Inverse = def.inverse
    };

    public IGameDefinitionInfo<GirlCondition> ToInfo() => new GirlConditionInfo
    {
        Type = Type,
        AilmentDefinitionID = AilmentDefinitionId,
        OtherGirl = OtherGirl,
        Inverse = Inverse
    };
}

public class GiftConditionJson
{
    public GiftConditionType? Type { get; set; }
    public ItemDateGiftType? DateGiftType { get; set; }
    public RelativeId? ItemDefinitionId { get; set; }
    public bool? Inverse { get; set; }

    public static GiftConditionJson FromDefinition(GiftCondition def, ModData modData = null) => def == null ? null : new GiftConditionJson
    {
        Type = def.type,
        DateGiftType = def.dateGiftType,
        ItemDefinitionId = GameDataJsonUtility.GetIdOrNull(def.itemDefinition, modData),
        Inverse = def.inverse
    };

    public IGameDefinitionInfo<GiftCondition> ToInfo() => new GiftConditionInfo
    {
        Type = Type,
        DateGiftType = DateGiftType,
        ItemDefinitionID = ItemDefinitionId,
        Inverse = Inverse
    };
}

public class MatchModifierJson
{
    public NumberCombineOperation? PointsOperation { get; set; }
    public NumberCombineOperation? PointsOperation2 { get; set; }
    public float? PointsFactor { get; set; }
    public float? PointsFactor2 { get; set; }
    public RelativeId? TokenDefinitionId { get; set; }
    public RelativeId? ReplaceDefinitionId { get; set; }
    public bool? Absorb { get; set; }
    public bool? AbsorbAltGirl { get; set; }
    public bool? ReplacePriority { get; set; }
    public bool? SkipMostFavFactor { get; set; }
    public bool? SkipLeastFavFactor { get; set; }
    public bool? PointsOp { get; set; }
    public bool? PointsOp2 { get; set; }

    public static MatchModifierJson FromDefinition(MatchModifier def, ModData modData = null) => def == null ? null : new MatchModifierJson
    {
        PointsOperation = def.pointsOperation,
        PointsOperation2 = def.pointsOperation2,
        PointsFactor = def.pointsFactor,
        PointsFactor2 = def.pointsFactor2,
        TokenDefinitionId = GameDataJsonUtility.GetIdOrNull(def.tokenDefinition, modData),
        ReplaceDefinitionId = GameDataJsonUtility.GetIdOrNull(def.replaceDefinition, modData),
        Absorb = def.absorb,
        AbsorbAltGirl = def.absorbAltGirl,
        ReplacePriority = def.replacePriority,
        SkipMostFavFactor = def.skipMostFavFactor,
        SkipLeastFavFactor = def.skipLeastFavFactor,
        PointsOp = def.pointsOp,
        PointsOp2 = def.pointsOp2
    };

    public IGameDefinitionInfo<MatchModifier> ToInfo() => new MatchModifierInfo
    {
        PointsOperation = PointsOperation,
        PointsOperation2 = PointsOperation2,
        PointsFactor = PointsFactor,
        PointsFactor2 = PointsFactor2,
        TokenDefinitionID = TokenDefinitionId,
        ReplaceDefinitionID = ReplaceDefinitionId,
        Absorb = Absorb,
        AbsorbAltGirl = AbsorbAltGirl,
        ReplacePriority = ReplacePriority,
        SkipMostFavFactor = SkipMostFavFactor,
        SkipLeastFavFactor = SkipLeastFavFactor,
        PointsOp = PointsOp,
        PointsOp2 = PointsOp2
    };
}

public class AilmentStepJson
{
    public AilmentStepType? StepType { get; set; }
    public AilmentFlagType? FlagType { get; set; }
    public NumberComparisonType? ComparisonType { get; set; }
    public string StringValue { get; set; }
    public int? IntValue { get; set; }
    public RelativeId? AbilityDefinitionId { get; set; }
    public bool? BoolValue { get; set; }
    public MoveModifier MoveModifier { get; set; }
    public MatchModifierJson MatchModifier { get; set; }
    public GiftModifier GiftModifier { get; set; }
    public List<GirlConditionJson> GirlConditions { get; set; } = new();
    public List<MoveConditionJson> MoveConditions { get; set; } = new();
    public List<MatchConditionJson> MatchConditions { get; set; } = new();
    public List<GiftConditionJson> GiftConditions { get; set; } = new();

    public static AilmentStepJson FromDefinition(AilmentStepSubDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        return new AilmentStepJson
        {
            StepType = def.stepType,
            FlagType = def.flagType,
            ComparisonType = def.comparisonType,
            StringValue = def.stringValue,
            IntValue = def.intValue,
            AbilityDefinitionId = GameDataJsonUtility.GetIdOrNull(def.abilityDefinition, modData),
            BoolValue = def.boolValue,
            MoveModifier = def.moveModifier,
            MatchModifier = MatchModifierJson.FromDefinition(def.matchModifier, modData),
            GiftModifier = def.giftModifier,
            GirlConditions = def.girlConditions?.Select(c => GirlConditionJson.FromDefinition(c, modData)).Where(x => x != null).ToList() ?? new(),
            MoveConditions = def.moveConditions?.Select(c => MoveConditionJson.FromDefinition(c, modData)).Where(x => x != null).ToList() ?? new(),
            MatchConditions = def.matchConditions?.Select(c => MatchConditionJson.FromDefinition(c, modData)).Where(x => x != null).ToList() ?? new(),
            GiftConditions = def.giftConditions?.Select(c => GiftConditionJson.FromDefinition(c, modData)).Where(x => x != null).ToList() ?? new()
        };
    }

    public IGameDefinitionInfo<AilmentStepSubDefinition> ToInfo() => new AilmentStepInfo
    {
        StepType = StepType,
        FlagType = FlagType,
        ComparisonType = ComparisonType,
        StringValue = StringValue,
        IntValue = IntValue,
        AbilityDefinitionID = AbilityDefinitionId,
        BoolValue = BoolValue,
        MoveModifier = MoveModifier,
        MatchModifierInfo = MatchModifier?.ToInfo(),
        GiftModifier = GiftModifier,
        GirlConditionInfos = GirlConditions?.Select(c => c?.ToInfo()).Where(x => x != null).ToList(),
        MoveConditionInfos = MoveConditions?.Select(c => c?.ToInfo()).Where(x => x != null).ToList(),
        MatchConditionInfos = MatchConditions?.Select(c => c?.ToInfo()).Where(x => x != null).ToList(),
        GiftConditionInfos = GiftConditions?.Select(c => c?.ToInfo()).Where(x => x != null).ToList()
    };
}

public class AilmentTriggerJson
{
    public AilmentTriggerType? TriggerType { get; set; }
    public AilmentTriggerStepsProcessType? StepsProcessType { get; set; }
    public float? PerentChance { get; set; }
    public int? ThresholdValue { get; set; }
    public int? ExecuteLimit { get; set; }
    public int? VerbalizedIndex { get; set; }
    public bool? FocusMatters { get; set; }
    public bool? OnUnfocused { get; set; }
    public bool? ExhaustionMatters { get; set; }
    public bool? OnExhausted { get; set; }
    public bool? UpsetMatters { get; set; }
    public bool? OnUpset { get; set; }
    public bool? ThresholdPersistent { get; set; }
    public bool? DefaultDisabled { get; set; }
    public bool? Audibalized { get; set; }
    public bool? Verbalized { get; set; }
    public List<AilmentStepJson> Steps { get; set; } = new();

    public static AilmentTriggerJson FromDefinition(AilmentTriggerSubDefinition def, ModData modData = null) => def == null ? null : new AilmentTriggerJson
    {
        TriggerType = def.triggerType,
        StepsProcessType = def.stepsProcessType,
        PerentChance = def.perentChance,
        ThresholdValue = def.thresholdValue,
        ExecuteLimit = def.executeLimit,
        VerbalizedIndex = def.verbalizedIndex,
        FocusMatters = def.focusMatters,
        OnUnfocused = def.onUnfocused,
        ExhaustionMatters = def.exhaustionMatters,
        OnExhausted = def.onExhausted,
        UpsetMatters = def.upsetMatters,
        OnUpset = def.onUpset,
        ThresholdPersistent = def.thresholdPersistent,
        DefaultDisabled = def.defaultDisabled,
        Audibalized = def.audibalized,
        Verbalized = def.verbalized,
        Steps = def.steps?.Select(s => AilmentStepJson.FromDefinition(s, modData)).Where(x => x != null).ToList() ?? new()
    };

    public IGameDefinitionInfo<AilmentTriggerSubDefinition> ToInfo() => new AilmentTriggerInfo
    {
        TriggerType = TriggerType,
        StepsProcessType = StepsProcessType,
        PerentChance = PerentChance,
        ThresholdValue = ThresholdValue,
        ExecuteLimit = ExecuteLimit,
        VerbalizedIndex = VerbalizedIndex,
        FocusMatters = FocusMatters,
        OnUnfocused = OnUnfocused,
        ExhaustionMatters = ExhaustionMatters,
        OnExhausted = OnExhausted,
        UpsetMatters = UpsetMatters,
        OnUpset = OnUpset,
        ThresholdPersistent = ThresholdPersistent,
        DefaultDisabled = DefaultDisabled,
        Audibalized = Audibalized,
        Verbalized = Verbalized,
        StepInfos = Steps?.Select(s => s?.ToInfo()).Where(x => x != null).ToList()
    };
}

public class AilmentJson
{
    public RelativeId Id { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }

    public RelativeId? ItemDefinitionId { get; set; }
    public bool? PersistentFlags { get; set; }
    public AilmentEnableType? EnableType { get; set; }
    public RelativeId? EnableAbilityDefId { get; set; }
    public int? EnableTriggerIndex { get; set; }
    public RelativeId? EnableTokenDefId { get; set; }
    public int? EnableIntVal { get; set; }
    public float? EnableFloatVal { get; set; }
    public bool? EnableBoolVal { get; set; }
    public string EnableStringVal { get; set; }
    public RelativeId? DisableAbilityDefId { get; set; }

    public List<AilmentHintJson> Hints { get; set; } = new();
    public List<AilmentTriggerJson> Triggers { get; set; } = new();

    public AilmentJson() { }

    public static AilmentJson FromDefinition(AilmentDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= GameDataJsonUtility.SafeModData();
        return new AilmentJson
        {
            Id = GameDataJsonUtility.GetId(def, modData),
            ItemDefinitionId = GameDataJsonUtility.GetIdOrNull(def.itemDefinition, modData),
            PersistentFlags = def.persistentFlags,
            EnableType = def.enableType,
            EnableAbilityDefId = GameDataJsonUtility.GetIdOrNull(def.enableAbilityDef, modData),
            EnableTriggerIndex = def.enableTriggerIndex,
            EnableTokenDefId = GameDataJsonUtility.GetIdOrNull(def.enableTokenDef, modData),
            EnableIntVal = def.enableIntVal,
            EnableFloatVal = def.enableFloatVal,
            EnableBoolVal = def.enableBoolVal,
            EnableStringVal = def.enableStringVal,
            DisableAbilityDefId = GameDataJsonUtility.GetIdOrNull(def.disableAbilityDef, modData),
            Hints = def.hints?.Select(AilmentHintJson.FromDefinition).Where(x => x != null).ToList() ?? new(),
            Triggers = def.triggers?.Select(t => AilmentTriggerJson.FromDefinition(t, modData)).Where(x => x != null).ToList() ?? new()
        };
    }

    public IGameDataMod<AilmentDefinition> ToDataMod() => new AilmentMod(this);

    public static void LoadFromDirectory(string dir)
    {
        GameDataJsonUtility.LoadDirectory<AilmentJson>(dir, "Ailment", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod());
            ModInterface.Log.Message($"DataLoader: Loaded Ailment {m.Id} from '{f}'.");
        });
    }

    public static string SaveToFile(AilmentDefinition def, string dir, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        var model = FromDefinition(def);
        model.InsertStyle = insertStyle;
        model.LoadPriority = priority;
        return GameDataJsonUtility.SaveJson(model, dir, $"ailment_{model.Id.SourceId}_{model.Id.LocalId}_{def.name}");
    }

    private sealed class AilmentMod : Hp2BaseMod.GameDataInfo.DataMod, IGameDataMod<AilmentDefinition>
    {
        private readonly AilmentJson _src;

        public AilmentMod(AilmentJson src) : base(src.Id, src.InsertStyle, src.LoadPriority) => _src = src;

        public void SetData(AilmentDefinition def, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            ValidatedSet.SetValue(ref def.persistentFlags, _src.PersistentFlags);
            ValidatedSet.SetValue(ref def.enableType, _src.EnableType);
            ValidatedSet.SetValue(ref def.enableTriggerIndex, _src.EnableTriggerIndex);
            ValidatedSet.SetValue(ref def.enableIntVal, _src.EnableIntVal);
            ValidatedSet.SetValue(ref def.enableFloatVal, _src.EnableFloatVal);
            ValidatedSet.SetValue(ref def.enableBoolVal, _src.EnableBoolVal);
            ValidatedSet.SetValue(ref def.enableStringVal, _src.EnableStringVal, InsertStyle);

            ValidatedSet.SetValue(ref def.itemDefinition, gameData.GetItem(_src.ItemDefinitionId), InsertStyle);
            ValidatedSet.SetValue(ref def.enableTokenDef, gameData.GetToken(_src.EnableTokenDefId), InsertStyle);
            ValidatedSet.SetValue(ref def.enableAbilityDef, gameData.GetAbility(_src.EnableAbilityDefId), InsertStyle);
            ValidatedSet.SetValue(ref def.disableAbilityDef, gameData.GetAbility(_src.DisableAbilityDefId), InsertStyle);

            var hints = _src.Hints?.Select(h => h?.ToDefinition()).Where(x => x != null).ToList();
            ValidatedSet.SetListValue(ref def.hints, hints, InsertStyle);
            ValidatedSet.SetListValue(ref def.triggers, _src.Triggers?.Select(t => t?.ToInfo()).ToList(), InsertStyle, gameData, assetProvider);
        }

        public void RequestInternals(AssetProvider assetProvider)
        {
            if (_src.Triggers == null) return;
            foreach (var t in _src.Triggers)
            {
                t?.ToInfo()?.RequestInternals(assetProvider);
            }
        }
    }
}
