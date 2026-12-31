using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.Utility;
using RogueDate.Data;
using RogueDate.Modding;
using RogueDate.States;
using UnityEngine;

namespace RogueDate.Content.Tokens;

/// <summary>
/// Neutral affection resource unlocked by the Prism Heart relic:
/// never counts as any girl's favorite or least favorite, and grants bonus Affection.
/// </summary>
public sealed class NeutralAffectionPuzzleResource : BasePuzzleResource
{
    private const int BASE_POWER_TOKEN_MULT = 3;

    public override RelativeId Id => Ids.PuzzleResources.NeutralAffection;

    public NeutralAffectionPuzzleResource() : base("Prism Affection", string.Empty)
    {
    }

    public override bool IsMostFav(PuzzleStatusGirl statusGirl) => false;
    public override bool IsLeastFav(PuzzleStatusGirl statusGirl) => false;

    public override bool AddResourceValue(int value, ExpandedPuzzleStatus puzzleStatus, PuzzleStatusGirl puzzleStatusGirl)
    {
        if (value == 0) return false;
        puzzleStatus._affection = Mathf.Clamp(puzzleStatus._affection + value, 0, puzzleStatus._affectionGoal);
        return true;
    }

    public override int GetResourceValue(ExpandedPuzzleStatus puzzleStatus, PuzzleStatusGirl puzzleStatusGirl, bool maxVal = false)
        => maxVal ? puzzleStatus.Core.affectionGoal : puzzleStatus.Core.affection;

    public override EnergyDefinition GetEnergyDefinition(PuzzleStatusGirl statusGirl)
    {
        var tokenDef = ModInterface.GameData?.GetToken(Ids.Tokens.NeutralPrism);
        return tokenDef?.energyDefinition
            ?? ModInterface.GameData?.GetToken(TokenId.AffectionTalent)?.energyDefinition;
    }

    public override int CalculateMatchReward(
        ExpandedUiPuzzleGrid uiPuzzleGrid,
        ExpandedAilmentManager ailmentManager,
        ExpandedPuzzleSet puzzleSet,
        PlayerFile playerFile,
        PuzzleMatch match,
        MatchModifier matchModifier,
        PuzzleStatusGirl statusGirl,
        List<UiPuzzleSlot> orderedMatchSlots)
    {
        NotifyPreMatch(uiPuzzleGrid, ailmentManager, puzzleSet, match, matchModifier, statusGirl, orderedMatchSlots);

        var rewardAmount = orderedMatchSlots.Count;
        if (!match.flatMatch)
        {
            rewardAmount *= Mathf.Max(rewardAmount - 2, 1);
        }

        // Always neutral (2x) with Prism Heart's bonus (+35%).
        rewardAmount = Mathf.RoundToInt(rewardAmount * 2f * RogueBalanceConfig.PRISM_AFFECTION_MULT);

        var multPerPowerToken = Mathf.Max(
            BASE_POWER_TOKEN_MULT + Game.Session.Puzzle.GetPuzzleOffset(PuzzleOffsetId.PowerTokenMult),
            0);
        var powerMult = multPerPowerToken * orderedMatchSlots.Count(x => x.token.upgraded);
        if (powerMult > 0)
        {
            rewardAmount *= powerMult;
        }

        if (playerFile != null && statusGirl != null)
        {
            rewardAmount += Mathf.RoundToInt(rewardAmount * (playerFile.passionMultiplier * (statusGirl.passion * 0.01f)));
        }

        return rewardAmount;
    }

    public override void HandleReplaceDefinition(
        int absoluteRewardAmount,
        PuzzleMatch match,
        MatchModifier matchModifier,
        IPuzzleReward puzzleReward,
        List<UiPuzzleSlot> sortedSlots)
    {
        if (sortedSlots.Count > 2 && absoluteRewardAmount > 0 && Game.Persistence?.playerFile != null)
        {
            var powerTokenChance = Game.Session.Puzzle.GetPuzzleOffset(PuzzleOffsetId.PowerTokenChance);
            var powerTokenOdds = Mathf.Clamp(sortedSlots.Count switch
            {
                0 or 1 or 2 or 3 => 0f + 0.1f * Game.Persistence.playerFile.styleFactor + powerTokenChance * 0.025f,
                4 => 0.2f + 0.6f * Game.Persistence.playerFile.styleFactor + powerTokenChance * 0.15f,
                5 => 0.8f + 0.2f * Game.Persistence.playerFile.styleFactor + powerTokenChance * 0.05f,
                _ => 1f,
            }, 0f, 1f);

            if (Random.Range(0f, 1f) <= powerTokenOdds)
            {
                puzzleReward.ReplaceDefinition = match.tokenDefinition;
                puzzleReward.ReplaceUpgraded = true;
            }
        }

        base.HandleReplaceDefinition(absoluteRewardAmount, match, matchModifier, puzzleReward, sortedSlots);
    }
}

/// <summary>
/// Restricts Neutral Prism tokens to active Rogue Date runs where an active relic or modifier allows them.
/// </summary>
public sealed class NeutralAffectionTokenHandler : BaseTokenHandler
{
    public override bool CanSpawn(PuzzleStatus puzzleStatus)
    {
        if (ModInterface.GameState?.CurrentState is not GameStatePuzzle
            || PuzzleStateRogueBase.ActiveInstance == null)
        {
            return false;
        }

        var run = RogueSaveManager.CurrentProfile?.ActiveRun;
        if (run == null) return false;

        var args = new RogueTokenSpawnArgs(run, Ids.Tokens.NeutralPrism, puzzleStatus, allowed: false);
        RogueModInterface.Events.NotifyQueryTokenCanSpawn(args);
        return args.Allowed;
    }
}

internal static class NeutralAffectionTokenRegistry
{
    private static Sprite _fallbackSprite;
    private static Sprite _fallbackOverSprite;
    private static Sprite _fallbackPowerSprite;
    private static Sprite _fallbackPowerOverSprite;

    public static void Register()
    {
        ModInterface.DataMod.AddData(Ids.PuzzleResources.NeutralAffection, new NeutralAffectionPuzzleResource());
        ModInterface.DataMod.AddData(Ids.TokenHandlers.NeutralAffection, new NeutralAffectionTokenHandler());

        var bundleSprite = UI.RogueUiSprites.FindSprite("token_neutral_prism");
        var bundleOver = UI.RogueUiSprites.FindSprite("token_neutral_prism_over");

        ModInterface.DataMod.AddDataMod(new TokenDataMod(Ids.Tokens.NeutralPrism, InsertStyle.replace)
        {
            TokenName = "Prism",
            PuzzleResourceID = Ids.PuzzleResources.NeutralAffection,
            TokenHandlerId = Ids.TokenHandlers.NeutralAffection,
            Weight = 14,
            BonusWeight = 14,
            Negative = false,
            AltBonusSprite = false,
            TokenSpriteInfo = bundleSprite != null ? new SpriteInfoSprite(bundleSprite) : null,
            OverSpriteInfo = bundleOver != null ? new SpriteInfoSprite(bundleOver) : null
        });
    }

    public static void PostDataInit()
    {
        var prism = ModInterface.GameData?.GetToken(Ids.Tokens.NeutralPrism);
        if (prism == null) return;

        var talent = ModInterface.GameData.GetToken(TokenId.AffectionTalent);
        if (talent != null)
        {
            if (prism.weight <= 0) prism.weight = talent.weight;
            if (prism.bonusWeight <= 0) prism.bonusWeight = talent.bonusWeight;
            if (prism.difficultyWeightOffset == null || prism.difficultyWeightOffset.Length == 0)
            {
                prism.difficultyWeightOffset = talent.difficultyWeightOffset != null
                    ? (int[])talent.difficultyWeightOffset.Clone()
                    : null;
            }
            if (prism.sfxMatch == null) prism.sfxMatch = talent.sfxMatch;
            if (prism.energyDefinition == null) prism.energyDefinition = talent.energyDefinition;
        }

        EnsureFallbackSprites();
        if (prism.tokenSprite == null) prism.tokenSprite = _fallbackSprite;
        if (prism.overSprite == null) prism.overSprite = _fallbackOverSprite;
        if (prism.altTokenSprite == null) prism.altTokenSprite = _fallbackPowerSprite;
        if (prism.altOverSprite == null) prism.altOverSprite = _fallbackPowerOverSprite;
    }

    private static void EnsureFallbackSprites()
    {
        if (_fallbackSprite != null) return;

        _fallbackSprite = BuildPrismSprite("RogueDate_PrismToken", hoverGlow: false, powerRim: false);
        _fallbackOverSprite = BuildPrismSprite("RogueDate_PrismTokenOver", hoverGlow: true, powerRim: false);
        _fallbackPowerSprite = BuildPrismSprite("RogueDate_PrismTokenPower", hoverGlow: false, powerRim: true);
        _fallbackPowerOverSprite = BuildPrismSprite("RogueDate_PrismTokenPowerOver", hoverGlow: true, powerRim: true);
    }

    private static Sprite BuildPrismSprite(string name, bool hoverGlow, bool powerRim)
    {
        const int size = 76;
        var tex = new Texture2D(size, size, TextureFormat.ARGB32, false)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        var pixels = new Color32[size * size];
        var half = size * 0.5f;
        var radius = 28f;

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dx = (x + 0.5f - half) / radius;
                var dy = (y + 0.5f - half) / radius;
                // Octagonal diamond-crystal distance
                var manhattan = Mathf.Abs(dx) + Mathf.Abs(dy);
                var cheb = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 1.38f;
                var dist = Mathf.Max(manhattan, cheb);

                var alpha = Mathf.Clamp01((1.05f - dist) * 14f);
                if (alpha <= 0.001f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                // Faceted iridescent crystal shading
                var facetTopLeft = Mathf.Clamp01(0.55f + (dy - dx) * 0.35f);
                var r = Mathf.Lerp(0.76f, 0.98f, facetTopLeft);
                var g = Mathf.Lerp(0.84f, 0.99f, facetTopLeft);
                var b = Mathf.Lerp(0.95f, 1.00f, facetTopLeft);

                if (dist > 0.84f)
                {
                    if (powerRim)
                    {
                        r = 1.00f;
                        g = 0.86f;
                        b = 0.32f;
                    }
                    else
                    {
                        r = 0.52f;
                        g = 0.42f;
                        b = 0.82f;
                    }
                }
                else if (hoverGlow)
                {
                    r = Mathf.Min(1f, r + 0.12f);
                    g = Mathf.Min(1f, g + 0.12f);
                    b = Mathf.Min(1f, b + 0.12f);
                }

                // Crisp inner sparkle cross
                var centerDist = Mathf.Sqrt(dx * dx + dy * dy);
                if (centerDist < 0.28f || (Mathf.Abs(dx) < 0.07f && Mathf.Abs(dy) < 0.48f) || (Mathf.Abs(dy) < 0.07f && Mathf.Abs(dx) < 0.48f))
                {
                    r = 1f;
                    g = 1f;
                    b = 1f;
                }

                pixels[y * size + x] = new Color32(
                    (byte)Mathf.RoundToInt(r * 255f),
                    (byte)Mathf.RoundToInt(g * 255f),
                    (byte)Mathf.RoundToInt(b * 255f),
                    (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
