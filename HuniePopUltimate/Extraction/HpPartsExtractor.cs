using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace HuniePopUltimate;

public class HpPartsExtractor
{
    public static readonly List<RelativeId> StyleSequence = new()
    {
        Hp2BaseMod.StyleId.Activity,
        Hp2BaseMod.StyleId.Relaxing,
        Hp2BaseMod.StyleId.Romantic,
        Hp2BaseMod.StyleId.Party,
        Hp2BaseMod.StyleId.Water,
        Hp2BaseMod.StyleId.Sexy,
        Styles.Topless,
        Hp2BaseMod.StyleId.Bonus1,
        Hp2BaseMod.StyleId.Bonus2,
        Hp2BaseMod.StyleId.Bonus3,
        Hp2BaseMod.StyleId.Bonus4,
    };

    // Indexed by HP1's GirlExpressionType
    private static readonly string[] HP1_EXPRESSION_NAMES =
        ["Happy", "Sad", "Angry", "Excited", "Shy", "Confused", "Horny", "Sick"];

    private readonly HpSpriteCache _sprites;
    private int _partCount = 0;
    private int _expressionCount = 0;

    public HpPartsExtractor(HpSpriteCache sprites)
    {
        _sprites = sprites;
    }

    /// <summary>
    /// Returns the next unique <see cref="RelativeId"/> from the shared part
    /// counter. Use this wherever a <see cref="GirlSpecialPartDataMod"/> is
    /// constructed outside of <see cref="TryMakePartDataMod"/> so that all
    /// part IDs remain globally unique across all extracted girls.
    /// </summary>
    public RelativeId NextPartId() => new RelativeId(Plugin.ModId, _partCount++);

    public GirlPartDataMod MergeParts(string cachePath, string assetName, (GirlPartDataMod, SpriteInfoTexture)[] parts)
    {
        if (parts.Length == 0)
        {
            return null;
        }

        if (parts.Length == 1)
        {
            return parts[0].Item1;
        }

        var bottomLeft = new Vector2Int(
            parts[0].Item1.X.Value,
            Mathf.FloorToInt(parts[0].Item1.Y.Value - parts[0].Item2._rect.Value.height));

        var topRight = new Vector2Int(
            Mathf.CeilToInt(bottomLeft.x + parts[0].Item2._rect.Value.width),
            Mathf.CeilToInt(parts[0].Item1.Y.Value));

        foreach (var (part, sprite) in parts.Skip(1))
        {
            bottomLeft.x = Mathf.Min(bottomLeft.x, part.X.Value);
            bottomLeft.y = Mathf.FloorToInt(Mathf.Min(bottomLeft.y, part.Y.Value - sprite._rect.Value.height));
            topRight.x = Mathf.CeilToInt(Mathf.Max(topRight.x, part.X.Value + sprite._rect.Value.width));
            topRight.y = Mathf.CeilToInt(Mathf.Max(topRight.y, part.Y.Value));
        }

        var merged = new GirlPartDataMod(new RelativeId(Plugin.ModId, _partCount++), InsertStyle.replace)
        {
            PartName = assetName
        };

        merged.SpriteInfo = new NamedSpriteInfo(assetName, new TextureInfoCache(cachePath,
            new TextureInfoRender(
                new TextureInfoComposite(topRight - bottomLeft, false,
                    parts.Select(x => (
                        (ITextureInfo)new TextureInfoSprite(x.Item2, false),
                        new Vector2Int(x.Item1.X.Value - 1, Mathf.FloorToInt(x.Item1.Y.Value - x.Item2._rect.Value.height) - 1) - bottomLeft))),
                false,
                [new TextureRsPad(1)])), ownsTexture: true);

        merged.X = bottomLeft.x;
        merged.Y = topRight.y;

        return merged;
    }

    public bool TryMakePartDataMod(
        GirlPartType partType,
        OrderedDictionary girlPieceArt,
        Dictionary<string, OrderedDictionary> spriteLookup,
        TextureInfoRaw spriteTextureInfo,
        string assetName,
        out GirlPartDataMod part,
        out SpriteInfoTexture spriteInfo)
    {
        using (ModInterface.Log.MakeIndent())
        {
            if (girlPieceArt.TryGetValue("x", out int x)
                && girlPieceArt.TryGetValue("y", out int y)
                && girlPieceArt.TryGetValue("spriteName", out string spriteName))
            {
                if (x == 0 && y == 0)
                {
                    part = null;
                    spriteInfo = null;
                    return false;
                }

                if (spriteLookup.TryGetValue(spriteName, out var spriteDef)
                    && _sprites.TryMakeSpriteInfo(spriteDef, spriteTextureInfo, assetName, out spriteInfo))
                {
                    part = new(new RelativeId(Plugin.ModId, _partCount++), InsertStyle.append);
                    part.PartName = assetName;
                    part.X = x - 400;
                    part.Y = -y + 824;
                    part.SpriteInfo = spriteInfo;
                    part.PartType = partType;
                    return true;
                }
                else
                {
                    ModInterface.Log.Message("Failed get sprite");
                }
            }
            else
            {
                ModInterface.Log.Message("Failed to read definition");
            }
        }

        spriteInfo = null;
        part = null;
        return false;
    }

    public bool TryExtractExpression(
        OrderedDictionary piece,
        Dictionary<string, OrderedDictionary> spriteLookup,
        TextureInfoRaw spriteTextureInfo,
        string assetPrefix,
        out GirlExpressionDataMod expression,
        out GirlPartDataMod brows,
        out GirlPartDataMod eyes,
        out GirlPartDataMod mouth,
        out GirlPartDataMod face)
    {
        brows = null;
        eyes = null;
        mouth = null;
        face = null;
        expression = new GirlExpressionDataMod(new RelativeId(Plugin.ModId, _expressionCount++), InsertStyle.append);

        var assetName = $"{assetPrefix}_Expression";
        if (piece.TryGetValue("expressionType", out int expressionType))
        {
            if (expressionType == 3) // excited has eyes closed
            {
                expression.EyesClosed = true;
            }

            assetName = expressionType >= 0 && expressionType < HP1_EXPRESSION_NAMES.Length
                ? $"{assetPrefix}_{HP1_EXPRESSION_NAMES[expressionType]}"
                : $"{assetName}{expressionType}";
        }

        if (!piece.TryGetValue("art", out List<object> artCollection))
        {
            return false;
        }

        var it = artCollection.OfType<OrderedDictionary>().GetEnumerator();
        if (!it.MoveNext()) return false;
        var eyeArt = it.Current;
        if (!it.MoveNext()) return false;
        var browArt = it.Current;
        if (!it.MoveNext()) return false;
        var mouthArt = it.Current;
        if (!it.MoveNext()) return false;
        var faceArt = it.Current;

        if (!TryMakePartDataMod(GirlPartType.EYEBROWS, browArt, spriteLookup, spriteTextureInfo, $"{assetName}_Eyebrows", out brows, out _))
        {
            return false;
        }
        expression.PartEyebrows = brows;

        if (!TryMakePartDataMod(GirlPartType.EYES, eyeArt, spriteLookup, spriteTextureInfo, $"{assetName}_Eyes", out eyes, out _))
        {
            return false;
        }
        expression.PartEyes = eyes;

        if (!TryMakePartDataMod(GirlPartType.MOUTH, mouthArt, spriteLookup, spriteTextureInfo, $"{assetName}_Mouth", out mouth, out _))
        {
            return false;
        }
        expression.PartMouthClosed = mouth;

        if (!TryMakePartDataMod(GirlPartType.BLUSHLIGHT, faceArt, spriteLookup, spriteTextureInfo, $"{assetName}_Face", out face, out _))
        {
            return false;
        }

        return true;
    }
}

