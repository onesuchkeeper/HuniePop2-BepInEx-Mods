using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.Abilities;

public class TokenConditionJson
{
    public TokenConditionType? Type { get; set; }
    public TokenConditionTokenType? TokenType { get; set; }
    public NumberComparisonType? Comparison { get; set; }
    public string Val { get; set; }
    public RelativeId? TokenDefinitionId { get; set; }
    public bool? OppositeGirl { get; set; }
    public bool? Inverse { get; set; }

    public static TokenConditionJson FromDefinition(TokenCondition def, ModData modData = null)
    {
        if (def == null) return null;
        return new TokenConditionJson
        {
            Type = def.type,
            TokenType = def.tokenType,
            Comparison = def.comparison,
            Val = def.val,
            TokenDefinitionId = GameDataJsonUtility.GetIdOrNull(def.tokenDefinition, modData),
            OppositeGirl = def.oppositeGirl,
            Inverse = def.inverse
        };
    }

    public IGameDefinitionInfo<TokenCondition> ToInfo() => new TokenConditionInfo
    {
        Type = Type,
        TokenType = TokenType,
        Comparison = Comparison,
        Val = Val,
        TokenDefinitionID = TokenDefinitionId,
        OppositeGirl = OppositeGirl,
        Inverse = Inverse
    };
}

public class TokenConditionSetJson
{
    public List<TokenConditionJson> Conditions { get; set; } = new();

    public static TokenConditionSetJson FromDefinition(TokenConditionSet def, ModData modData = null)
    {
        if (def == null) return null;
        return new TokenConditionSetJson
        {
            Conditions = def.conditions?.Select(c => TokenConditionJson.FromDefinition(c, modData)).Where(x => x != null).ToList() ?? new()
        };
    }

    public IGameDefinitionInfo<TokenConditionSet> ToInfo() => new TokenConditionSetInfo
    {
        Conditions = Conditions?.Select(c => c?.ToInfo()).Where(x => x != null).ToList()
    };
}

public class AbilityStepJson
{
    public AbilityStepType? StepType { get; set; }
    public AbilityStepValueType? ValueType { get; set; }
    public AbilityStepConditionType? ConditionType { get; set; }
    public AbilityStepVisualEffectType? VisualEffectType { get; set; }
    public AbilityStepVisualEffectEnergyType? EnergyType { get; set; }
    public AbilityStepAilmentAlterType? AilmentAlterType { get; set; }
    public AbilityStepAilmentTargetType? AilmentTargetType { get; set; }
    public PuzzleResourceType? ResourceType { get; set; }
    public PuzzleAffectionType? AffectionType { get; set; }
    public NumberCombineOperation? CombineOperation { get; set; }
    public GirlValueType? GirlValueType { get; set; }
    public ItemType? AilmentItemType { get; set; }

    public string Handle { get; set; }
    public string ValueRef { get; set; }
    public string PuzzleSetRef { get; set; }
    public string MinRequirement { get; set; }
    public string Min { get; set; }
    public string Max { get; set; }
    public string Limit { get; set; }
    public string SplashText { get; set; }

    public float? PercentOfValue { get; set; }
    public int? AilmentIndex { get; set; }
    public RelativeId? AilmentDefinitionId { get; set; }
    public RelativeId? EnergyDefinitionId { get; set; }

    public bool? Negative { get; set; }
    public bool? OppositeGirl { get; set; }
    public bool? ResourceMaxValue { get; set; }
    public bool? Merged { get; set; }
    public bool? FlatMerge { get; set; }
    public bool? OrCheck { get; set; }
    public bool? Weighted { get; set; }

    public TokenConditionSetJson TokenConditionSet { get; set; }
    public AudioKlipJson AudioKlip { get; set; }
    public List<string> CombineValues { get; set; }
    public List<RelativeId?> TokenDefinitionIds { get; set; }

    public static AbilityStepJson FromDefinition(AbilityStepSubDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= GameDataJsonUtility.SafeModData();
        return new AbilityStepJson
        {
            StepType = def.stepType,
            ValueType = def.valueType,
            ConditionType = def.conditionType,
            VisualEffectType = def.visualEffectType,
            EnergyType = def.energyType,
            AilmentAlterType = def.ailmentAlterType,
            AilmentTargetType = def.ailmentTargetType,
            ResourceType = def.resourceType,
            AffectionType = def.affectionType,
            CombineOperation = def.combineOperation,
            GirlValueType = def.girlValueType,
            AilmentItemType = def.ailmentItemType,
            Handle = def.handle,
            ValueRef = def.valueRef,
            PuzzleSetRef = def.puzzleSetRef,
            MinRequirement = def.minRequirement,
            Min = def.min,
            Max = def.max,
            Limit = def.limit,
            SplashText = def.splashText,
            PercentOfValue = def.percentOfValue,
            AilmentIndex = def.ailmentIndex,
            AilmentDefinitionId = GameDataJsonUtility.GetIdOrNull(def.ailmentDefinition, modData),
            EnergyDefinitionId = GameDataJsonUtility.GetIdOrNull(def.energyDefinition, modData),
            Negative = def.negative,
            OppositeGirl = def.oppositeGirl,
            ResourceMaxValue = def.resourceMaxValue,
            Merged = def.merged,
            FlatMerge = def.flatMerge,
            OrCheck = def.orCheck,
            Weighted = def.weighted,
            TokenConditionSet = TokenConditionSetJson.FromDefinition(def.tokenConditionSet, modData),
            AudioKlip = AudioKlipJson.FromDefinition(def.audioKlip),
            CombineValues = def.combineValues != null ? new List<string>(def.combineValues) : null,
            TokenDefinitionIds = def.tokenDefinitions?.Select(t => GameDataJsonUtility.GetIdOrNull(t, modData)).ToList()
        };
    }

    public IGameDefinitionInfo<AbilityStepSubDefinition> ToInfo() => new AbilityStepInfo
    {
        StepType = StepType,
        ValueType = ValueType,
        ConditionType = ConditionType,
        VisualEffectType = VisualEffectType,
        EnergyType = EnergyType,
        AilmentAlterType = AilmentAlterType,
        AilmentTargetType = AilmentTargetType,
        ResourceType = ResourceType,
        AffectionType = AffectionType,
        CombineOperation = CombineOperation,
        GirlValueType = GirlValueType,
        AilmentItemType = AilmentItemType,
        Handle = Handle,
        ValueRef = ValueRef,
        PuzzleSetRef = PuzzleSetRef,
        MinRequirement = MinRequirement,
        Min = Min,
        Max = Max,
        Limit = Limit,
        SplashText = SplashText,
        PercentOfValue = PercentOfValue,
        AilmentIndex = AilmentIndex,
        AilmentDefinitionID = AilmentDefinitionId,
        EnergyDefinitionID = EnergyDefinitionId,
        Negative = Negative,
        OppositeGirl = OppositeGirl,
        ResourceMaxValue = ResourceMaxValue,
        Merged = Merged,
        FlatMerge = FlatMerge,
        OrCheck = OrCheck,
        Weighted = Weighted,
        TokenConditionSetInfo = TokenConditionSet?.ToInfo(),
        AudioKlipInfo = AudioKlip?.ToInfo(),
        CombineValues = CombineValues,
        TokenDefinitionIDs = TokenDefinitionIds
    };
}

public class AbilityJson
{
    public RelativeId Id { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }

    public bool? SelectableTarget { get; set; }
    public int? TargetMinimumCount { get; set; }
    public TokenConditionSetJson TargetConditionSet { get; set; }
    public List<AbilityStepJson> Steps { get; set; } = new();

    public AbilityJson() { }

    public static AbilityJson FromDefinition(AbilityDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= GameDataJsonUtility.SafeModData();
        return new AbilityJson
        {
            Id = GameDataJsonUtility.GetId(def, modData),
            SelectableTarget = def.selectableTarget,
            TargetMinimumCount = def.targetMinimumCount,
            TargetConditionSet = TokenConditionSetJson.FromDefinition(def.targetConditionSet, modData),
            Steps = def.steps?.Select(s => AbilityStepJson.FromDefinition(s, modData)).Where(x => x != null).ToList() ?? new()
        };
    }

    public IGameDataMod<AbilityDefinition> ToDataMod() => new AbilityMod(this);

    public static void LoadFromDirectory(string dir)
    {
        GameDataJsonUtility.LoadDirectory<AbilityJson>(dir, "Ability", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod());
            ModInterface.Log.Message($"DataLoader: Loaded Ability {m.Id} from '{f}'.");
        });
    }

    public static string SaveToFile(AbilityDefinition def, string dir, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        Hp2BaseMod.JsonData.Metadata.ModPathUtility.CurrentJsonDirectory = dir;
        AbilityJson model;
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
        return GameDataJsonUtility.SaveJson(model, dir, $"ability_{model.Id.SourceId}_{model.Id.LocalId}_{def.name}");
    }

    private sealed class AbilityMod : Hp2BaseMod.GameDataInfo.DataMod, IGameDataMod<AbilityDefinition>
    {
        private readonly AbilityJson _src;

        public AbilityMod(AbilityJson src) : base(src.Id, src.InsertStyle, src.LoadPriority) => _src = src;

        public void SetData(AbilityDefinition def, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            ValidatedSet.SetValue(ref def.selectableTarget, _src.SelectableTarget);
            ValidatedSet.SetValue(ref def.targetMinimumCount, _src.TargetMinimumCount);
            ValidatedSet.SetValue(ref def.targetConditionSet, _src.TargetConditionSet?.ToInfo(), InsertStyle, gameData, assetProvider);
            ValidatedSet.SetListValue(ref def.steps, _src.Steps?.Select(s => s?.ToInfo()).ToList(), InsertStyle, gameData, assetProvider);
        }

        public void RequestInternals(AssetProvider assetProvider)
        {
            _src.TargetConditionSet?.ToInfo()?.RequestInternals(assetProvider);
            if (_src.Steps == null) return;
            foreach (var s in _src.Steps)
            {
                s?.ToInfo()?.RequestInternals(assetProvider);
            }
        }
    }
}
