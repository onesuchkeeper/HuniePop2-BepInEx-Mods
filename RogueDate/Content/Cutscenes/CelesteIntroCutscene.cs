using System;
using System.Collections.Generic;
using DG.Tweening;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.ModGameData;
using Hp2BaseMod.Utility;
using RogueDate.Data;
using RogueDate.Ids;
using SingleCore;
using UnityEngine;

namespace RogueDate.Content.Cutscenes;

/// <summary>
/// Registers and drives the Celeste Intro Scene (Design Doc Section 2.1):
/// Triggers on Hub arrival after leaving another location; Kyu enters on the right,
/// then after a brief pause the hologram SFX plays and Celeste flickers in on the left.
/// </summary>
internal static class CelesteIntroCutscene
{
    private const float PRE_HOLOGRAM_DELAY_SECONDS = 2.0f;

    public static void Register()
    {
        var steps = new List<IGameDefinitionInfo<CutsceneStepSubDefinition>>
        {
            new FunctionalCutsceneStepInfo(() => new FunctionalCutsceneStep(RunIntroSequence))
        };

        ModInterface.DataMod.AddDataMod(new CutsceneDataMod(Ids.Cutscenes.CelesteIntro, InsertStyle.replace)
        {
            Name = "RogueDate_CelesteIntro",
            CleanUpType = CutsceneCleanUpType.NONE,
            Steps = steps
        });
    }

    private sealed class FunctionalCutsceneStepInfo : IGameDefinitionInfo<CutsceneStepSubDefinition>
    {
        private readonly Func<CutsceneStepSubDefinition> _factory;
        public FunctionalCutsceneStepInfo(Func<CutsceneStepSubDefinition> factory) => _factory = factory;

        public void SetData(ref CutsceneStepSubDefinition def, GameDefinitionProvider provider, AssetProvider assets, InsertStyle insertStyle)
        {
            def = _factory();
        }

        public void RequestInternals(AssetProvider assets) { }
    }

    private static void RunIntroSequence(Action onComplete)
    {
        var canvas = Game.Session?.gameCanvas;
        var kyuDef = ModInterface.GameData.GetGirl(GirlId.Kyu);
        var celesteDef = ModInterface.GameData.GetGirl(ExternalIds.Celeste);

        if (canvas == null || kyuDef == null || celesteDef == null)
        {
            FinishIntro(onComplete);
            return;
        }

        var dollLeft = canvas.dollLeft;   // Celeste (Hologram)
        var dollRight = canvas.dollRight; // Kyu (Hub host)

        // Ensure Kyu is on the right with a valid hairstyle and outfit loaded, keeping Celeste hidden until the delay elapses.
        EnsureKyuLoadedWithStyle(dollRight, kyuDef);

        dollLeft.LoadGirl(celesteDef, celesteDef.defaultExpressionIndex, celesteDef.defaultHairstyleIndex, celesteDef.defaultOutfitIndex, null);
        if (dollLeft.slideLayer != null)
        {
            dollLeft.slideLayer.anchoredPosition = dollLeft.GetPositionByType(DollPositionType.OUTER);
        }

        var holo = Plugin.HologramMaterial != null
            ? HologramDollController.Attach(dollLeft, Plugin.HologramMaterial, Plugin.HologramShader)
            : null;
        holo?.SetPowerImmediate(0f);

        var step = 0;
        var branch1 = 0;
        var branch2 = 0;

        void Next()
        {
            step++;
            switch (step)
            {
                case 1:
                    Say(dollLeft, "Kyu? Kyu do you hear me?", Next);
                    break;
                case 2:
                    Say(dollRight, "Oh, Celeste, babe, thanks for getting back to me.", () =>
                    {
                        ShowChoices(new[]
                        {
                            "What? Celeste knows you? I thought she couldn't see you!",
                            "Ccceeeellllleeeesssstttee!!!!",
                            "Kyu! A third space hooker! And this one's a ghost too!"
                        }, choice =>
                        {
                            branch1 = choice;
                            Next();
                        });
                    });
                    break;
                case 3:
                    var reply1 = branch1 switch
                    {
                        0 => new[] { "She couldn't see me when I was with you. You were far from my first client." },
                        1 => new[] { "Hehe, yeah, Celeste." },
                        _ => new[]
                        {
                            "She's not a space hooker. Space hookers have wings, duh.",
                            "And ghost? Really?"
                        }
                    };
                    SayLines(dollRight, reply1, Next);
                    break;
                case 4:
                    SayLines(dollRight, new[]
                    {
                        "So, you know how I said I knew you could do it?",
                        "With the entire universe at stake I didn't want to risk it, so I first called someone with a little more interstellar experience.",
                        "You were a good plan B though. Really knocked it out of the park."
                    }, Next);
                    break;
                case 5:
                    SayLines(dollRight, new[]
                    {
                        "Celeste was one of my first clients.",
                        "From a human perspective she's straight 10, but with her own species she was somehow even more hopeless than you were.",
                        "We actually gave up there and focused on aliens. Well, aliens to her."
                    }, Next);
                    break;
                case 6:
                    SayLines(dollLeft, new[]
                    {
                        "I hope I am not too late. I do not know what you mean by space hookers, but if you are truly up against Nymphojinn you are in grave danger.",
                        "I used the huniebee one point oh you granted me and developed a tri-partner training simulator. I am transferring the program to your huniebee now.",
                        "I am used to copulating with far more partners and felt it essential to our success."
                    }, Next);
                    break;
                case 7:
                    Say(dollRight, "Actually we already took care of it, but thanks anyways!", Next);
                    break;
                case 8:
                    SayLines(dollLeft, new[]
                    {
                        "I ... I see. That's a shame. Or...",
                        "No. I'm glad we are safe. I just put a lot of work into it."
                    }, Next);
                    break;
                case 9:
                    Say(dollRight, "Well we don't need it. Thanks Celeste, byeee", Next);
                    break;
                case 10:
                    if (Plugin.HologramCloseSfxClip != null)
                    {
                        Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramCloseSfxClip, dollLeft.pauseDefinition, 1f);
                    }

                    void AfterCelesteExits()
                    {
                        dollLeft.UnloadGirl();
                        if (dollLeft.slideLayer != null)
                        {
                            dollLeft.slideLayer.anchoredPosition = dollLeft.GetPositionByType(DollPositionType.HIDDEN);
                        }

                        if (dollRight.slideLayer != null)
                        {
                            dollRight.slideLayer.DOAnchorPos(dollRight.GetPositionByType(DollPositionType.INNER), 0.35f, false).SetEase(Ease.InOutCubic);
                        }

                        Next();
                    }

                    if (holo != null)
                    {
                        var outSeq = DOTween.Sequence();
                        holo.AddFlickerOutTweens(outSeq, 0f);
                        outSeq.OnComplete(() =>
                        {
                            holo.Cleanup();
                            UnityEngine.Object.Destroy(holo);
                            AfterCelesteExits();
                        });
                        outSeq.Play();
                    }
                    else
                    {
                        AfterCelesteExits();
                    }
                    break;
                case 11:
                    ShowChoices(new[]
                    {
                        "Well that was pretty rude.",
                        "Wait! But, CccceeeellleeeeSste!!!",
                        "Did you ask her to make that?"
                    }, choice =>
                    {
                        branch2 = choice;
                        Next();
                    });
                    break;
                case 12:
                    var reply2 = branch2 switch
                    {
                        0 => "Yeah I guess you're right",
                        1 => "Calm down horndog, she's like a billion miles away.",
                        _ => "No, but what a go-getter, all taking initiative and shit."
                    };
                    Say(dollRight, reply2, Next);
                    break;
                case 13:
                    SayLines(dollRight, new[]
                    {
                        "I guess it is a shame to let it go unused.",
                        "Okay, I'll transfer the simulator to your huniebee and add Celeste's contact. You freaks have fun now."
                    }, () => FinishIntro(onComplete));
                    break;
            }
        }

        // Wait a couple seconds after Kyu enters before playing hologram_sfx and flickering Celeste in.
        var introSeq = DOTween.Sequence();
        var sfxTime = PRE_HOLOGRAM_DELAY_SECONDS;
        if (dollRight.slideLayer != null)
        {
            const float kyuSlideDuration = 0.45f;
            introSeq.Insert(0f, dollRight.slideLayer
                .DOAnchorPos(dollRight.GetPositionByType(DollPositionType.OUTER), kyuSlideDuration, false)
                .SetEase(Ease.OutCubic));
            sfxTime += kyuSlideDuration;
        }

        introSeq.InsertCallback(sfxTime, () =>
        {
            if (Plugin.HologramOpenSfxClip != null)
            {
                Game.Manager.Audio.Play(AudioCategory.SOUND, Plugin.HologramOpenSfxClip, dollLeft.pauseDefinition, 1f);
            }
        });

        if (holo != null)
        {
            holo.AddFlickerInTweens(introSeq, sfxTime);
        }

        introSeq.OnComplete(Next);
        introSeq.Play();
    }

    private static void EnsureKyuLoadedWithStyle(UiDoll dollRight, GirlDefinition kyuDef)
    {
        if (dollRight == null || kyuDef == null) return;

        var pfg = Game.Persistence?.playerFile?.GetPlayerFileGirl(kyuDef);
        var exprIdx = kyuDef.expressions != null && kyuDef.expressions.Count > 0
            ? Mathf.Clamp(kyuDef.defaultExpressionIndex, 0, kyuDef.expressions.Count - 1)
            : -1;

        var outfitIdx = ResolveValidHubStyleIndex(
            kyuDef.outfits,
            pfg != null ? pfg.outfitIndex : -1,
            kyuDef.defaultOutfitIndex,
            o => o != null && !(o.GetExpansion()?.IsNSFW ?? false));

        var preferredHair = outfitIdx >= 0 && outfitIdx < kyuDef.outfits.Count
            ? kyuDef.outfits[outfitIdx]?.pairHairstyleIndex ?? -1
            : -1;
        var hairIdx = ResolveValidHubStyleIndex(
            kyuDef.hairstyles,
            pfg != null && pfg.hairstyleIndex >= 0 ? pfg.hairstyleIndex : preferredHair,
            kyuDef.defaultHairstyleIndex,
            h => h != null && !(h.GetExpansion()?.IsNSFW ?? false));

        var missingOutfit = dollRight.partOutfit?.image?.sprite == null;
        var missingHair = dollRight.partFronthair?.image?.sprite == null && dollRight.partBackhair?.image?.sprite == null;

        if (dollRight.girlDefinition != kyuDef || missingOutfit || missingHair)
        {
            dollRight.LoadGirl(kyuDef, exprIdx, hairIdx, outfitIdx, null);
            if (hairIdx >= 0 && dollRight.partFronthair?.image?.sprite == null && dollRight.partBackhair?.image?.sprite == null)
            {
                dollRight.ChangeHairstyle(hairIdx);
            }
            if (outfitIdx >= 0 && dollRight.partOutfit?.image?.sprite == null)
            {
                dollRight.ChangeOutfit(outfitIdx);
            }
        }
    }

    private static int ResolveValidHubStyleIndex<T>(List<T> list, int preferredIdx, int defaultIdx, Func<T, bool> isValid)
    {
        if (list == null || list.Count == 0) return -1;
        if (preferredIdx >= 0 && preferredIdx < list.Count && isValid(list[preferredIdx])) return preferredIdx;
        if (defaultIdx >= 0 && defaultIdx < list.Count && isValid(list[defaultIdx])) return defaultIdx;
        for (var i = 0; i < list.Count; i++)
        {
            if (isValid(list[i])) return i;
        }
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] != null) return i;
        }
        return -1;
    }

    private static void FinishIntro(Action onComplete)
    {
        var playerFile = Game.Persistence?.playerFile;
        var celesteDef = ModInterface.GameData?.GetGirl(ExternalIds.Celeste);
        if (playerFile != null && celesteDef != null)
        {
            var celesteFile = playerFile.GetPlayerFileGirl(celesteDef);
            if (celesteFile != null)
            {
                celesteFile.playerMet = true;
            }

            if (ExternalIds.SingleDateSourceId >= 0)
            {
                var celesteSinglePair = ModInterface.GameData?.GetGirlPair(ExternalIds.Celeste);
                if (celesteSinglePair == null
                    || celesteSinglePair.girlDefinitionOne?.ModId() != SingleCoreIds.Girls.EmptySlot
                    || celesteSinglePair.girlDefinitionTwo != celesteDef)
                {
                    var allPairs = Game.Data?.GirlPairs?.GetAll();
                    if (allPairs != null)
                    {
                        for (var i = 0; i < allPairs.Count; i++)
                        {
                            var p = allPairs[i];
                            if (p != null
                                && p.girlDefinitionTwo == celesteDef
                                && p.girlDefinitionOne?.ModId() == SingleCoreIds.Girls.EmptySlot)
                            {
                                celesteSinglePair = p;
                                break;
                            }
                        }
                    }
                }

                if (celesteSinglePair != null)
                {
                    var pairFile = playerFile.GetPlayerFileGirlPair(celesteSinglePair);
                    if (pairFile != null && pairFile.relationshipType == GirlPairRelationshipType.UNKNOWN)
                    {
                        pairFile.relationshipType = GirlPairRelationshipType.COMPATIBLE;
                    }
                    if (!playerFile.metGirlPairs.Contains(celesteSinglePair))
                    {
                        playerFile.metGirlPairs.Add(celesteSinglePair);
                    }
                }
            }

            playerFile.KeyValueChanged();
        }

        RogueSaveManager.CurrentProfile.IntroCutsceneSeen = true;
        Game.Persistence?.SaveGame();

        var dollRight = Game.Session?.gameCanvas?.dollRight;
        dollRight?.notificationBox?.Show("The Holodeck is now accessible from the Hub!", 4.5f, false);

        onComplete?.Invoke();
    }

    private static void SayLines(UiDoll doll, string[] lines, Action onDone)
    {
        if (lines == null || lines.Length == 0)
        {
            onDone?.Invoke();
            return;
        }

        var idx = 0;
        void Advance()
        {
            if (idx >= lines.Length)
            {
                onDone?.Invoke();
                return;
            }

            var line = lines[idx++];
            Say(doll, line, Advance);
        }

        Advance();
    }

    private static void Say(UiDoll doll, string line, Action onRead)
    {
        void Handler(UiDoll d)
        {
            doll.DialogBoxHiddenEvent -= Handler;
            onRead?.Invoke();
        }

        doll.DialogBoxHiddenEvent += Handler;
        doll.ReadDialogLine(new DialogLine { dialogText = line, yuri = false }, DialogLineFormat.ACTIVE, -1);
    }

    private static void ShowChoices(string[] options, Action<int> onChosen)
    {
        if (Game.Session?.Dialog == null)
        {
            onChosen?.Invoke(0);
            return;
        }

        var list = new List<DialogOptionInfo>(options.Length);
        for (var i = 0; i < options.Length; i++)
        {
            list.Add(new DialogOptionInfo(options[i], i));
        }

        void SelectedHandler()
        {
            Game.Session.Dialog.DialogOptionSelectedEvent -= SelectedHandler;
            var idx = Game.Session.Dialog.selectedDialogOptionIndex;
            onChosen?.Invoke(idx >= 0 && idx < options.Length ? idx : 0);
        }

        Game.Session.Dialog.DialogOptionSelectedEvent += SelectedHandler;
        Game.Session.Dialog.ShowDialogOptions(list, true, true);
    }
}
