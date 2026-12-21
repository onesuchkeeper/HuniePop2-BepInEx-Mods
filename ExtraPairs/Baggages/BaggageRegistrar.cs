using System;
using System.Collections.Generic;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using HpuGirls = HuniePopUltimate.Girls;
using HpuItems = HuniePopUltimate.Items;

namespace ExtraPairs.Baggages;

/// <summary>
/// Registers the six real baggages (items, ailments, and puzzle dialog triggers)
/// over HuniePop Ultimate's placeholder baggage slots for Tiffany and Audrey.
/// Their reveal cutscenes are loaded from JSON.
/// </summary>
internal static class BaggageRegistrar
{
    private const int OverridePriority = 10;

    public static void RegisterDataMods(AssetLoader assets)
    {
        RegisterDialogTriggers(assets);

        // Tiffany Baggages
        RegisterBaggage(
            id: HpuItems.Tiffany.Baggage1,
            cutsceneId: Ids.Cutscenes.TiffanyMommyIssues,
            girlId: HpuGirls.Tiffany,
            name: "Mommy Issues",
            description: "Romance tokens also count as Tiffany’s least desired affection type.",
            iconAssetName: "bag_tiffany_mommy_issues",
            ailmentFactory: a => new MommyIssuesAilment(a),
            assets: assets);

        RegisterBaggage(
            id: HpuItems.Tiffany.Baggage2,
            cutsceneId: Ids.Cutscenes.TiffanyPeoplePleaser,
            girlId: HpuGirls.Tiffany,
            name: "People Pleaser",
            description: "Tiffany gives some of her sentiment, stamina and passion matches to her date instead.",
            iconAssetName: "bag_tiffany_people_pleaser",
            ailmentFactory: a => new PeoplePleaserAilment(a),
            assets: assets);

        RegisterBaggage(
            id: HpuItems.Tiffany.Baggage3,
            cutsceneId: Ids.Cutscenes.TiffanyPerfectionist,
            girlId: HpuGirls.Tiffany,
            name: "Perfectionist",
            description: "Power tokens have a 50% chance to not be scored and remain on the grid while Tiffany waits for the best opportunity to use them.",
            iconAssetName: "bag_tiffany_perfectionist",
            ailmentFactory: a => new PerfectionistAilment(a),
            assets: assets);

        // Audrey Baggages
        RegisterBaggage(
            id: HpuItems.Audrey.Baggage1,
            cutsceneId: Ids.Cutscenes.AudreyMegaBitch,
            girlId: HpuGirls.Audrey,
            name: "Mega Bitch",
            description: "Audrey loses 5% Passion whenever sentiment is matched on her or her date.",
            iconAssetName: "bag_audrey_mega_bitch",
            ailmentFactory: a => new MegaBitchAilment(a),
            assets: assets);

        RegisterBaggage(
            id: HpuItems.Audrey.Baggage2,
            cutsceneId: Ids.Cutscenes.AudreyMaterialistic,
            girlId: HpuGirls.Audrey,
            name: "Materialistic",
            description: "Audrey earns 50% affection until given a date gift.",
            iconAssetName: "bag_audrey_materialistic",
            ailmentFactory: a => new MaterialisticAilment(a),
            assets: assets);

        RegisterBaggage(
            id: HpuItems.Audrey.Baggage3,
            cutsceneId: Ids.Cutscenes.AudreyAddict,
            girlId: HpuGirls.Audrey,
            name: "Addict",
            description: "After matching a power token on Audrey, focus is locked to her, she no longer loses stamina, and she becomes upset if a match of 3 without a power token is made.",
            iconAssetName: "bag_audrey_addict",
            ailmentFactory: a => new AddictAilment(a),
            assets: assets);
    }

    private static void RegisterDialogTriggers(AssetLoader assets)
    {
        ModInterface.DataMod.AddDataMod(new DialogTriggerDataMod(Ids.DialogTriggers.PerfectionistTriggered, InsertStyle.replace)
        {
            ForceType = DialogTriggerForceType.NONE,
            Priority = 1
        });

        ModInterface.DataMod.AddDataMod(new DialogTriggerDataMod(Ids.DialogTriggers.AddictLockedMatch, InsertStyle.replace)
        {
            ForceType = DialogTriggerForceType.NONE,
            Priority = 1
        });

        ModInterface.DataMod.AddDataMod(new GirlDataMod(HpuGirls.Tiffany, InsertStyle.append, OverridePriority)
        {
            LinesByDialogTriggerId = new Dictionary<RelativeId, List<IDialogLineDataMod>>
            {
                [Ids.DialogTriggers.PerfectionistTriggered] = new List<IDialogLineDataMod>
                {
                    assets.CreateDialogLine("Are you sure?", "vo_tiffany_bag3_trig_01", GirlExpressionType.INQUISITIVE, assignUniqueId: true),
                    assets.CreateDialogLine("Hold on a sec", "vo_tiffany_bag3_trig_02", GirlExpressionType.CONFUSED, assignUniqueId: true),
                    assets.CreateDialogLine("I think we should do that later", "vo_tiffany_bag3_trig_03", GirlExpressionType.SHY, assignUniqueId: true)
                }
            }
        });

        ModInterface.DataMod.AddDataMod(new GirlDataMod(HpuGirls.Audrey, InsertStyle.append, OverridePriority)
        {
            LinesByDialogTriggerId = new Dictionary<RelativeId, List<IDialogLineDataMod>>
            {
                [Ids.DialogTriggers.AddictLockedMatch] = new List<IDialogLineDataMod>
                {
                    assets.CreateDialogLine("Fuck yeah", "vo_audrey_bag3_trig_01", GirlExpressionType.EXCITED, assignUniqueId: true),
                    assets.CreateDialogLine("Give it", "vo_audrey_bag3_trig_02", GirlExpressionType.HORNY, assignUniqueId: true),
                    assets.CreateDialogLine("Woo!", "vo_audrey_bag3_trig_03", GirlExpressionType.EXCITED, assignUniqueId: true)
                }
            }
        });
    }

    private static void RegisterBaggage(
        RelativeId id,
        RelativeId cutsceneId,
        RelativeId girlId,
        string name,
        string description,
        string iconAssetName,
        Func<Ailment, IScriptedAilment> ailmentFactory,
        AssetLoader assets)
    {
        var itemMod = new ItemDataMod(id, InsertStyle.replace, OverridePriority)
        {
            ItemName = name,
            ItemDescription = description,
            CategoryPrefix = "Baggage",
            TooltipColorIndex = (int)ItemType.BAGGAGE,
            GirlDefinitionID = girlId,
            AilmentDefinitionID = id,
            CutsceneDefinitionID = cutsceneId
        };

        var spriteInfo = assets.TryCreateSpriteInfo(iconAssetName);
        if (spriteInfo != null)
        {
            itemMod.ItemSpriteInfo = spriteInfo;
        }

        ModInterface.DataMod.AddDataMod(itemMod);

        ModInterface.DataMod.AddDataMod(new AilmentDataMod(id, InsertStyle.replace, OverridePriority)
        {
            ItemDefinitionID = id,
            Triggers = new List<IGameDefinitionInfo<AilmentTriggerSubDefinition>>(),
            ScriptedAilmentFactory = ailmentFactory
        });
    }
}
