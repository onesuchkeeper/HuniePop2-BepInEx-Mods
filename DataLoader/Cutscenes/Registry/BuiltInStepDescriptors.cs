using System;
using System.Collections.Generic;
using DG.Tweening;
using Hp2BaseMod.ModGameData.Interface;

namespace DataLoader.Cutscenes.Registry;

public sealed class GenericStepDescriptor : CutsceneStepDescriptor
{
    private readonly CutsceneStepType _stepType;
    private readonly string _displayName;
    private readonly string _category;
    private readonly bool _includeCommonHeader;
    private readonly bool _includeDollTarget;
    private readonly IReadOnlyList<StepFieldBinding> _fields;
    private readonly Func<CutsceneStepSubDefinition, string> _summaryFormatter;
    private readonly Action<CutsceneStepSubDefinition> _initializer;
    private readonly Func<ICutsceneStepEditorUi> _customEditorFactory;

    public override string Id => _stepType.ToString();
    public override string DisplayName => _displayName;
    public override string Category => _category;

    public GenericStepDescriptor(
        CutsceneStepType stepType,
        string displayName,
        string category,
        bool includeCommonHeader = true,
        bool includeDollTarget = false,
        IReadOnlyList<StepFieldBinding> fields = null,
        Func<CutsceneStepSubDefinition, string> summaryFormatter = null,
        Action<CutsceneStepSubDefinition> initializer = null,
        Func<ICutsceneStepEditorUi> customEditorFactory = null)
    {
        _stepType = stepType;
        _displayName = displayName;
        _category = category;
        _includeCommonHeader = includeCommonHeader;
        _includeDollTarget = includeDollTarget;
        _fields = fields ?? Array.Empty<StepFieldBinding>();
        _summaryFormatter = summaryFormatter;
        _initializer = initializer;
        _customEditorFactory = customEditorFactory;
    }

    public override bool Matches(CutsceneStepSubDefinition step)
        => step != null && step is not IFunctionalCutsceneStep && step.stepType == _stepType;

    public override CutsceneStepSubDefinition CreateDefaultStep()
    {
        var step = new CutsceneStepSubDefinition
        {
            stepType = _stepType,
            proceedType = CutsceneStepProceedType.AUTOMATIC
        };
        _initializer?.Invoke(step);
        return step;
    }

    public override string GetSummary(CutsceneStepSubDefinition step)
        => _summaryFormatter != null ? _summaryFormatter(step) : _displayName;

    public override ICutsceneStepEditorUi CreateEditorUi()
        => _customEditorFactory != null
            ? _customEditorFactory()
            : new Ui.GenericStepEditorUi(_includeCommonHeader, _includeDollTarget, _fields);
}

public sealed class FunctionalStepDescriptor : CutsceneStepDescriptor
{
    public override string Id => "__FUNCTIONAL_STEP__";
    public override string DisplayName => "Functional Step (Code)";
    public override string Category => "Code / Mod";
    public override int Priority => 100;

    public override bool Matches(CutsceneStepSubDefinition step) => step is IFunctionalCutsceneStep;

    public override CutsceneStepSubDefinition CreateDefaultStep()
        => throw new NotSupportedException("Functional code steps cannot be created from the UI.");

    public override string GetSummary(CutsceneStepSubDefinition step)
        => step == null ? "Functional Step" : $"[Code] {step.GetType().Name}";

    public override ICutsceneStepEditorUi CreateEditorUi()
        => new Ui.FunctionalStepEditorUi();
}

public static class BuiltInStepDescriptors
{
    public static CutsceneStepRegistry CreateDefaultRegistry()
    {
        var registry = new CutsceneStepRegistry();
        RegisterAll(registry);
        return registry;
    }

    public static void RegisterAll(CutsceneStepRegistry registry)
    {
        registry.Register(new FunctionalStepDescriptor());

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.NOTHING, "Nothing", "Flow",
            summaryFormatter: _ => "No-op"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.BRANCH, "Branch", "Flow",
            summaryFormatter: s => $"Branches ({s?.branches?.Count ?? 0})",
            initializer: s => s.branches = new List<CutsceneBranchSubDefinition>(),
            customEditorFactory: () => new Ui.BranchStepEditorUi()));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.GAME_ACTION, "Game Action", "Logic",
            fields: new[]
            {
                Field("Logic Action", StepFieldKind.LogicAction, s => s.logicAction, (s, v) => s.logicAction = (LogicAction)v)
            },
            initializer: s => s.logicAction = new LogicAction(),
            summaryFormatter: s => s?.logicAction != null ? $"Action: {s.logicAction.type}" : "Game Action (none)"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.SPECIAL_STEP, "Special Step", "Special",
            fields: new[]
            {
                Field("Special Step Prefab", StepFieldKind.PrefabName, s => s.specialStepPrefab != null ? s.specialStepPrefab.name : string.Empty, null)
            },
            summaryFormatter: s => s?.specialStepPrefab != null ? s.specialStepPrefab.name : "Special Step"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.CHANGE_EXPRESSION, "Change Expression", "Doll",
            includeDollTarget: true,
            fields: new[]
            {
                EnumField("Expression Type", typeof(GirlExpressionType), s => s.expressionType, (s, v) => s.expressionType = (GirlExpressionType)v),
                Field("Set Mood", StepFieldKind.Bool, s => s.setMood, (s, v) => s.setMood = (bool)v),
                Field("Eyes Closed", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v, visibleWhen: s => !s.setMood),
                Field("Mood Duration (s)", StepFieldKind.Float, s => s.floatValue, (s, v) => s.floatValue = (float)v, visibleWhen: s => s.setMood)
            },
            summaryFormatter: s => $"{FormatTarget(s)} -> {s?.expressionType}" + (s?.setMood == true ? $" (Mood {s.floatValue:0.0}s)" : (s?.boolValue == true ? " (Eyes Closed)" : ""))));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.DIALOG_LINE, "Dialog Line", "Dialog",
            includeDollTarget: true,
            summaryFormatter: s =>
            {
                var text = DialogLineHelper.PurifyDialogText(s?.dialogLine?.dialogText);
                if (text.Length > 32) text = text.Substring(0, 32) + "...";
                return $"{FormatTarget(s)}: \"{text}\"";
            },
            initializer: s =>
            {
                s.proceedType = CutsceneStepProceedType.WAIT;
                s.dialogLine = new DialogLine
                {
                    dialogText = string.Empty,
                    startExpression = new DialogLineExpression(),
                    expressions = new List<DialogLineExpression>(),
                    endExpression = new DialogLineExpression()
                };
            },
            customEditorFactory: () => new Ui.DialogLineStepEditorUi()));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.DIALOG_TRIGGER, "Dialog Trigger", "Dialog",
            includeDollTarget: true,
            fields: new[]
            {
                Field("Dialog Trigger", StepFieldKind.DialogTriggerDefinition, s => s.dialogTriggerDefinition, (s, v) => s.dialogTriggerDefinition = (DialogTriggerDefinition)v)
            },
            summaryFormatter: s => $"{FormatTarget(s)} -> {(s?.dialogTriggerDefinition != null ? s.dialogTriggerDefinition.name : "(none)")}"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.DOUBLE_TRIGGER, "Double Trigger", "Dialog",
            fields: new[]
            {
                Field("Dialog Trigger", StepFieldKind.DialogTriggerDefinition, s => s.dialogTriggerDefinition, (s, v) => s.dialogTriggerDefinition = (DialogTriggerDefinition)v),
                Field("Use Puzzle Focus", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v),
                Field("Process Queue Immediately", StepFieldKind.Bool, s => s.proceedBool, (s, v) => s.proceedBool = (bool)v)
            },
            summaryFormatter: s => s?.dialogTriggerDefinition != null ? s.dialogTriggerDefinition.name : "Double Trigger"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.DIALOG_OPTIONS, "Dialog Options", "Dialog",
            summaryFormatter: s => $"Options ({s?.dialogOptions?.Count ?? 0})",
            initializer: s => s.dialogOptions = new List<CutsceneDialogOptionSubDefinition>(),
            customEditorFactory: () => new Ui.DialogOptionsStepEditorUi()));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.DOLL_MOVE, "Doll Move", "Doll",
            includeDollTarget: true,
            fields: new[]
            {
                EnumField("Position Type", typeof(DollPositionType), s => s.dollPositionType, (s, v) => s.dollPositionType = (DollPositionType)v),
                Field("Move Duration (s)", StepFieldKind.Float, s => s.floatValue, (s, v) => s.floatValue = (float)v),
                EnumField("Ease Type", typeof(Ease), s => s.easeType, (s, v) => s.easeType = (Ease)v)
            },
            initializer: s => { s.floatValue = 1f; s.easeType = Ease.OutQuad; },
            summaryFormatter: s => $"{FormatTarget(s)} -> {s?.dollPositionType} ({s?.floatValue:0.0}s)"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.LOAD_GIRL, "Load Girl", "Doll",
            includeDollTarget: true,
            fields: new[]
            {
                Field("Girl (null = unload)", StepFieldKind.GirlDefinition, s => s.girlDefinition, (s, v) => s.girlDefinition = (GirlDefinition)v),
                Field("Use Explicit Indices", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v),
                Field("Expression Index", StepFieldKind.Int, s => s.expressionIndex, (s, v) => s.expressionIndex = (int)v, visibleWhen: s => s.boolValue && s.girlDefinition == null),
                Field("Hairstyle Index", StepFieldKind.Int, s => s.hairstyleIndex, (s, v) => s.hairstyleIndex = (int)v, visibleWhen: s => s.boolValue && s.girlDefinition == null),
                Field("Outfit Index", StepFieldKind.Int, s => s.outfitIndex, (s, v) => s.outfitIndex = (int)v, visibleWhen: s => s.boolValue && s.girlDefinition == null)
            },
            summaryFormatter: s => s?.girlDefinition != null ? $"Load {s.girlDefinition.girlName}" : $"Unload {FormatTarget(s)}"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.TOGGLE_PHONE, "Toggle Phone", "UI",
            fields: new[]
            {
                Field("Show / Center Position", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v),
                Field("Target (-1=Phone, 1=Header, 0=Both)", StepFieldKind.Int, s => s.intValue, (s, v) => s.intValue = (int)v)
            },
            summaryFormatter: s => (s?.boolValue == true ? "Show" : "Hide") + $" Phone ({s?.intValue})"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.REWIND, "Rewind", "Flow",
            fields: new[]
            {
                Field("Steps to Rewind", StepFieldKind.Int, s => s.intValue, (s, v) => s.intValue = (int)v)
            },
            summaryFormatter: s => $"Rewind {s?.intValue ?? 0} steps"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.PUZZLE_GRID, "Puzzle Grid", "Puzzle",
            fields: new[]
            {
                Field("Show Grid", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v)
            },
            summaryFormatter: s => s?.boolValue == true ? "Show Puzzle Grid" : "Hide Puzzle Grid"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.BANNER_TEXT, "Banner Text", "UI",
            fields: new[]
            {
                Field("Show Banner", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v),
                Field("Banner Prefab", StepFieldKind.PrefabName, s => s.bannerTextPrefab != null ? s.bannerTextPrefab.name : string.Empty, null, visibleWhen: s => s.boolValue),
                Field("Effects Container Index", StepFieldKind.Int, s => s.intValue, (s, v) => s.intValue = (int)v, visibleWhen: s => s.boolValue)
            },
            summaryFormatter: s => (s?.boolValue == true ? "Show" : "Hide") + " Banner"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.PUZZLE_REFOCUS, "Puzzle Refocus", "Puzzle",
            fields: new[]
            {
                Field("Express Failure (Reset Moods)", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v)
            },
            summaryFormatter: _ => "Puzzle Refocus"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.SET_EXHAUSTION, "Set Exhaustion", "Doll",
            includeDollTarget: true,
            fields: new[]
            {
                Field("Exhausted", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v)
            },
            summaryFormatter: s => $"{FormatTarget(s)} Exhausted={s?.boolValue}"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.PLAY_ANIMATION, "Play Animation", "Visual",
            fields: new[]
            {
                EnumField("Animation Type", typeof(CutsceneStepAnimationType), s => s.animationType, (s, v) => s.animationType = (CutsceneStepAnimationType)v),
                Field("Shake Duration (s)", StepFieldKind.Float, s => s.floatValue, (s, v) => s.floatValue = (float)v, visibleWhen: s => s.animationType == CutsceneStepAnimationType.SCREEN_SHAKE),
                Field("Shake Strength", StepFieldKind.Int, s => s.intValue, (s, v) => s.intValue = (int)v, visibleWhen: s => s.animationType == CutsceneStepAnimationType.SCREEN_SHAKE),
                Field("Fade Out Shake", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v, visibleWhen: s => s.animationType == CutsceneStepAnimationType.SCREEN_SHAKE)
            },
            summaryFormatter: s => $"Anim: {s?.animationType}"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.SUB_CUTSCENE, "Sub Cutscene", "Flow",
            fields: new[]
            {
                EnumField("Sub Cutscene Type", typeof(CutsceneStepSubCutsceneType), s => s.subCutsceneType, (s, v) => s.subCutsceneType = (CutsceneStepSubCutsceneType)v),
                Field("Cutscene", StepFieldKind.CutsceneDefinition, s => s.subCutsceneDefinition, (s, v) => s.subCutsceneDefinition = (CutsceneDefinition)v, visibleWhen: s => s.subCutsceneType == CutsceneStepSubCutsceneType.STRAIGHT),
                EnumField("Relationship Type", typeof(GirlPairRelationshipType), s => s.girlPairRelationshipType, (s, v) => s.girlPairRelationshipType = (GirlPairRelationshipType)v, visibleWhen: s => s.subCutsceneType == CutsceneStepSubCutsceneType.GIRL_PAIR)
            },
            summaryFormatter: s => $"Sub: {s?.subCutsceneType}" + (s?.subCutsceneDefinition != null ? $" ({s.subCutsceneDefinition.name})" : "")));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.SHOW_WINDOW, "Show Window", "UI",
            fields: new[]
            {
                Field("Window Prefab", StepFieldKind.PrefabName, s => s.windowPrefab != null ? s.windowPrefab.name : string.Empty, null),
                Field("Show Immediately (off = Queue)", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v)
            },
            summaryFormatter: s => s?.windowPrefab != null ? $"Window: {s.windowPrefab.name}" : "Show Window"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.USE_CELLPHONE, "Use Cellphone", "UI",
            fields: new[]
            {
                Field("Open App Index", StepFieldKind.Int, s => s.intValue, (s, v) => s.intValue = (int)v),
                Field("Open App Locked", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v),
                Field("Frozen App Indices (CSV)", StepFieldKind.String, s => s.stringValue, (s, v) => s.stringValue = (string)v)
            },
            summaryFormatter: s => $"Phone App #{s?.intValue}"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.SHAKE_SCREEN, "Shake Screen", "Visual",
            fields: new[]
            {
                Field("Duration (s)", StepFieldKind.Float, s => s.floatValue, (s, v) => s.floatValue = (float)v),
                Field("Strength", StepFieldKind.Int, s => s.intValue, (s, v) => s.intValue = (int)v),
                Field("Fade Out", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v)
            },
            summaryFormatter: s => $"Shake ({s?.floatValue:0.0}s, str {s?.intValue})"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.RESET_DOLLS, "Reset Dolls", "Doll",
            summaryFormatter: _ => "Reset Dolls"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.TOGGLE_OVERLAY, "Toggle Overlay", "Visual",
            fields: new[]
            {
                Field("Overlay On (Fade In)", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v),
                Field("Fade Duration (s)", StepFieldKind.Float, s => s.floatValue, (s, v) => s.floatValue = (float)v)
            },
            summaryFormatter: s => (s?.boolValue == true ? "Fade In" : "Fade Out") + $" ({s?.floatValue:0.0}s)"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.SOUND_EFFECT, "Sound Effect", "Audio",
            fields: new[]
            {
                Field("Audio Klip", StepFieldKind.AudioKlip, s => s.audioKlip, (s, v) => s.audioKlip = (AudioKlip)v),
                Field("Is Voice (off = SFX, on = Voice)", StepFieldKind.Bool, s => s.boolValue, (s, v) => s.boolValue = (bool)v)
            },
            summaryFormatter: s => s?.audioKlip?.clip != null ? $"SFX: {s.audioKlip.clip.name}" : "Sound Effect"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.CLEAR_MOOD, "Clear Mood", "Doll",
            includeDollTarget: true,
            summaryFormatter: s => $"Clear Mood ({FormatTarget(s)})"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.PARTICLE_EMITTER, "Particle Emitter", "Visual",
            fields: new[]
            {
                Field("Emitter Prefab", StepFieldKind.PrefabName, s => s.emitterBehavior != null ? s.emitterBehavior.name : string.Empty, null),
                Field("Effects Container Index", StepFieldKind.Int, s => s.intValue, (s, v) => s.intValue = (int)v),
                Field("Screen Position", StepFieldKind.Vector2, s => s.position, (s, v) => s.position = (UnityEngine.Vector2)v)
            },
            summaryFormatter: s => s?.emitterBehavior != null ? $"Emit: {s.emitterBehavior.name}" : "Particle Emitter"));

        registry.Register(new GenericStepDescriptor(
            CutsceneStepType.SHOW_NOTIFICATION, "Show Notification", "UI",
            includeDollTarget: true,
            fields: new[]
            {
                EnumField("Notification Type", typeof(CutsceneStepNotificationType), s => s.notificationType, (s, v) => s.notificationType = (CutsceneStepNotificationType)v),
                Field("Notification Text", StepFieldKind.String, s => s.stringValue, (s, v) => s.stringValue = (string)v),
                Field("Display Duration (s)", StepFieldKind.Float, s => s.floatValue, (s, v) => s.floatValue = (float)v)
            },
            summaryFormatter: s => $"Notify ({s?.notificationType}): {s?.stringValue}"));
    }

    private static StepFieldBinding Field(
        string label,
        StepFieldKind kind,
        Func<CutsceneStepSubDefinition, object> getter,
        Action<CutsceneStepSubDefinition, object> setter,
        Func<CutsceneStepSubDefinition, bool> visibleWhen = null)
        => new()
        {
            Label = label,
            Kind = kind,
            Getter = getter,
            Setter = setter,
            VisibleWhen = visibleWhen
        };

    private static StepFieldBinding EnumField(
        string label,
        Type enumType,
        Func<CutsceneStepSubDefinition, object> getter,
        Action<CutsceneStepSubDefinition, object> setter,
        Func<CutsceneStepSubDefinition, bool> visibleWhen = null)
        => new()
        {
            Label = label,
            Kind = StepFieldKind.Enum,
            EnumType = enumType,
            Getter = getter,
            Setter = setter,
            VisibleWhen = visibleWhen
        };

    private static string FormatTarget(CutsceneStepSubDefinition s)
    {
        if (s == null) return "?";
        return s.dollTargetType switch
        {
            CutsceneStepDollTargetType.GIRL_DEFINITION => s.targetGirlDefinition != null ? s.targetGirlDefinition.girlName : "Girl(null)",
            CutsceneStepDollTargetType.ORIENTATION_TYPE => s.targetDollOrientation.ToString(),
            CutsceneStepDollTargetType.FOCUSED => s.targetAlt ? "Focused(Alt)" : "Focused",
            CutsceneStepDollTargetType.RANDOM => "Random",
            _ => s.dollTargetType.ToString()
        };
    }
}
