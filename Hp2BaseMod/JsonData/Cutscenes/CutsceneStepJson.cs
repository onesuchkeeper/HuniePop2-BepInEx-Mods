using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.JsonData.Common;
using DG.Tweening;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.ModGameData.Interface;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.Cutscenes;

public class CutsceneStepJson
{
    public bool? SkipStep { get; set; }
    public CutsceneStepType? StepType { get; set; }
    public CutsceneStepProceedType? ProceedType { get; set; }
    public CutsceneStepDollTargetType? DollTargetType { get; set; }
    public DollOrientationType? TargetDollOrientation { get; set; }
    public GirlExpressionType? ExpressionType { get; set; }
    public DollPositionType? DollPositionType { get; set; }
    public CutsceneStepAnimationType? AnimationType { get; set; }
    public CutsceneStepSubCutsceneType? SubCutsceneType { get; set; }
    public CutsceneStepNotificationType? NotificationType { get; set; }
    public GirlPairRelationshipType? GirlPairRelationshipType { get; set; }

    public string SpecialStepPrefabName { get; set; }
    public string BannerTextPrefabName { get; set; }
    public string WindowPrefabName { get; set; }
    public string EmitterBehaviorName { get; set; }

    public string StringValue { get; set; }
    public float? FloatValue { get; set; }
    public float? ProceedFloat { get; set; }
    public int? IntValue { get; set; }
    public Ease? EaseType { get; set; }

    public RelativeId? TargetGirlDefinitionId { get; set; }
    public RelativeId? DialogTriggerDefinitionId { get; set; }
    public RelativeId? GirlDefinitionId { get; set; }
    public RelativeId? ExpressionId { get; set; }
    public RelativeId? HairstyleId { get; set; }
    public RelativeId? OutfitId { get; set; }
    public RelativeId? SubCutsceneDefinitionId { get; set; }

    public bool? TargetAlt { get; set; }
    public bool? BoolValue { get; set; }
    public bool? SetMood { get; set; }
    public bool? ProceedBool { get; set; }

    public Vector2Json Position { get; set; }
    public AudioKlipJson AudioKlip { get; set; }
    public LogicActionJson LogicAction { get; set; }
    public DialogLineJson DialogLine { get; set; }
    public List<CutsceneDialogOptionJson> DialogOptions { get; set; }
    public List<CutsceneBranchJson> Branches { get; set; }

    /// <summary>
    /// Set when the source step is an <see cref="IFunctionalCutsceneStep"/> (runtime-only code step).
    /// </summary>
    public bool? IsFunctionalStep { get; set; }
    public string FunctionalStepTypeName { get; set; }

    public CutsceneStepJson() { }

    public static CutsceneStepJson FromDefinition(CutsceneStepSubDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        modData ??= ModInterface.Data;

        var json = new CutsceneStepJson
        {
            SkipStep = def.skipStep,
            StepType = def.stepType,
            ProceedType = def.proceedType,
            DollTargetType = def.dollTargetType,
            TargetDollOrientation = def.targetDollOrientation,
            ExpressionType = def.expressionType,
            DollPositionType = def.dollPositionType,
            AnimationType = def.animationType,
            SubCutsceneType = def.subCutsceneType,
            NotificationType = def.notificationType,
            GirlPairRelationshipType = def.girlPairRelationshipType,
            SpecialStepPrefabName = def.specialStepPrefab != null ? def.specialStepPrefab.name : null,
            BannerTextPrefabName = def.bannerTextPrefab != null ? def.bannerTextPrefab.name : null,
            WindowPrefabName = def.windowPrefab != null ? def.windowPrefab.name : null,
            EmitterBehaviorName = def.emitterBehavior != null ? def.emitterBehavior.name : null,
            StringValue = def.stringValue,
            FloatValue = def.floatValue,
            ProceedFloat = def.proceedFloat,
            IntValue = def.intValue,
            EaseType = def.easeType,
            TargetGirlDefinitionId = GetIdOrNull(def.targetGirlDefinition, modData),
            DialogTriggerDefinitionId = GetIdOrNull(def.dialogTriggerDefinition, modData),
            GirlDefinitionId = GetIdOrNull(def.girlDefinition, modData),
            SubCutsceneDefinitionId = GetIdOrNull(def.subCutsceneDefinition, modData),
            TargetAlt = def.targetAlt,
            BoolValue = def.boolValue,
            SetMood = def.setMood,
            ProceedBool = def.proceedBool,
            Position = new Vector2Json(def.position),
            AudioKlip = AudioKlipJson.FromDefinition(def.audioKlip),
            LogicAction = LogicActionJson.FromDefinition(def.logicAction, modData),
            DialogLine = DialogLineJson.FromDefinition(def.dialogLine),
            DialogOptions = def.dialogOptions?.Select(o => CutsceneDialogOptionJson.FromDefinition(o, modData)).ToList(),
            Branches = def.branches?.Select(b => CutsceneBranchJson.FromDefinition(b, modData)).ToList()
        };

        if (def.girlDefinition != null)
        {
            var expansion = def.girlDefinition.GetExpansion();
            if (expansion != null)
            {
                if (expansion.ExpressionLookup.TryGetId(def.expressionIndex, out var expId))
                    json.ExpressionId = expId;
                if (expansion.HairstyleLookup.TryGetId(def.hairstyleIndex, out var hairId))
                    json.HairstyleId = hairId;
                if (expansion.OutfitLookup.TryGetId(def.outfitIndex, out var outfitId))
                    json.OutfitId = outfitId;
            }
        }

        if (def is IFunctionalCutsceneStep)
        {
            json.IsFunctionalStep = true;
            json.FunctionalStepTypeName = def.GetType().FullName;
        }

        return json;
    }

    public IGameDefinitionInfo<CutsceneStepSubDefinition> ToInfo()
    {
        return new CutsceneStepInfo
        {
            SkipStep = SkipStep,
            StepType = StepType,
            ProceedType = ProceedType,
            DollTargetType = DollTargetType,
            TargetDollOrientation = TargetDollOrientation,
            ExpressionType = ExpressionType,
            DollPositionType = DollPositionType,
            AnimationType = AnimationType,
            SubCutsceneType = SubCutsceneType,
            NotificationType = NotificationType,
            GirlPairRelationshipType = GirlPairRelationshipType,
            SpecialStepPrefabName = SpecialStepPrefabName,
            BannerTextPrefabName = BannerTextPrefabName,
            WindowPrefabName = WindowPrefabName,
            EmitterBehaviorName = EmitterBehaviorName,
            StringValue = StringValue,
            FloatValue = FloatValue,
            ProceedFloat = ProceedFloat,
            IntValue = IntValue,
            EaseType = EaseType.HasValue ? (int?)EaseType.Value : null,
            TargetGirlDefinitionId = TargetGirlDefinitionId,
            DialogTriggerDefinitionId = DialogTriggerDefinitionId,
            GirlDefinitionId = GirlDefinitionId,
            ExpressionId = ExpressionId,
            HairstyleId = HairstyleId,
            OutfitId = OutfitId,
            SubCutsceneDefinitionId = SubCutsceneDefinitionId,
            TargetAlt = TargetAlt,
            BoolValue = BoolValue,
            SetMood = SetMood,
            ProceedBool = ProceedBool,
            PositionInfo = Position?.ToInfo(),
            AudioKlipInfo = AudioKlip?.ToInfo(),
            LogicActionInfo = LogicAction?.ToInfo(),
            DialogLine = DialogLine?.ToDataMod(RelativeId.Default, InsertStyle.replace),
            DialogOptionInfos = DialogOptions?.Select(o => o.ToInfo()).ToList(),
            BranchInfos = Branches?.Select(b => b.ToInfo()).ToList()
        };
    }

    private static RelativeId? GetIdOrNull(Definition def, ModData modData)
    {
        if (def == null) return null;
        return modData != null ? modData.GetDataId(def) : new RelativeId(-1, def.id);
    }
}
