using RogueDate.Data;
using RogueDate.Systems;
using RogueDate.UI;
using UnityEngine;

namespace RogueDate.Modding;

/// <summary>
/// Context passed to <see cref="IRoguePhoneTab.BuildContent"/> inside <see cref="RogueCellphoneDock"/>.
/// </summary>
public sealed class RoguePhoneTabContext
{
    public RogueRunState Run { get; }
    public RogueProfileData Profile { get; }
    public RogueGirlCatalog Catalog { get; }
    public RectTransform ScreenRoot { get; }
    public Hp2BaseMod.RelativeId InspectedGirlId { get; }
    public bool IsStandalone { get; }
    internal RogueCellphoneDock Dock { get; }

    internal RoguePhoneTabContext(
        RogueRunState run,
        RogueProfileData profile,
        RogueGirlCatalog catalog,
        RectTransform screenRoot,
        Hp2BaseMod.RelativeId inspectedGirlId,
        bool isStandalone,
        RogueCellphoneDock dock)
    {
        Run = run;
        Profile = profile;
        Catalog = catalog;
        ScreenRoot = screenRoot;
        InspectedGirlId = inspectedGirlId;
        IsStandalone = isStandalone;
        Dock = dock;
    }

    public void SwitchTab(Hp2BaseMod.RelativeId tabId) => Dock.SwitchTab(tabId);
    public void InspectGirl(Hp2BaseMod.RelativeId girlId) => Dock.OpenInspector(girlId);
    public void CloseDock() => Dock.Close();
}

/// <summary>
/// Extensible tab rendered inside the Rogue Date cellphone dock.
/// </summary>
public interface IRoguePhoneTab : IRogueIdentifiable
{
    string Label { get; }
    int Order { get; }
    bool ShowInTabBar { get; }
    string SpriteName { get; }
    void BuildContent(RoguePhoneTabContext context);
}
