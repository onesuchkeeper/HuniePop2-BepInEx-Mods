using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.ModGameData.Interface;

namespace DataLoader.Cutscenes;

/// <summary>
/// Deep-clones <see cref="CutsceneStepSubDefinition"/> graphs in memory while preserving
/// live asset references (including modded/extracted <see cref="UnityEngine.AudioClip"/>s,
/// prefabs, and <see cref="IFunctionalCutsceneStep"/> instances).
/// </summary>
public static class CutsceneStepCloner
{
    public static List<CutsceneStepSubDefinition> CloneList(IEnumerable<CutsceneStepSubDefinition> steps)
    {
        if (steps == null) return new List<CutsceneStepSubDefinition>();
        return steps.Select(Clone).ToList();
    }

    public static CutsceneStepSubDefinition Clone(CutsceneStepSubDefinition src)
    {
        if (src == null) return null;
        if (src is IFunctionalCutsceneStep)
        {
            // Functional code steps carry delegate state and cannot be field-copied generically.
            return src;
        }

        return new CutsceneStepSubDefinition
        {
            skipStep = src.skipStep,
            stepType = src.stepType,
            proceedType = src.proceedType,
            dollTargetType = src.dollTargetType,
            targetGirlDefinition = src.targetGirlDefinition,
            targetDollOrientation = src.targetDollOrientation,
            targetAlt = src.targetAlt,
            boolValue = src.boolValue,
            intValue = src.intValue,
            floatValue = src.floatValue,
            stringValue = src.stringValue,
            easeType = src.easeType,
            editorSelectedBranchIndex = src.editorSelectedBranchIndex,
            branches = src.branches?.Select(CloneBranch).ToList(),
            logicAction = CloneLogicAction(src.logicAction),
            specialStepPrefab = src.specialStepPrefab,
            expressionType = src.expressionType,
            setMood = src.setMood,
            dialogLine = CloneDialogLine(src.dialogLine),
            dialogTriggerDefinition = src.dialogTriggerDefinition,
            editorSelectedOptionIndex = src.editorSelectedOptionIndex,
            dialogOptions = src.dialogOptions?.Select(CloneDialogOption).ToList(),
            dollPositionType = src.dollPositionType,
            girlDefinition = src.girlDefinition,
            expressionIndex = src.expressionIndex,
            hairstyleIndex = src.hairstyleIndex,
            outfitIndex = src.outfitIndex,
            bannerTextPrefab = src.bannerTextPrefab,
            animationType = src.animationType,
            subCutsceneType = src.subCutsceneType,
            subCutsceneDefinition = src.subCutsceneDefinition,
            girlPairRelationshipType = src.girlPairRelationshipType,
            windowPrefab = src.windowPrefab,
            audioKlip = CloneAudioKlip(src.audioKlip),
            emitterBehavior = src.emitterBehavior,
            position = src.position,
            notificationType = src.notificationType,
            proceedBool = src.proceedBool,
            proceedFloat = src.proceedFloat
        };
    }

    private static CutsceneBranchSubDefinition CloneBranch(CutsceneBranchSubDefinition src)
    {
        if (src == null) return null;
        return new CutsceneBranchSubDefinition
        {
            cutsceneDefinition = src.cutsceneDefinition,
            conditions = src.conditions?.Select(CloneLogicCondition).ToList() ?? new List<LogicCondition>(),
            steps = CloneList(src.steps)
        };
    }

    private static CutsceneDialogOptionSubDefinition CloneDialogOption(CutsceneDialogOptionSubDefinition src)
    {
        if (src == null) return null;
        return new CutsceneDialogOptionSubDefinition
        {
            dialogOptionText = src.dialogOptionText,
            yuri = src.yuri,
            yuriDialogOptionText = src.yuriDialogOptionText,
            steps = CloneList(src.steps)
        };
    }

    private static DialogLine CloneDialogLine(DialogLine src)
    {
        if (src == null) return null;
        return new DialogLine
        {
            dialogText = src.dialogText,
            audioClip = src.audioClip,
            yuri = src.yuri,
            yuriDialogText = src.yuriDialogText,
            yuriAudioClip = src.yuriAudioClip,
            startExpression = CloneExpression(src.startExpression) ?? new DialogLineExpression(),
            expressions = src.expressions?.Select(CloneExpression).ToList() ?? new List<DialogLineExpression>(),
            endExpression = CloneExpression(src.endExpression) ?? new DialogLineExpression()
        };
    }

    private static DialogLineExpression CloneExpression(DialogLineExpression src)
    {
        if (src == null) return null;
        return new DialogLineExpression
        {
            expressionType = src.expressionType,
            eyesClosed = src.eyesClosed,
            percentRead = src.percentRead
        };
    }

    private static AudioKlip CloneAudioKlip(AudioKlip src)
    {
        if (src == null) return null;
        return new AudioKlip
        {
            clip = src.clip,
            volume = src.volume
        };
    }

    private static LogicAction CloneLogicAction(LogicAction src)
    {
        if (src == null) return null;
        return new LogicAction
        {
            type = src.type,
            affectionType = src.affectionType,
            resourceType = src.resourceType,
            puzzleState = src.puzzleState,
            stringValue = src.stringValue,
            floatValue = src.floatValue,
            intValue = src.intValue,
            boolValue = src.boolValue,
            locationDefinition = src.locationDefinition,
            girlPairDefinition = src.girlPairDefinition,
            cutsceneDefinition = src.cutsceneDefinition,
            itemDefinition = src.itemDefinition,
            girlDefinition = src.girlDefinition,
            backgroundMusic = CloneAudioKlip(src.backgroundMusic)
        };
    }

    private static LogicCondition CloneLogicCondition(LogicCondition src)
    {
        if (src == null) return null;
        return new LogicCondition
        {
            type = src.type,
            comparisonType = src.comparisonType,
            daytimeType = src.daytimeType,
            dollOrientation = src.dollOrientation,
            affectionType = src.affectionType,
            resourceType = src.resourceType,
            settingDifficulty = src.settingDifficulty,
            dateType = src.dateType,
            stringValue = src.stringValue,
            intValue = src.intValue,
            inverse = src.inverse,
            boolValue = src.boolValue,
            locationDefinition = src.locationDefinition,
            girlPairDefinition = src.girlPairDefinition,
            girlDefinition = src.girlDefinition,
            itemDefinition = src.itemDefinition
        };
    }
}
