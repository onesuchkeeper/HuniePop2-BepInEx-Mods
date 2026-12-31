using Hp2BaseMod;
using RogueDate.Modding;

namespace RogueDate.Content.Phases;

internal sealed class LocationSelectPhase : IRogueRoundPhase
{
    public RelativeId Id => Ids.Phases.LocationSelect;
    public bool IsHolodeckPhase => true;
    public bool ShowLocationEdgeStrips => false;
    public bool PlayLocationArrivalGreeting => false;
    public bool PreserveInPlaceHologramsOnPuzzleExit => false;

    public void BuildView(RoguePhaseViewContext context) => context.Overlay.BuildLocationSelectView();
}

internal sealed class RelicChoicePhase : IRogueRoundPhase
{
    public RelativeId Id => Ids.Phases.RelicChoice;
    public bool IsHolodeckPhase => true;
    public bool ShowLocationEdgeStrips => false;
    public bool PlayLocationArrivalGreeting => false;
    public bool PreserveInPlaceHologramsOnPuzzleExit => false;

    public void BuildView(RoguePhaseViewContext context) => context.Overlay.BuildRelicChoiceView();
}

internal sealed class BossGauntletPhase : IRogueRoundPhase
{
    public RelativeId Id => Ids.Phases.BossGauntlet;
    public bool IsHolodeckPhase => true;
    public bool ShowLocationEdgeStrips => false;
    public bool PlayLocationArrivalGreeting => false;
    public bool PreserveInPlaceHologramsOnPuzzleExit => false;

    public void BuildView(RoguePhaseViewContext context) => context.Overlay.BuildBossSelectView(animate: true);
}

internal sealed class RapPhase : IRogueRoundPhase
{
    public RelativeId Id => Ids.Phases.Rap;
    public bool IsHolodeckPhase => false;
    public bool ShowLocationEdgeStrips => true;
    public bool PlayLocationArrivalGreeting => true;
    public bool PreserveInPlaceHologramsOnPuzzleExit => false;

    public void BuildView(RoguePhaseViewContext context) => context.Overlay.BuildRapChoiceModal();
}

internal sealed class ActionsPhase : IRogueRoundPhase
{
    public RelativeId Id => Ids.Phases.Actions;
    public bool IsHolodeckPhase => false;
    public bool ShowLocationEdgeStrips => true;
    public bool PlayLocationArrivalGreeting => true;
    public bool PreserveInPlaceHologramsOnPuzzleExit => false;

    public void BuildView(RoguePhaseViewContext context) => context.Overlay.BuildActionsView();
}

internal sealed class ShopPhase : IRogueRoundPhase
{
    public RelativeId Id => Ids.Phases.Shop;
    public bool IsHolodeckPhase => false;
    public bool ShowLocationEdgeStrips => true;
    public bool PlayLocationArrivalGreeting => false;
    public bool PreserveInPlaceHologramsOnPuzzleExit => false;

    public void BuildView(RoguePhaseViewContext context) => context.Overlay.BuildShopView();
}

internal sealed class DateChoicePhase : IRogueRoundPhase
{
    public RelativeId Id => Ids.Phases.DateChoice;
    public bool IsHolodeckPhase => false;
    public bool ShowLocationEdgeStrips => true;
    public bool PlayLocationArrivalGreeting => false;
    public bool PreserveInPlaceHologramsOnPuzzleExit => false;

    public void BuildView(RoguePhaseViewContext context) => context.Overlay.BuildDateChoiceView();
}

internal sealed class InPuzzlePhase : IRogueRoundPhase
{
    public RelativeId Id => Ids.Phases.InPuzzle;
    public bool IsHolodeckPhase => false;
    public bool ShowLocationEdgeStrips => false;
    public bool PlayLocationArrivalGreeting => false;
    public bool PreserveInPlaceHologramsOnPuzzleExit => false;

    public void BuildView(RoguePhaseViewContext context)
    {
    }
}

internal sealed class PostSoloRemovalPhase : IRogueRoundPhase
{
    public RelativeId Id => Ids.Phases.PostSoloRemoval;
    public bool IsHolodeckPhase => false;
    public bool ShowLocationEdgeStrips => false;
    public bool PlayLocationArrivalGreeting => false;
    public bool PreserveInPlaceHologramsOnPuzzleExit => true;

    public void BuildView(RoguePhaseViewContext context) => context.Overlay.BuildPostSoloRemovalView();
}

internal sealed class RunSummaryPhase : IRogueRoundPhase
{
    public RelativeId Id => Ids.Phases.RunSummary;
    public bool IsHolodeckPhase => false;
    public bool ShowLocationEdgeStrips => false;
    public bool PlayLocationArrivalGreeting => false;
    public bool PreserveInPlaceHologramsOnPuzzleExit => false;

    public void BuildView(RoguePhaseViewContext context)
        => context.Overlay.ShowRunEndedSummary(victory: false, "Run ended.");
}
