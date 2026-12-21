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
/// Registers the six real baggages (items, ailments, cutscenes, and puzzle dialog triggers)
/// over HuniePop Ultimate's placeholder baggage slots for Tiffany and Audrey.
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
            girlId: HpuGirls.Tiffany,
            name: "Mommy Issues",
            description: "Romance tokens also count as Tiffany’s least desired affection type.",
            iconAssetName: "bag_tiffany_mommy_issues",
            ailmentFactory: a => new MommyIssuesAilment(a),
            cutsceneSteps: BuildTiffanyMommyIssuesCutscene(assets),
            assets: assets);

        RegisterBaggage(
            id: HpuItems.Tiffany.Baggage2,
            girlId: HpuGirls.Tiffany,
            name: "People Pleaser",
            description: "Tiffany gives some of her sentiment, stamina and passion matches to her date instead.",
            iconAssetName: "bag_tiffany_people_pleaser",
            ailmentFactory: a => new PeoplePleaserAilment(a),
            cutsceneSteps: BuildTiffanyPeoplePleaserCutscene(assets),
            assets: assets);

        RegisterBaggage(
            id: HpuItems.Tiffany.Baggage3,
            girlId: HpuGirls.Tiffany,
            name: "Perfectionist",
            description: "Power tokens have a 50% chance to not be scored and remain on the grid while Tiffany waits for the best opportunity to use them.",
            iconAssetName: "bag_tiffany_perfectionist",
            ailmentFactory: a => new PerfectionistAilment(a),
            cutsceneSteps: BuildTiffanyPerfectionistCutscene(assets),
            assets: assets);

        // Audrey Baggages
        RegisterBaggage(
            id: HpuItems.Audrey.Baggage1,
            girlId: HpuGirls.Audrey,
            name: "Mega Bitch",
            description: "Audrey loses 5% Passion whenever sentiment is matched on her or her date.",
            iconAssetName: "bag_audrey_mega_bitch",
            ailmentFactory: a => new MegaBitchAilment(a),
            cutsceneSteps: BuildAudreyMegaBitchCutscene(assets),
            assets: assets);

        RegisterBaggage(
            id: HpuItems.Audrey.Baggage2,
            girlId: HpuGirls.Audrey,
            name: "Materialistic",
            description: "Audrey earns 50% affection until given a date gift.",
            iconAssetName: "bag_audrey_materialistic",
            ailmentFactory: a => new MaterialisticAilment(a),
            cutsceneSteps: BuildAudreyMaterialisticCutscene(assets),
            assets: assets);

        RegisterBaggage(
            id: HpuItems.Audrey.Baggage3,
            girlId: HpuGirls.Audrey,
            name: "Addict",
            description: "After matching a power token on Audrey, focus is locked to her, she no longer loses stamina, and she becomes upset if a match of 3 without a power token is made.",
            iconAssetName: "bag_audrey_addict",
            ailmentFactory: a => new AddictAilment(a),
            cutsceneSteps: BuildAudreyAddictCutscene(assets),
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
        RelativeId girlId,
        string name,
        string description,
        string iconAssetName,
        Func<Ailment, IScriptedAilment> ailmentFactory,
        List<IGameDefinitionInfo<CutsceneStepSubDefinition>> cutsceneSteps,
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
            CutsceneDefinitionID = id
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

        ModInterface.DataMod.AddDataMod(new CutsceneDataMod(id, InsertStyle.replace, OverridePriority)
        {
            CleanUpType = CutsceneCleanUpType.FULL,
            Steps = cutsceneSteps
        });
    }

    private static CutsceneStepInfo Say(RelativeId girlId, AssetLoader assets, string text, string audioName, GirlExpressionType expr, bool lockBox = false, bool eyesClosed = false)
        => CutsceneStepUtility.MakeDialogLineInfo(assets.CreateDialogLine(text, audioName, expr, eyesClosed), lockBox).TargetGirl(girlId);

    private static CutsceneStepInfo SayYuri(
        RelativeId girlId,
        AssetLoader assets,
        string text,
        string audioName,
        string yuriText,
        string yuriAudioName,
        GirlExpressionType expr,
        bool lockBox = false)
    {
        var line = assets.CreateDialogLine(text, audioName, expr);
        line.Yuri = true;
        line.YuriDialogText = yuriText;
        line.YuriAudioClipInfo = assets.TryCreateAudioClipInfo(yuriAudioName);
        return CutsceneStepUtility.MakeDialogLineInfo(line, lockBox).TargetGirl(girlId);
    }

    private static CutsceneDialogOptionInfo Option(string text, params IGameDefinitionInfo<CutsceneStepSubDefinition>[] steps)
        => new CutsceneDialogOptionInfo
        {
            DialogOptionText = text,
            Steps = new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>(steps)
        };

    private static List<IGameDefinitionInfo<CutsceneStepSubDefinition>> BuildTiffanyMommyIssuesCutscene(AssetLoader assets)
    {
        var t = HpuGirls.Tiffany;
        return new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
        {
            Say(t, assets, "Hey, so, I… saw my mom here earlier today…", "vo_tiffany_bag1_01", GirlExpressionType.DISAPPOINTED),
            Say(t, assets, "She was at the hotel bar with Audrey’s aunt of all people. But I don’t think she saw me.", "vo_tiffany_bag1_02", GirlExpressionType.DISAPPOINTED, lockBox: true),
            CutsceneStepUtility.MakeDialogOptionsInfo(new IGameDefinitionInfo<CutsceneDialogOptionSubDefinition>[]
            {
                Option("Do you think she followed you here?",
                    Say(t, assets, "No. At least, I don’t think so. She used to come out here sometimes for work.", "vo_tiffany_bag1_opt1", GirlExpressionType.CONFUSED)),
                Option("Is she that nicotine-powered cougar with the legendary rack?",
                    Say(t, assets, "I… guess that is one way to describe her. You’ve met her?", "vo_tiffany_bag1_opt2", GirlExpressionType.CONFUSED)),
                Option("You don’t sound happy about that")
            }, shuffle: true),
            Say(t, assets, "Is it okay... to not forgive someone?", "vo_tiffany_bag1_03", GirlExpressionType.DISAPPOINTED, eyesClosed: true),
            Say(t, assets, "Things didn’t go that well the last time we talked…", "vo_tiffany_bag1_04", GirlExpressionType.DISAPPOINTED),
            Say(t, assets, "She was so drunk. I doubt she even remembers.", "vo_tiffany_bag1_05", GirlExpressionType.DISAPPOINTED)
        };
    }

    private static List<IGameDefinitionInfo<CutsceneStepSubDefinition>> BuildTiffanyPeoplePleaserCutscene(AssetLoader assets)
    {
        var t = HpuGirls.Tiffany;
        return new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
        {
            Say(t, assets, "Do you think Audrey and Nikki are having a good time?", "vo_tiffany_bag2_01", GirlExpressionType.INQUISITIVE, lockBox: true),
            CutsceneStepUtility.MakeDialogOptionsInfo(new IGameDefinitionInfo<CutsceneDialogOptionSubDefinition>[]
            {
                Option("I’m not sure Audrey is capable of that…",
                    Say(t, assets, "Oh, be nice! She has plenty of fun, but it’s usually at parties.", "vo_tiffany_bag2_opt1", GirlExpressionType.ANNOYED)),
                Option("Nikki is a bit of a homebody",
                    Say(t, assets, "She gets out! Sometimes… at least once a month!", "vo_tiffany_bag2_opt2", GirlExpressionType.SHY)),
                Option("It’s a tropical paradise, how could they not?")
            }, shuffle: true),
            Say(t, assets, "I’m just a little worried that nature isn’t so much their scene.", "vo_tiffany_bag2_02", GirlExpressionType.DISAPPOINTED),
            Say(t, assets, "I hope they didn’t feel pressured into coming along…", "vo_tiffany_bag2_03", GirlExpressionType.SHY)
        };
    }

    private static List<IGameDefinitionInfo<CutsceneStepSubDefinition>> BuildTiffanyPerfectionistCutscene(AssetLoader assets)
    {
        var t = HpuGirls.Tiffany;
        return new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
        {
            Say(t, assets, "I’ve been meaning to get out to Inna De Poona for forever!", "vo_tiffany_bag3_01", GirlExpressionType.EXCITED),
            Say(t, assets, "I actually started to plan this trip back when you first took me to that water park, remember?", "vo_tiffany_bag3_02", GirlExpressionType.EXCITED, lockBox: true),
            CutsceneStepUtility.MakeDialogOptionsInfo(new IGameDefinitionInfo<CutsceneDialogOptionSubDefinition>[]
            {
                Option("You’ve been planning for that long?",
                    Say(t, assets, "Only a couple years. You should have seen my sweet 16, I started those plans when I was 10!", "vo_tiffany_bag3_opt1", GirlExpressionType.EXCITED)),
                new CutsceneDialogOptionInfo
                {
                    DialogOptionText = "Couldn’t get enough of my trunks huh?",
                    Yuri = true,
                    YuriDialogOptionText = "Couldn’t get enough of my bikini huh?",
                    Steps = new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
                    {
                        SayYuri(t, assets,
                            "I admit it, you do look cute in them.", "vo_tiffany_bag3_opt2_m",
                            "I admit it, you do look cute in it.", "vo_tiffany_bag3_opt2_f",
                            GirlExpressionType.SHY)
                    }
                },
                Option("That’s kinda freaky. But impressive.",
                    Say(t, assets, "It’s not that weird right?", "vo_tiffany_bag3_opt3", GirlExpressionType.SHY))
            }, shuffle: true),
            Say(t, assets, "I just wanted to make sure every little thing was perfect!", "vo_tiffany_bag3_03", GirlExpressionType.EXCITED)
        };
    }

    private static List<IGameDefinitionInfo<CutsceneStepSubDefinition>> BuildAudreyMegaBitchCutscene(AssetLoader assets)
    {
        var a = HpuGirls.Audrey;
        return new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
        {
            Say(a, assets, "Well? Say something.", "vo_audrey_bag1_01", GirlExpressionType.ANNOYED, lockBox: true),
            CutsceneStepUtility.MakeDialogOptionsInfo(new IGameDefinitionInfo<CutsceneDialogOptionSubDefinition>[]
            {
                Option("“Something”",
                    Say(a, assets, "Oh, way to go, smartass.", "vo_audrey_bag1_opt1", GirlExpressionType.SARCASTIC)),
                Option("What?",
                    Say(a, assets, "“What?” Fuck, you’re dense.", "vo_audrey_bag1_opt2", GirlExpressionType.ANNOYED)),
                Option("Uhhh, fuck these birds, am I right?",
                    Say(a, assets, "Was that supposed to be funny? The fuck does that even mean?", "vo_audrey_bag1_opt3", GirlExpressionType.CONFUSED))
            }, shuffle: true),
            Say(a, assets, "You spend so much time sucking dick you forget how to form a damn sentence?", "vo_audrey_bag1_02", GirlExpressionType.SARCASTIC),
            Say(a, assets, "God, you’re pathetic.", "vo_audrey_bag1_03", GirlExpressionType.ANNOYED)
        };
    }

    private static List<IGameDefinitionInfo<CutsceneStepSubDefinition>> BuildAudreyMaterialisticCutscene(AssetLoader assets)
    {
        var a = HpuGirls.Audrey;
        return new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
        {
            Say(a, assets, "So… what’d you get me?", "vo_audrey_bag2_01", GirlExpressionType.INQUISITIVE, lockBox: true),
            CutsceneStepUtility.MakeDialogOptionsInfo(new IGameDefinitionInfo<CutsceneDialogOptionSubDefinition>[]
            {
                Option("Uh… my charming personality?",
                    Say(a, assets, "I know you didn’t just try and pull that shit.", "vo_audrey_bag2_opt1", GirlExpressionType.ANNOYED)),
                Option("I didn’t know I was supposed to bring something.",
                    Say(a, assets, "Don’t give me that shit, you’ve known me long enough to get how this works.", "vo_audrey_bag2_opt2", GirlExpressionType.ANNOYED)),
                Option("Oh! The hotel rooms all have free lotion and tissues!",
                    Say(a, assets, "Oh great, the virgin special.", "vo_audrey_bag2_opt3", GirlExpressionType.SARCASTIC))
            }, shuffle: true),
            Say(a, assets, "Listen, I don’t do broke.", "vo_audrey_bag2_02", GirlExpressionType.ANNOYED),
            Say(a, assets, "Either you get with the goods, or I’m gone.", "vo_audrey_bag2_03", GirlExpressionType.DISAPPOINTED)
        };
    }

    private static List<IGameDefinitionInfo<CutsceneStepSubDefinition>> BuildAudreyAddictCutscene(AssetLoader assets)
    {
        var a = HpuGirls.Audrey;
        return new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
        {
            Say(a, assets, "Fuck, I’m out of coke. How much you got on you?", "vo_audrey_bag3_01", GirlExpressionType.EXHAUSTED, lockBox: true),
            CutsceneStepUtility.MakeDialogOptionsInfo(new IGameDefinitionInfo<CutsceneDialogOptionSubDefinition>[]
            {
                Option("You can’t bring that shit on a plane!",
                    Say(a, assets, "Ha, only if you’re a pussy you can’t!", "vo_audrey_bag3_opt1", GirlExpressionType.SARCASTIC)),
                Option("I think there’s a vending machine back that way.",
                    Say(a, assets, "Not soda, dumbass.", "vo_audrey_bag3_opt2", GirlExpressionType.ANNOYED)),
                Option("I know this cleaning lady, Nora, who could probably get you some.",
                    Say(a, assets, "Really? You better not be fucking with me.", "vo_audrey_bag3_opt3", GirlExpressionType.EXCITED))
            }, shuffle: true),
            Say(a, assets, "I ran out this morning. I’m fucking dying over here.", "vo_audrey_bag3_02", GirlExpressionType.EXHAUSTED),
            Say(a, assets, "That rave’s gonna suck if I can’t get totally wired.", "vo_audrey_bag3_03", GirlExpressionType.DISAPPOINTED)
        };
    }
}
