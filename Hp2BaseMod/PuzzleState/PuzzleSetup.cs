// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections.Generic;

namespace Hp2BaseMod;

public enum PuzzleBaggageMode
{
    Default,
    None,
    AllGirlBaggage,
    Specific
}

public enum PuzzleStyleMode
{
    Auto,
    FileWardrobe,
    LocationDefault,
    SexStyle,
    Custom
}

/// <summary>
/// Configurable cutscene slots across all puzzle types.
/// </summary>
public enum PuzzleCutsceneSlot
{
    Intro,
    Success,
    CompatibleSuccess,
    AttractedSuccess,
    BonusNewRound,
    BonusSuccess,
    Failure,
    NonstopSuccess,
    NonstopNewRound,
    BossSuccess,
    BossNewRound,
    BossBonusNewRound,
    BossBonusSuccess,
    TutorialDate
}

/// <summary>
/// Per-character configuration for a custom puzzle setup (baggage, date gift inventory, outfit/hairstyle, starting resources).
/// </summary>
public sealed class PuzzleCharacterSetup
{
    public PuzzleBaggageMode BaggageMode { get; set; } = PuzzleBaggageMode.Default;

    /// <summary>
    /// Baggage items used when <see cref="BaggageMode"/> is <see cref="PuzzleBaggageMode.Specific"/>.
    /// </summary>
    public List<ItemDefinition> SpecificBaggageItems { get; set; } = new();

    /// <summary>
    /// Additional or direct ailments used when <see cref="BaggageMode"/> is <see cref="PuzzleBaggageMode.Specific"/>.
    /// </summary>
    public List<AilmentDefinition> SpecificAilments { get; set; } = new();

    /// <summary>
    /// When true, <see cref="InventoryItems"/> replaces the girl's saved date gift slots for this puzzle.
    /// </summary>
    public bool OverrideInventoryItems { get; set; }

    /// <summary>
    /// Date gift inventory items (up to <see cref="PlayerFileGirl.GIRL_DATE_GIFT_SLOT_COUNT"/>) for this character.
    /// </summary>
    public List<ItemDefinition> InventoryItems { get; set; } = new();

    public PuzzleStyleMode StyleMode { get; set; } = PuzzleStyleMode.Auto;
    public RelativeId? CustomOutfitId { get; set; }
    public RelativeId? CustomHairstyleId { get; set; }

    public int? StartingStamina { get; set; }
    public int InitialPassion { get; set; }
    public int InitialSentiment { get; set; }

    public PuzzleCharacterSetup Clone() => new()
    {
        BaggageMode = BaggageMode,
        SpecificBaggageItems = SpecificBaggageItems != null ? new List<ItemDefinition>(SpecificBaggageItems) : new List<ItemDefinition>(),
        SpecificAilments = SpecificAilments != null ? new List<AilmentDefinition>(SpecificAilments) : new List<AilmentDefinition>(),
        OverrideInventoryItems = OverrideInventoryItems,
        InventoryItems = InventoryItems != null ? new List<ItemDefinition>(InventoryItems) : new List<ItemDefinition>(),
        StyleMode = StyleMode,
        CustomOutfitId = CustomOutfitId,
        CustomHairstyleId = CustomHairstyleId,
        StartingStamina = StartingStamina,
        InitialPassion = InitialPassion,
        InitialSentiment = InitialSentiment
    };
}

/// <summary>
/// A single matchup entry used by multi-pair puzzle types such as Non-Stop and Boss.
/// Can reference an existing <see cref="GirlPairDefinition"/> or an arbitrary Left/Right pair of characters.
/// </summary>
public sealed class PuzzlePairEntry
{
    public GirlPairDefinition Pair { get; set; }
    public bool SidesFlipped { get; set; }
    public GirlDefinition LeftGirl { get; set; }
    public GirlDefinition RightGirl { get; set; }
    public GirlPairRelationshipType? RelationshipStatus { get; set; }
    public PuzzleCharacterSetup LeftSetup { get; set; }
    public PuzzleCharacterSetup RightSetup { get; set; }

    public void ResolveGirls(out GirlDefinition left, out GirlDefinition right)
    {
        if (!ReferenceEquals(LeftGirl, null) || !ReferenceEquals(RightGirl, null))
        {
            left = LeftGirl;
            right = RightGirl;
            return;
        }

        PuzzleSetup.ResolveGirlsFromPair(Pair, SidesFlipped, out left, out right);
    }

    public PuzzlePairEntry Clone() => new()
    {
        Pair = Pair,
        SidesFlipped = SidesFlipped,
        LeftGirl = LeftGirl,
        RightGirl = RightGirl,
        RelationshipStatus = RelationshipStatus,
        LeftSetup = LeftSetup?.Clone(),
        RightSetup = RightSetup?.Clone()
    };
}

/// <summary>
/// Full runtime setup payload for launching any registered puzzle type with custom participants,
/// relationship status, baggage, per-character inventory items, styles, and rule overrides.
/// </summary>
public sealed class PuzzleSetup
{
    public RelativeId PuzzleTypeId { get; set; }

    // Participant inputs (matching PuzzleInputRequirement)
    public GirlDefinition SingleGirl { get; set; }
    public GirlPairDefinition Pair { get; set; }
    public bool SidesFlipped { get; set; }
    public GirlDefinition LeftGirl { get; set; }
    public GirlDefinition RightGirl { get; set; }
    public List<PuzzlePairEntry> Pairs { get; set; } = new();
    public List<GirlDefinition> GirlPool { get; set; } = new();

    public GirlPairRelationshipType? RelationshipStatus { get; set; }

    // Per-side and per-character configuration
    public PuzzleCharacterSetup LeftCharacterSetup { get; set; }
    public PuzzleCharacterSetup RightCharacterSetup { get; set; }
    public Dictionary<GirlDefinition, PuzzleCharacterSetup> CharacterSetups { get; set; } = new();

    // Location & rules
    public LocationDefinition Location { get; set; }
    public ClockDaytimeType? DaytimeOverride { get; set; }
    public SettingDifficulty? DifficultyOverride { get; set; }
    public bool? LockedAltGirlFocus { get; set; }
    public int? StartingMovesOverride { get; set; }
    public int? AffectionGoalOverride { get; set; }
    public int? GridColsOverride { get; set; }
    public int? GridRowsOverride { get; set; }
    public bool ForceSexDate { get; set; }
    public bool ForceBonusRound { get; set; }
    public bool PlayIntroCutscene { get; set; } = true;
    public Dictionary<PuzzleCutsceneSlot, CutsceneDefinition> CutsceneOverrides { get; set; } = new();
    public HashSet<PuzzleCutsceneSlot> DisabledCutscenes { get; set; } = new();
    public bool SandboxMode { get; set; }

    // Return / completion behavior
    public LocationDefinition ReturnLocation { get; set; }
    public GirlPairDefinition ReturnGirlPair { get; set; }
    public bool ReturnSidesFlipped { get; set; }
    public IGameStatePayload ReturnStatePayload { get; set; }
    public Action<bool> OnPuzzleEnded { get; set; }

    // Temporary sandbox save-field and grid-size restoration state
    private bool _hasSavedSnapshot;
    private int _savedDaytimeElapsed;
    private readonly List<(PlayerFileGirl girl, int activeBaggageIndex)> _savedBaggageIndexes = new();
    private readonly List<(PlayerFileGirlPair pair, GirlPairRelationshipType relationship)> _savedPairRelationships = new();
    private bool _hasSavedGridDimensions;
    private int _savedGridCols;
    private int _savedGridRows;
    private int? _savedGridColsOverride;
    private int? _savedGridRowsOverride;

    public PuzzleSetup Clone()
    {
        var copy = new PuzzleSetup
        {
            PuzzleTypeId = PuzzleTypeId,
            SingleGirl = SingleGirl,
            Pair = Pair,
            SidesFlipped = SidesFlipped,
            LeftGirl = LeftGirl,
            RightGirl = RightGirl,
            RelationshipStatus = RelationshipStatus,
            LeftCharacterSetup = LeftCharacterSetup?.Clone(),
            RightCharacterSetup = RightCharacterSetup?.Clone(),
            Location = Location,
            DaytimeOverride = DaytimeOverride,
            DifficultyOverride = DifficultyOverride,
            LockedAltGirlFocus = LockedAltGirlFocus,
            StartingMovesOverride = StartingMovesOverride,
            AffectionGoalOverride = AffectionGoalOverride,
            GridColsOverride = GridColsOverride,
            GridRowsOverride = GridRowsOverride,
            ForceSexDate = ForceSexDate,
            ForceBonusRound = ForceBonusRound,
            PlayIntroCutscene = PlayIntroCutscene,
            SandboxMode = SandboxMode,
            ReturnLocation = ReturnLocation,
            ReturnGirlPair = ReturnGirlPair,
            ReturnSidesFlipped = ReturnSidesFlipped,
            ReturnStatePayload = ReturnStatePayload,
            OnPuzzleEnded = OnPuzzleEnded
        };

        if (Pairs != null)
        {
            foreach (var entry in Pairs)
            {
                if (entry != null) copy.Pairs.Add(entry.Clone());
            }
        }

        if (GirlPool != null)
        {
            foreach (var girl in GirlPool)
            {
                if (!ReferenceEquals(girl, null)) copy.GirlPool.Add(girl);
            }
        }

        if (CharacterSetups != null)
        {
            foreach (var kv in CharacterSetups)
            {
                if (!ReferenceEquals(kv.Key, null) && kv.Value != null)
                {
                    copy.CharacterSetups[kv.Key] = kv.Value.Clone();
                }
            }
        }

        if (CutsceneOverrides != null)
        {
            foreach (var kv in CutsceneOverrides)
            {
                if (!ReferenceEquals(kv.Value, null))
                {
                    copy.CutsceneOverrides[kv.Key] = kv.Value;
                }
            }
        }

        if (DisabledCutscenes != null)
        {
            foreach (var slot in DisabledCutscenes)
            {
                copy.DisabledCutscenes.Add(slot);
            }
        }

        return copy;
    }

    public bool HasCutsceneOverride(PuzzleCutsceneSlot slot)
    {
        if (slot == PuzzleCutsceneSlot.Intro && !PlayIntroCutscene)
        {
            return true;
        }

        if (DisabledCutscenes != null && DisabledCutscenes.Contains(slot))
        {
            return true;
        }

        return CutsceneOverrides != null
            && CutsceneOverrides.TryGetValue(slot, out var cutscene)
            && !ReferenceEquals(cutscene, null);
    }

    public CutsceneDefinition ResolveCutscene(PuzzleCutsceneSlot slot, CutsceneDefinition defaultCutscene)
    {
        if (slot == PuzzleCutsceneSlot.Intro && !PlayIntroCutscene)
        {
            return null;
        }

        if (DisabledCutscenes != null && DisabledCutscenes.Contains(slot))
        {
            return null;
        }

        if (CutsceneOverrides != null
            && CutsceneOverrides.TryGetValue(slot, out var custom)
            && !ReferenceEquals(custom, null))
        {
            return custom;
        }

        return defaultCutscene;
    }

    public void SetCutsceneOverride(PuzzleCutsceneSlot slot, CutsceneDefinition cutscene)
    {
        DisabledCutscenes ??= new HashSet<PuzzleCutsceneSlot>();
        CutsceneOverrides ??= new Dictionary<PuzzleCutsceneSlot, CutsceneDefinition>();

        DisabledCutscenes.Remove(slot);
        if (slot == PuzzleCutsceneSlot.Intro) PlayIntroCutscene = true;

        if (ReferenceEquals(cutscene, null))
        {
            CutsceneOverrides.Remove(slot);
        }
        else
        {
            CutsceneOverrides[slot] = cutscene;
        }
    }

    public void DisableCutscene(PuzzleCutsceneSlot slot)
    {
        DisabledCutscenes ??= new HashSet<PuzzleCutsceneSlot>();
        CutsceneOverrides ??= new Dictionary<PuzzleCutsceneSlot, CutsceneDefinition>();

        CutsceneOverrides.Remove(slot);
        DisabledCutscenes.Add(slot);
        if (slot == PuzzleCutsceneSlot.Intro) PlayIntroCutscene = false;
    }

    public void ClearCutsceneOverride(PuzzleCutsceneSlot slot)
    {
        DisabledCutscenes?.Remove(slot);
        CutsceneOverrides?.Remove(slot);
        if (slot == PuzzleCutsceneSlot.Intro) PlayIntroCutscene = true;
    }

    public PuzzleCharacterSetup GetCharacterSetup(GirlDefinition girl, bool isRightSide, int roundIndex = 0)
    {
        if (Pairs != null && Pairs.Count > 0 && roundIndex >= 0)
        {
            var entry = Pairs[roundIndex % Pairs.Count];
            var sideSetup = isRightSide ? entry?.RightSetup : entry?.LeftSetup;
            if (sideSetup != null) return sideSetup;
        }
        else
        {
            var sideSetup = isRightSide ? RightCharacterSetup : LeftCharacterSetup;
            if (sideSetup != null) return sideSetup;
        }

        if (!ReferenceEquals(girl, null) && CharacterSetups != null && CharacterSetups.TryGetValue(girl, out var byGirl))
        {
            return byGirl;
        }

        return null;
    }

    public GirlPairRelationshipType? GetEffectiveRelationshipStatus(int roundIndex = 0)
    {
        if (Pairs != null && Pairs.Count > 0 && roundIndex >= 0)
        {
            var entry = Pairs[roundIndex % Pairs.Count];
            if (entry?.RelationshipStatus != null) return entry.RelationshipStatus;
        }

        return RelationshipStatus;
    }

    public static void ResolveGirlsFromPair(
        GirlPairDefinition pair,
        bool sidesFlipped,
        out GirlDefinition leftGirl,
        out GirlDefinition rightGirl)
    {
        if (ReferenceEquals(pair, null))
        {
            leftGirl = null;
            rightGirl = null;
            return;
        }

        var expGirls = ModInterface.Data != null ? pair.GetExpansion()?.GetGirls(sidesFlipped) : null;
        if (expGirls != null && expGirls.Count >= 2)
        {
            leftGirl = expGirls[0];
            rightGirl = expGirls[1];
            return;
        }

        leftGirl = sidesFlipped ? pair.girlDefinitionTwo : pair.girlDefinitionOne;
        rightGirl = sidesFlipped ? pair.girlDefinitionOne : pair.girlDefinitionTwo;
    }

    public static List<AilmentDefinition> ResolveAilmentDefinitions(
        GirlDefinition girlDef,
        IReadOnlyList<int> learnedBaggage,
        int activeBaggageIndex,
        PuzzleCharacterSetup charSetup,
        SettingDifficulty effectiveDifficulty)
    {
        var result = new List<AilmentDefinition>();
        var mode = charSetup?.BaggageMode ?? PuzzleBaggageMode.Default;

        switch (mode)
        {
            case PuzzleBaggageMode.None:
                return result;

            case PuzzleBaggageMode.Specific:
                if (charSetup?.SpecificBaggageItems != null)
                {
                    foreach (var item in charSetup.SpecificBaggageItems)
                    {
                        var ail = ReferenceEquals(item, null) ? null : item.ailmentDefinition;
                        if (!ReferenceEquals(ail, null) && !result.Contains(ail))
                        {
                            result.Add(ail);
                        }
                    }
                }

                if (charSetup?.SpecificAilments != null)
                {
                    foreach (var ail in charSetup.SpecificAilments)
                    {
                        if (!ReferenceEquals(ail, null) && !result.Contains(ail))
                        {
                            result.Add(ail);
                        }
                    }
                }
                return result;

            case PuzzleBaggageMode.AllGirlBaggage:
                if (!ReferenceEquals(girlDef, null) && girlDef.baggageItemDefs != null)
                {
                    foreach (var item in girlDef.baggageItemDefs)
                    {
                        var ail = ReferenceEquals(item, null) ? null : item.ailmentDefinition;
                        if (!ReferenceEquals(ail, null) && !result.Contains(ail))
                        {
                            result.Add(ail);
                        }
                    }
                }
                return result;

            case PuzzleBaggageMode.Default:
            default:
                if (ReferenceEquals(girlDef, null)
                    || girlDef.baggageItemDefs == null
                    || girlDef.baggageItemDefs.Count == 0
                    || effectiveDifficulty == SettingDifficulty.EASY
                    || learnedBaggage == null
                    || learnedBaggage.Count == 0)
                {
                    return result;
                }

                if (effectiveDifficulty == SettingDifficulty.HARD)
                {
                    for (int i = 0; i < learnedBaggage.Count; i++)
                    {
                        var idx = learnedBaggage[i];
                        if (idx >= 0 && idx < girlDef.baggageItemDefs.Count)
                        {
                            var item = girlDef.baggageItemDefs[idx];
                            var ail = ReferenceEquals(item, null) ? null : item.ailmentDefinition;
                            if (!ReferenceEquals(ail, null)) result.Add(ail);
                        }
                    }
                    return result;
                }

                var clampedPos = Math.Max(0, Math.Min(activeBaggageIndex, learnedBaggage.Count - 1));
                var baggageIdx = learnedBaggage[clampedPos];
                if (baggageIdx >= 0 && baggageIdx < girlDef.baggageItemDefs.Count)
                {
                    var item = girlDef.baggageItemDefs[baggageIdx];
                    var ail = ReferenceEquals(item, null) ? null : item.ailmentDefinition;
                    if (!ReferenceEquals(ail, null)) result.Add(ail);
                }
                return result;
        }
    }

    /// <summary>
    /// Captures and applies temporary <see cref="PlayerFile"/> overrides (daytime and pair relationship status)
    /// before departing into the puzzle. When <see cref="SandboxMode"/> is true, <see cref="RestoreTemporaryOverrides"/>
    /// reverts them after the puzzle ends or disposes.
    /// </summary>
    public void ApplyTemporaryOverrides(PlayerFile playerFile, GirlPairDefinition activePair)
    {
        if (PuzzleTypeId != PuzzleStateId.Tutorial
            && (GridColsOverride.HasValue || GridRowsOverride.HasValue)
            && ModInterface.State != null)
        {
            if (!_hasSavedGridDimensions)
            {
                _savedGridCols = ModInterface.State.PuzzleGridCols;
                _savedGridRows = ModInterface.State.PuzzleGridRows;
                _savedGridColsOverride = ModInterface.State.PuzzleGridColsOverride;
                _savedGridRowsOverride = ModInterface.State.PuzzleGridRowsOverride;
                _hasSavedGridDimensions = true;
            }

            if (GridColsOverride.HasValue)
            {
                var cols = Math.Max(3, Math.Min(20, GridColsOverride.Value));
                ModInterface.State.PuzzleGridCols = cols;
                ModInterface.State.PuzzleGridColsOverride = cols;
            }
            if (GridRowsOverride.HasValue)
            {
                var rows = Math.Max(3, Math.Min(20, GridRowsOverride.Value));
                ModInterface.State.PuzzleGridRows = rows;
                ModInterface.State.PuzzleGridRowsOverride = rows;
            }
        }

        if (playerFile == null || _hasSavedSnapshot) return;
        _hasSavedSnapshot = true;

        _savedDaytimeElapsed = playerFile.daytimeElapsed;
        if (DaytimeOverride.HasValue)
        {
            playerFile.PushDaytimeTo(DaytimeOverride.Value);
        }

        if (!ReferenceEquals(activePair, null) && RelationshipStatus.HasValue)
        {
            var filePair = playerFile.GetPlayerFileGirlPair(activePair);
            if (filePair != null)
            {
                _savedPairRelationships.Add((filePair, filePair.relationshipType));
                filePair.relationshipType = RelationshipStatus.Value;
            }
        }

        if (Pairs != null)
        {
            foreach (var entry in Pairs)
            {
                if (entry == null || ReferenceEquals(entry.Pair, null)) continue;
                var targetRel = entry.RelationshipStatus ?? RelationshipStatus;
                if (!targetRel.HasValue) continue;

                var filePair = playerFile.GetPlayerFileGirlPair(entry.Pair);
                if (filePair != null && !_savedPairRelationships.Exists(x => ReferenceEquals(x.pair, filePair)))
                {
                    _savedPairRelationships.Add((filePair, filePair.relationshipType));
                    filePair.relationshipType = targetRel.Value;
                }
            }
        }
    }

    internal void TrackFileGirlForRestore(PlayerFileGirl fileGirl)
    {
        if (fileGirl == null || !SandboxMode) return;
        if (!_savedBaggageIndexes.Exists(x => ReferenceEquals(x.girl, fileGirl)))
        {
            _savedBaggageIndexes.Add((fileGirl, fileGirl.activeBaggageIndex));
        }
    }

    public void RestoreTemporaryOverrides()
    {
        if (_hasSavedGridDimensions)
        {
            _hasSavedGridDimensions = false;
            if (ModInterface.State != null)
            {
                ModInterface.State.PuzzleGridCols = _savedGridCols;
                ModInterface.State.PuzzleGridRows = _savedGridRows;
                ModInterface.State.PuzzleGridColsOverride = _savedGridColsOverride;
                ModInterface.State.PuzzleGridRowsOverride = _savedGridRowsOverride;
            }
        }

        if (!_hasSavedSnapshot || !SandboxMode) return;
        _hasSavedSnapshot = false;

        if (Game.Persistence?.playerFile != null && DaytimeOverride.HasValue)
        {
            Game.Persistence.playerFile.daytimeElapsed = _savedDaytimeElapsed;
        }

        foreach (var (girl, activeIdx) in _savedBaggageIndexes)
        {
            if (girl != null) girl.activeBaggageIndex = activeIdx;
        }
        _savedBaggageIndexes.Clear();

        foreach (var (pair, rel) in _savedPairRelationships)
        {
            if (pair != null) pair.relationshipType = rel;
        }
        _savedPairRelationships.Clear();
    }
}
