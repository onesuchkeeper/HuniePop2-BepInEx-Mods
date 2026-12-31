using Hp2BaseMod;
using RogueDate.Modding;

namespace RogueDate.Content.PhoneTabs;

internal sealed class ShopPhoneTab : IRoguePhoneTab
{
    public RelativeId Id => Ids.PhoneTabs.Shop;
    public string Label => "Shop";
    public int Order => 0;
    public bool ShowInTabBar => true;
    public string SpriteName => "ui_phone_button_store";

    public void BuildContent(RoguePhoneTabContext context) => context.Dock.BuildShopTab();
}

internal sealed class GirlsPhoneTab : IRoguePhoneTab
{
    public RelativeId Id => Ids.PhoneTabs.Girls;
    public string Label => "Girls";
    public int Order => 1;
    public bool ShowInTabBar => true;
    public string SpriteName => "ui_phone_button_girls";

    public void BuildContent(RoguePhoneTabContext context) => context.Dock.BuildGirlsTab();
}

internal sealed class InspectorPhoneTab : IRoguePhoneTab
{
    public RelativeId Id => Ids.PhoneTabs.Inspector;
    public string Label => "Inspector";
    public int Order => 2;
    public bool ShowInTabBar => false;
    public string SpriteName => null;

    public void BuildContent(RoguePhoneTabContext context) => context.Dock.BuildInspectorTab();
}

internal sealed class StatsPhoneTab : IRoguePhoneTab
{
    public RelativeId Id => Ids.PhoneTabs.Stats;
    public string Label => "Stats";
    public int Order => 3;
    public bool ShowInTabBar => true;
    public string SpriteName => "ui_phone_button_stats";

    public void BuildContent(RoguePhoneTabContext context) => context.Dock.BuildStatsTab();
}
