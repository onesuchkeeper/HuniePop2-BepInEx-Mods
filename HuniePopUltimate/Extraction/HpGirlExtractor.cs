using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using AssetStudio;
using AssetStudio.Extractor;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;

namespace HuniePopUltimate;

/// <summary>
/// Builds HuniePop 2 girl data from the girl definitions in the HuniePop 1 (HP1) assets.
/// </summary>
/// <remarks>
/// For each HP1 girl it extracts her metadata (name, favorite traits, dialog, questions
/// and intro cutscene), her body (parts, outfits, hairstyles, expressions and mouth
/// shapes) and her photos. Whatever can't be read from the HP1 data is supplied by the
/// girl's <see cref="IGirlConfigurator"/>.
/// </remarks>
public class HpGirlExtractor
{
    /// <summary>
    /// Position of the photo shown after a bonus round in a girl's HP1 photo list.
    /// It has no censored version, so it is always treated as NSFW.
    /// </summary>
    private const int BonusRoundPhotoIndex = 3;

    /// <summary>
    /// The HP2 affection that matches each HP1 affection (trait) asset. Used to read
    /// which affection a girl likes most and least.
    /// </summary>
    private static readonly Dictionary<UnityAssetPath, RelativeId> AFFECTION_TYPES = new()
    {
        {new UnityAssetPath() { FileId = 0, PathId = 9371 }, PuzzleAffectionId.Talent},
        {new UnityAssetPath() { FileId = 0, PathId = 9370 }, PuzzleAffectionId.Sexuality},
        {new UnityAssetPath() { FileId = 0, PathId = 9368 }, PuzzleAffectionId.Romance},
        {new UnityAssetPath() { FileId = 0, PathId = 9366 }, PuzzleAffectionId.Flirtation},
    };

    private readonly Extractor _extractor;
    private readonly HpPartsExtractor _parts;
    private readonly HpSpriteCache _sprites;
    private readonly HpItemCache _items;
    private readonly HpAudioCache _audio;
    private readonly HpDialogExtractor _dialog;
    private readonly HpCutsceneExtractor _cutscenes;
    private readonly Dictionary<int, IGirlConfigurator> _configs;
    private readonly IBodySubDataMod<GirlPartSubDefinition> _nudeOutfitPart;
    private readonly UnityEngine.AssetBundle _assetBundle;
    private readonly Dictionary<RelativeId, SingleDatePairData> _singleDatePairData;
    private readonly Action<RelativeId, IEnumerable<(RelativeId, float)>> _addGirlDatePhotos;
    private readonly Action<RelativeId, IEnumerable<(RelativeId, RelativeId)>> _addGirlSexPhotos;

    private (SerializedFile, OrderedDictionary) _thumbnailCollection;

    // "HPU_<girl>", for naming the assets of the girl currently being extracted
    private string _assetPrefix;

    public HpGirlExtractor(
        Extractor extractor,
        HpPartsExtractor parts,
        HpSpriteCache sprites,
        HpAudioCache audio,
        HpItemCache items,
        HpDialogExtractor dialog,
        HpCutsceneExtractor cutscenes,
        Dictionary<int, IGirlConfigurator> configs,
        IBodySubDataMod<GirlPartSubDefinition> nudeOutfitPart,
        UnityEngine.AssetBundle assetBundle,
        Dictionary<RelativeId, SingleDatePairData> singleDatePairData,
        Action<RelativeId, IEnumerable<(RelativeId, float)>> addGirlDatePhotos,
        Action<RelativeId, IEnumerable<(RelativeId, RelativeId)>> addGirlSexPhotos,
        (SerializedFile, OrderedDictionary) thumbnailCollection)
    {
        _extractor = extractor;
        _parts = parts;
        _sprites = sprites;
        _audio = audio;
        _items = items;
        _dialog = dialog;
        _cutscenes = cutscenes;
        _configs = configs;
        _nudeOutfitPart = nudeOutfitPart;
        _assetBundle = assetBundle;
        _singleDatePairData = singleDatePairData;
        _addGirlDatePhotos = addGirlDatePhotos;
        _addGirlSexPhotos = addGirlSexPhotos;
        _thumbnailCollection = thumbnailCollection;
    }

    /// <summary>
    /// Extracts a single HP1 girl definition: metadata, body and photos.
    /// </summary>
    /// <remarks>
    /// The girl is skipped if the definition has no id or no configurator is registered
    /// for that id.
    /// </remarks>
    /// <param name="file">The asset file the definition came from.</param>
    /// <param name="girlDef">The HP1 girl definition.</param>
    /// <param name="collectionData">The HP1 sprite collections, by name.</param>
    public void ExtractGirl(SerializedFile file, OrderedDictionary girlDef, Dictionary<string, (SerializedFile, OrderedDictionary)> collectionData)
    {
        if (!girlDef.TryGetValue("id", out int nativeId))
        {
            ModInterface.Log.Error("Hp1 girl lacks id");
            return;
        }

        if (!_configs.TryGetValue(nativeId, out var girlConfig))
        {
            HpDebugLog.GirlWarning($"No configurator registered for girl id {nativeId}");
            return;
        }

        _assetPrefix = $"HPU_{Girls.IdToName(girlConfig.Mod.Id)}";

        ExtractGirlMetadata(nativeId, girlDef, file, girlConfig);
        ExtractGirlBody(nativeId, girlDef, file, collectionData, girlConfig);
        ExtractGirlPhotos(nativeId, girlDef, collectionData, girlConfig);
        HpDebugLog.GirlMessage($"Finished extracting {girlConfig.Mod.GirlName ?? Girls.IdToName(girlConfig.Mod.Id)}");
    }

    /// <summary>
    /// Extracts the girl's name, favorite and least favorite affections, the lines she
    /// says about her favorites, the questions she asks the player, and where and how
    /// she is first met.
    /// </summary>
    private void ExtractGirlMetadata(int nativeId, OrderedDictionary girlDef, SerializedFile file, IGirlConfigurator girlConfig)
    {
        var id = Girls.FromHp1Id(nativeId);

        if (girlDef.TryGetValue("firstName", out string firstName))
        {
            HpDebugLog.GirlMessage($"id:{nativeId}, name:{firstName}");
            girlConfig.Mod.GirlName = firstName;
        }

        if (girlDef.TryGetValue("mostDesiredTrait", out OrderedDictionary mostDesiredTrait)
            && UnityAssetPath.TryExtract(mostDesiredTrait, out var favAffectionPath)
            && AFFECTION_TYPES.TryGetValue(favAffectionPath, out var favAffection))
        {
            girlConfig.Mod.FavoriteAffectionId = favAffection;
        }

        if (girlDef.TryGetValue("leastDesiredTrait", out OrderedDictionary leastDesiredTrait)
            && UnityAssetPath.TryExtract(leastDesiredTrait, out var leastFavAffectionPath)
            && AFFECTION_TYPES.TryGetValue(leastFavAffectionPath, out var leastFavAffection))
        {
            girlConfig.Mod.LeastFavoriteAffectionId = leastFavAffection;
        }

        girlConfig.Mod.FavoriteDialogLines = new();
        using (ModInterface.Log.MakeIndent("talkQueries"))
        {
            ExtractQueries(id, girlConfig, girlDef, file, girlConfig.Mod.FavoriteDialogLines);
        }

        girlConfig.Mod.HerQuestions = new();
        using (ModInterface.Log.MakeIndent("HerQuestions"))
        {
            ExtractQuestions(id, girlDef, file, girlConfig.Mod.HerQuestions);
        }

        using (ModInterface.Log.MakeIndent("Intro Scene"))
        {
            // The meeting location and cutscene are kept so the girl's single date pair can use them
            var pair = _singleDatePairData.GetOrNew(id);

            using (ModInterface.Log.MakeIndent("intro loc"))
            {
                if (girlDef.TryGetValue("introLocation", out OrderedDictionary introLocation)
                    && UnityAssetPath.TryExtract(introLocation, out var introLocationPath))
                {
                    pair.MeetingLocation = LocationIds.FromUnityPath(introLocationPath);
                }
            }

            _cutscenes.ExtractIntroCutscene(id, girlDef, file, pair);
        }
    }

    /// <summary>
    /// Builds the girl's HP1 body and adds it to her mod, then lets her configurator
    /// finish it.
    /// </summary>
    /// <remarks>
    /// If the girl's sprite collection can't be found, the body is left empty and
    /// <see cref="IGirlConfigurator.ConfigureGirl"/> is not called.
    /// </remarks>
    private void ExtractGirlBody(int nativeId, OrderedDictionary girlDef, SerializedFile file, Dictionary<string, (SerializedFile, OrderedDictionary)> collectionData, IGirlConfigurator girlConfig)
    {
        using (ModInterface.Log.MakeIndent("body"))
        {
            var body = new GirlBodyDataMod(new RelativeId(Plugin.ModId, 0), InsertStyle.append)
            {
                // HP1 bodies are smaller than HP2 bodies, so they are scaled up to match
                Scale = 1.32f,
                bodyName = "HuniePop",
            };

            girlConfig.Mod.bodies ??= new();
            girlConfig.Mod.bodies.Add(body);

            if (!girlDef.TryGetValue("spriteCollectionName", out string spriteCollectionName)
                || !collectionData.TryGetValue(spriteCollectionName, out var spriteCollection)
                || !_sprites.TryGetSpriteLookup(spriteCollection, out var spriteLookup, out var spriteTextureInfo))
            {
                return;
            }

            ExtractBodyParts(girlDef, body, spriteLookup, spriteTextureInfo);
            ExtractOutfits(girlDef, body, spriteLookup, spriteTextureInfo);
            ExtractHairstyles(girlDef, body, spriteLookup, spriteTextureInfo);
            ExtractMiscPieces(girlDef, body, spriteLookup, spriteTextureInfo);
            ExtractUnderwearAndNude(girlDef, nativeId, body, spriteLookup, spriteTextureInfo, girlConfig);

            // The first extracted outfit and hairstyle are the defaults. UPSET is built in ExtractMiscPieces.
            body.DefaultOutfitId = body.outfits.First().Id;
            body.DefaultHairstyleId = body.hairstyles.First().Id;
            body.DefaultExpressionId = new RelativeId(-1, (int)GirlExpressionType.NEUTRAL);
            body.FailureExpressionId = new RelativeId(-1, (int)GirlExpressionType.UPSET);

            girlConfig.Mod.VoiceVolume = 1f;
            girlConfig.Mod.SexVoiceVolume = 1f;

            girlConfig.ConfigureGirl(body, _assetBundle, _sprites, _audio, _items);
        }
    }

    /// <summary>
    /// Extracts the body sprite and the head piece.
    /// </summary>
    private void ExtractBodyParts(OrderedDictionary girlDef, GirlBodyDataMod body, Dictionary<string, OrderedDictionary> spriteLookup, TextureInfoRaw spriteTextureInfo)
    {
        if (girlDef.TryGetValue("bodyPiece", out OrderedDictionary bodyPiece)
            && _parts.TryMakePartDataMod(GirlPartType.BODY, bodyPiece, spriteLookup, spriteTextureInfo, $"{_assetPrefix}_Body", out var bodyPartMod, out _))
        {
            body.PartBody = bodyPartMod;
        }

        // Some HP1 models use a head piece so their outfit or hair layers correctly. On
        // the rest it is an empty placeholder. It's added as a special part sorted with the outfit.
        if (girlDef.TryGetValue("headPiece", out OrderedDictionary headPiece)
            && _parts.TryMakePartDataMod(GirlPartType.OUTFIT, headPiece, spriteLookup, spriteTextureInfo, $"{_assetPrefix}_HeadPiece", out var headPartMod, out var headSprite)
            && !(headSprite._rect.Value.width == 64 && headSprite._rect.Value.height == 64)) // skip empty 64x64 placeholders
        {
            body.specialParts ??= new();
            body.specialParts.Add(new GirlSpecialPartDataMod(_parts.NextPartId(), InsertStyle.append)
            {
                Part = headPartMod,
                SortingPartType = GirlPartType.OUTFIT,
                AnimType = DollPartSpecialAnimType.NONE,
                IsToggleable = false
            });
        }
    }

    /// <summary>
    /// Extracts the girl's HP1 outfits.
    /// </summary>
    /// <remarks>
    /// Each outfit refers to a piece in the girl's piece list by index, and the first
    /// art entry of that piece is the outfit sprite. Outfits are given HP2 style ids in
    /// the order of <see cref="HpPartsExtractor.StyleSequence"/>, so the first HP1 outfit
    /// becomes Activity, the second Relaxing, and so on.
    /// </remarks>
    private void ExtractOutfits(OrderedDictionary girlDef, GirlBodyDataMod body, Dictionary<string, OrderedDictionary> spriteLookup, TextureInfoRaw spriteTextureInfo)
    {
        body.outfits ??= new();

        if (!girlDef.TryGetValue("pieces", out List<object> pieces)
            || !girlDef.TryGetValue("outfits", out List<object> outfits))
        {
            return;
        }

        var piecesLookup = pieces.OfType<OrderedDictionary>().ToArray();
        var outfitSequence = HpPartsExtractor.StyleSequence.GetEnumerator();

        foreach (var outfit in outfits.OfType<OrderedDictionary>())
        {
            if (outfit.TryGetValue("styleName", out string outfitName)
                && outfit.TryGetValue("artIndex", out int artIndex)
                && piecesLookup.Length > artIndex
                && piecesLookup[artIndex].TryGetValue("art", out List<object> art)
                && art.Count > 0
                && art[0] is OrderedDictionary outfitPartDef
                && _parts.TryMakePartDataMod(GirlPartType.OUTFIT, outfitPartDef, spriteLookup, spriteTextureInfo, $"{_assetPrefix}_Outfit_{outfitName}", out var outfitPart, out _))
            {
                outfitSequence.MoveNext();
                body.outfits.Add(new OutfitDataMod(outfitSequence.Current, InsertStyle.append)
                {
                    Name = outfitName,
                    OutfitPart = outfitPart,
                    IsNSFW = false,
                    IsCodeUnlocked = false,
                    IsPurchased = false,
                    HideNipples = true,
                    HideSpecial = false,
                    TightlyPaired = false,
                });
            }
        }
    }

    /// <summary>
    /// Extracts the girl's HP1 hairstyles.
    /// </summary>
    /// <remarks>
    /// Like outfits, each hairstyle refers to a piece by index and takes its HP2 style id
    /// from <see cref="HpPartsExtractor.StyleSequence"/> by position. The first art entry
    /// is the front hair and the second is the back hair. A hairstyle without both
    /// entries is skipped.
    /// </remarks>
    private void ExtractHairstyles(OrderedDictionary girlDef, GirlBodyDataMod body, Dictionary<string, OrderedDictionary> spriteLookup, TextureInfoRaw spriteTextureInfo)
    {
        body.hairstyles ??= new();

        if (!girlDef.TryGetValue("pieces", out List<object> pieces)
            || !girlDef.TryGetValue("hairstyles", out List<object> hairstyles))
        {
            return;
        }

        var piecesLookup = pieces.OfType<OrderedDictionary>().ToArray();
        var hairstyleSequence = HpPartsExtractor.StyleSequence.GetEnumerator();

        foreach (var hairstyle in hairstyles.OfType<OrderedDictionary>())
        {
            if (hairstyle.TryGetValue("styleName", out string hairName)
                && hairstyle.TryGetValue("artIndex", out int artIndex)
                && piecesLookup.Length > artIndex
                && piecesLookup[artIndex].TryGetValue("art", out List<object> art)
                && art.Count > 1
                && art[0] is OrderedDictionary frontPartDef
                && _parts.TryMakePartDataMod(GirlPartType.FRONTHAIR, frontPartDef, spriteLookup, spriteTextureInfo, $"{_assetPrefix}_FrontHair_{hairName}", out var frontPart, out _))
            {
                hairstyleSequence.MoveNext();
                var hairstyleMod = new HairstyleDataMod(hairstyleSequence.Current, InsertStyle.append)
                {
                    Name = hairName,
                    FrontHairPart = frontPart,
                    IsNSFW = false,
                    IsCodeUnlocked = false,
                    IsPurchased = false,
                    TightlyPaired = false,
                };

                if (art[1] is OrderedDictionary backPartDef
                    && _parts.TryMakePartDataMod(GirlPartType.BACKHAIR, backPartDef, spriteLookup, spriteTextureInfo, $"{_assetPrefix}_BackHair_{hairName}", out var backPart, out _))
                {
                    hairstyleMod.BackHairPart = backPart;
                }

                body.hairstyles.Add(hairstyleMod);
            }
        }
    }

    /// <summary>
    /// Extracts the remaining HP1 pieces: expressions, mouth shapes (phonemes), extras
    /// such as glasses, and the blink.
    /// </summary>
    /// <remarks>
    /// Each HP1 expression becomes the closest HP2 expression. HP2 expressions with no
    /// good HP1 candidate are built from the parts of others once all eight HP1
    /// expressions have been found.
    /// </remarks>
    private void ExtractMiscPieces(OrderedDictionary girlDef, GirlBodyDataMod body, Dictionary<string, OrderedDictionary> spriteLookup, TextureInfoRaw spriteTextureInfo)
    {
        if (!girlDef.TryGetValue("pieces", out List<object> pieces))
        {
            return;
        }

        GirlExpressionDataMod happy = null;
        GirlExpressionDataMod sad = null;
        GirlExpressionDataMod angry = null;
        GirlExpressionDataMod excited = null;
        GirlExpressionDataMod shy = null;
        GirlExpressionDataMod confused = null;
        GirlExpressionDataMod horny = null;
        GirlExpressionDataMod sick = null;
        GirlPartDataMod mouthOpen = new();
        HairstyleDataMod kyuDisguise = null;

        body.expressions ??= new();

        foreach (var piece in pieces.OfType<OrderedDictionary>())
        {
            if (!piece.TryGetValue("type", out int typeId))
            {
                continue;
            }

            switch (typeId)
            {
                case 0: // expression
                {
                    if (!_parts.TryExtractExpression(piece, spriteLookup, spriteTextureInfo, _assetPrefix,
                            out var expression, out _, out _, out var mouth, out var face)
                        || !piece.TryGetValue("expressionType", out int expressionType))
                    {
                        break;
                    }

                    var addExpression = true;

                    // Each HP1 expression is mapped to the closest HP2 expression
                    switch (expressionType)
                    {
                        // From Hp1
                        // public enum GirlExpressionType
                        // {
                        //     HAPPY,    // 0
                        //     SAD,      // 1
                        //     ANGRY,    // 2
                        //     EXCITED,  // 3
                        //     SHY,      // 4
                        //     CONFUSED, // 5
                        //     HORNY,    // 6
                        //     SICK      // 7
                        // }

                        case 0:
                            happy = expression;
                            expression.ExpressionType = GirlExpressionType.NEUTRAL;
                            expression.Id = new RelativeId(-1, (int)GirlExpressionType.NEUTRAL);
                            body.PartMouthNeutral = mouth;
                            break;
                        case 1:
                            sad = expression;
                            expression.ExpressionType = GirlExpressionType.DISAPPOINTED;
                            expression.Id = new RelativeId(-1, (int)GirlExpressionType.DISAPPOINTED);
                            break;
                        case 2:
                            angry = expression;
                            expression.ExpressionType = GirlExpressionType.ANNOYED;
                            expression.Id = new RelativeId(-1, (int)GirlExpressionType.ANNOYED);
                            break;
                        case 3:
                            excited = expression;
                            expression.ExpressionType = GirlExpressionType.EXCITED;
                            expression.Id = new RelativeId(-1, (int)GirlExpressionType.EXCITED);
                            break;
                        case 4:
                            shy = expression;
                            expression.ExpressionType = GirlExpressionType.SHY;
                            expression.Id = new RelativeId(-1, (int)GirlExpressionType.SHY);
                            // The face overlay becomes the light blush
                            face.PartType = GirlPartType.BLUSHLIGHT;
                            body.PartBlushLight = face;
                            break;
                        case 5:
                            confused = expression;
                            expression.ExpressionType = GirlExpressionType.CONFUSED;
                            expression.Id = new RelativeId(-1, (int)GirlExpressionType.CONFUSED);
                            break;
                        case 6:
                            horny = expression;
                            expression.ExpressionType = GirlExpressionType.HORNY;
                            expression.Id = new RelativeId(-1, (int)GirlExpressionType.HORNY);
                            // The face overlay becomes the heavy blush
                            face.PartType = GirlPartType.BLUSHHEAVY;
                            body.PartBlushHeavy = face;
                            break;
                        case 7:
                            // HP2 has no equivalent. The parts are used to build EXHAUSTED instead
                            sick = expression;
                            addExpression = false;
                            break;
                    }

                    // HP1 has no glow eye parts, so the eyes are used for the glow
                    expression.PartEyesGlow = expression.PartEyes;

                    if (addExpression) body.expressions.Add(expression);
                    break;
                }
                case 1:
                case 2:
                case 3: // footwear, which HP2 doesn't have
                    break;
                case 4: // phoneme
                {
                    // HP1 names each mouth shape by the letters that use it. HP1 has no teeth
                    // layer, so each shape is used for both the phoneme and its teeth slot.
                    if (piece.TryGetValue("name", out string phomeneName)
                        && piece.TryGetValue("art", out List<object> phonemeArt)
                        && _parts.TryMakePartDataMod(GirlPartType.PHONEMES, phonemeArt.OfType<OrderedDictionary>().First(), spriteLookup, spriteTextureInfo, $"{_assetPrefix}_Mouth_{phomeneName.Replace(",", "")}", out var phonemePart, out _))
                    {
                        switch (phomeneName)
                        {
                            case "a,e,i,l":
                                body.Phonemes_aeil = phonemePart;
                                body.PhonemesTeeth_aeil = phonemePart;
                                // HP1 has no open mouths of its own, so this shape stands in for every expression
                                mouthOpen = phonemePart;
                                break;
                            case "b,m,p":
                                body.Phonemes_neutral = phonemePart;
                                body.PhonemesTeeth_neutral = phonemePart;
                                break;
                            case "o,q,u,w":
                                body.Phonemes_oquw = phonemePart;
                                body.PhonemesTeeth_oquw = phonemePart;
                                break;
                            case "f,v":
                                body.Phonemes_fv = phonemePart;
                                body.PhonemesTeeth_fv = phonemePart;
                                break;
                            case "c,d,g,h,j,k,n,r,s,t,x,y,z":
                                body.Phonemes_other = phonemePart;
                                body.PhonemesTeeth_other = phonemePart;
                                break;
                        }
                    }
                    break;
                }
                case 5: // extra / accessories
                {
                    if (!piece.TryGetValue("name", out string extraName)
                        || !piece.TryGetValue("limitToOutfits", out string limitToOutfits)
                        || !piece.TryGetValue("art", out List<object> art))
                    {
                        break;
                    }

                    // Note: limitToOutfits is currently informational only (logged rather than restricting outfits).
                    if (!string.IsNullOrWhiteSpace(limitToOutfits))
                    {
                        ModInterface.Log.Warning($"{extraName} {limitToOutfits}");
                    }

                    body.specialParts ??= new();

                    // Each extra is sorted with the layer that gives it the right draw order
                    switch (extraName.ToLower())
                    {
                        case "glasses":
                        {
                            if (_parts.TryMakePartDataMod(GirlPartType.EYEBROWS, art.OfType<OrderedDictionary>().First(x => x != null), spriteLookup, spriteTextureInfo, $"{_assetPrefix}_{extraName}", out var glassesPart, out _))
                            {
                                body.specialParts.Add(new GirlSpecialPartDataMod(_parts.NextPartId(), InsertStyle.append)
                                {
                                    AnimType = DollPartSpecialAnimType.NONE,
                                    SortingPartType = GirlPartType.EYEBROWS,
                                    Part = glassesPart
                                });
                            }
                            break;
                        }
                        case "earrings":
                        {
                            if (_parts.TryMakePartDataMod(GirlPartType.EYES, art.OfType<OrderedDictionary>().First(), spriteLookup, spriteTextureInfo, $"{_assetPrefix}_{extraName}", out var earringsPart, out _))
                            {
                                body.specialParts.Add(new GirlSpecialPartDataMod(_parts.NextPartId(), InsertStyle.append)
                                {
                                    AnimType = DollPartSpecialAnimType.NONE,
                                    SortingPartType = GirlPartType.EYES,
                                    Part = earringsPart
                                });
                            }
                            break;
                        }
                        case "hairclip":
                        {
                            if (_parts.TryMakePartDataMod(GirlPartType.EYEBROWS, art.OfType<OrderedDictionary>().First(), spriteLookup, spriteTextureInfo, $"{_assetPrefix}_{extraName}", out var hairclipPart, out _))
                            {
                                body.specialParts.Add(new GirlSpecialPartDataMod(_parts.NextPartId(), InsertStyle.append)
                                {
                                    AnimType = DollPartSpecialAnimType.NONE,
                                    SortingPartType = GirlPartType.EYEBROWS,
                                    Part = hairclipPart
                                });
                            }
                            break;
                        }
                        // Kyu's human disguise is stored as two extras, collected into one hairstyle below
                        case "disguise front hair":
                        {
                            if (_parts.TryMakePartDataMod(GirlPartType.FRONTHAIR, art.OfType<OrderedDictionary>().First(), spriteLookup, spriteTextureInfo, $"{_assetPrefix}_HumanDisguise_FrontHair", out var disguiseFrontHair, out _))
                            {
                                kyuDisguise ??= MakeKyuDisguise();
                                kyuDisguise.FrontHairPart = disguiseFrontHair;
                            }
                            break;
                        }
                        case "disguise back hair":
                        {
                            if (_parts.TryMakePartDataMod(GirlPartType.BACKHAIR, art.OfType<OrderedDictionary>().First(), spriteLookup, spriteTextureInfo, $"{_assetPrefix}_HumanDisguise_BackHair", out var disguiseBackHair, out _))
                            {
                                kyuDisguise ??= MakeKyuDisguise();
                                kyuDisguise.BackHairPart = disguiseBackHair;
                            }
                            break;
                        }
                        case "cowboy hat":
                        {
                            if (_parts.TryMakePartDataMod(GirlPartType.EYEBROWS, art.OfType<OrderedDictionary>().First(), spriteLookup, spriteTextureInfo, $"{_assetPrefix}_{extraName}", out var cowboyHatPart, out _))
                            {
                                body.specialParts.Add(new GirlSpecialPartDataMod(_parts.NextPartId(), InsertStyle.append)
                                {
                                    AnimType = DollPartSpecialAnimType.NONE,
                                    SortingPartType = GirlPartType.EYEBROWS,
                                    Part = cowboyHatPart
                                });
                            }
                            break;
                        }
                    }
                    break;
                }
                default:
                {
                    if (piece.TryGetValue("layer", out int layerId) && piece.TryGetValue("name", out string pieceName))
                    {
                        ModInterface.Log.Message($"unhandled part type {typeId}, layer {layerId}, name {pieceName}");
                    }
                    break;
                }
            }
        }

        // Added after the loop because the front and back hair arrive as separate pieces
        if (kyuDisguise != null)
        {
            kyuDisguise.Name = "Human Disguise";
            body.hairstyles.Add(kyuDisguise);
        }

        // HP1 has no unique open mouths, so every expression gets the shared one. HP2
        // expressions that HP1 lacks are combined from the parts of the ones it has.
        if (happy != null && sad != null && angry != null && excited != null
            && shy != null && confused != null && horny != null && sick != null)
        {
            happy.PartMouthOpen = mouthOpen;
            sad.PartMouthOpen = mouthOpen;
            angry.PartMouthOpen = mouthOpen;
            excited.PartMouthOpen = mouthOpen;
            shy.PartMouthOpen = mouthOpen;
            confused.PartMouthOpen = mouthOpen;
            horny.PartMouthOpen = mouthOpen;
            sick.PartMouthOpen = mouthOpen;

            body.expressions.Add(new GirlExpressionDataMod(new RelativeId(-1, (int)GirlExpressionType.UPSET), InsertStyle.append)
            {
                ExpressionType = GirlExpressionType.UPSET,
                PartEyebrows = angry.PartEyebrows,
                PartEyes = sad.PartEyes,
                PartEyesGlow = sad.PartEyes,
                PartMouthClosed = angry.PartMouthClosed,
                PartMouthOpen = mouthOpen
            });

            body.expressions.Add(new GirlExpressionDataMod(new RelativeId(-1, (int)GirlExpressionType.EXHAUSTED), InsertStyle.append)
            {
                ExpressionType = GirlExpressionType.EXHAUSTED,
                PartEyebrows = sick.PartEyebrows,
                PartEyes = sick.PartEyes,
                PartEyesGlow = sick.PartEyes,
                PartMouthClosed = sick.PartMouthClosed,
                PartMouthOpen = mouthOpen,
                MouthOpen = true
            });

            body.expressions.Add(new GirlExpressionDataMod(new RelativeId(-1, (int)GirlExpressionType.INQUISITIVE), InsertStyle.append)
            {
                ExpressionType = GirlExpressionType.INQUISITIVE,
                PartEyebrows = confused.PartEyebrows,
                PartEyes = happy.PartEyes,
                PartEyesGlow = happy.PartEyes,
                PartMouthClosed = happy.PartMouthClosed,
                PartMouthOpen = mouthOpen
            });

            body.expressions.Add(new GirlExpressionDataMod(new RelativeId(-1, (int)GirlExpressionType.SARCASTIC), InsertStyle.append)
            {
                ExpressionType = GirlExpressionType.SARCASTIC,
                PartEyebrows = confused.PartEyebrows,
                PartEyes = happy.PartEyes,
                PartEyesGlow = happy.PartEyes,
                PartMouthClosed = happy.PartMouthClosed,
                PartMouthOpen = mouthOpen
            });
        }

        if (girlDef.TryGetValue("blinkFullPiece", out OrderedDictionary blinkDef)
            && _parts.TryMakePartDataMod(GirlPartType.BLINK, blinkDef, spriteLookup, spriteTextureInfo, $"{_assetPrefix}_Blink", out var blinkPart, out _))
        {
            body.PartBlink = blinkPart;
        }
    }

    /// <summary>
    /// Adds the outfits HP1 stores separately from the named outfits: underwear, topless
    /// and nude.
    /// </summary>
    /// <remarks>
    /// Underwear merges the bra and panties pieces into one outfit, cached as
    /// <c>{nativeId}_underwear.png</c> in the images folder so it doesn't have to be regenerated. Topless is the panties alone.
    /// They take the HP2 styles that follow the named outfits in
    /// <see cref="HpPartsExtractor.StyleSequence"/>. Nude is only added when a nude
    /// outfit part was supplied.
    /// </remarks>
    private void ExtractUnderwearAndNude(OrderedDictionary girlDef, int nativeId, GirlBodyDataMod body, Dictionary<string, OrderedDictionary> spriteLookup, TextureInfoRaw spriteTextureInfo, IGirlConfigurator config)
    {
        var outfitSequence = HpPartsExtractor.StyleSequence.GetEnumerator();
        int namedOutfitCount = body.outfits?.Count ?? 0;
        for (int i = 0; i < namedOutfitCount; i++)
        {
            outfitSequence.MoveNext();
        }

        if (girlDef.TryGetValue("braPiece", out OrderedDictionary braDef)
            && girlDef.TryGetValue("pantiesPiece", out OrderedDictionary pantiesDef)
            && _parts.TryMakePartDataMod(GirlPartType.OUTFIT, braDef, spriteLookup, spriteTextureInfo, $"{_assetPrefix}_Bra", out var braPartMod, out var braSprite)
            && _parts.TryMakePartDataMod(GirlPartType.OUTFIT, pantiesDef, spriteLookup, spriteTextureInfo, $"{_assetPrefix}_Panties", out var pantiesPartMod, out var pantiesSprite))
        {
            var underwearPart = _parts.MergeParts(
                Path.Combine(Plugin.IMAGES_DIR, $"{nativeId}_underwear.png"),
                $"{_assetPrefix}_{config.UnderwearName}",
                [(braPartMod, braSprite), (pantiesPartMod, pantiesSprite)]);

            ((NamedSpriteInfo)underwearPart.SpriteInfo).GetSprite();

            outfitSequence.MoveNext();
            body.outfits.Add(new OutfitDataMod(outfitSequence.Current, InsertStyle.append)
            {
                Name = config.UnderwearName,
                OutfitPart = underwearPart,
                IsCodeUnlocked = false,
                IsPurchased = false,
                IsNSFW = false,
                HideNipples = true,
            });

            outfitSequence.MoveNext();
            body.outfits.Add(new OutfitDataMod(outfitSequence.Current, InsertStyle.append)
            {
                Name = "Topless",
                OutfitPart = pantiesPartMod,
                IsCodeUnlocked = false,
                IsPurchased = true,
                IsNSFW = true,
                HideNipples = true,
            });
        }

        if (_nudeOutfitPart != null)
        {
            outfitSequence.MoveNext();
            body.outfits.Add(new OutfitDataMod(_nudeOutfitPart.Id, InsertStyle.append)
            {
                Name = "Nude",
                OutfitPart = _nudeOutfitPart,
                IsCodeUnlocked = false,
                IsPurchased = false,
                IsNSFW = true,
                HideNipples = false,
            });
        }
    }

    /// <summary>
    /// Extracts the girl's HP1 photos.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The photo at <c>BonusRoundPhotoIndex</c> is shown after a bonus round. All the
    /// others are date photos, shown as the relationship progresses: each needs another
    /// quarter of the relationship to be reached than the one before.
    /// </para>
    /// <para>
    /// A photo can have several image variants (censored, nude, wet), found using
    /// <see cref="IGirlConfigurator.PhotoIndexes"/>. A photo with a single variant is
    /// stored as uncensored if it is NSFW and as censored otherwise. NSFW photos don't
    /// import a censored variant.
    /// </para>
    /// <para>
    /// HP1 stores each image as tiles. The tiles are stitched together and cached as
    /// <c>{name}.png</c> in the images folder so they don't have to be regenerated.
    /// </para>
    /// </remarks>
    private void ExtractGirlPhotos(int nativeId, OrderedDictionary girlDef, Dictionary<string, (SerializedFile, OrderedDictionary)> collectionData, IGirlConfigurator girlConfig)
    {
        if (!girlDef.TryGetValue("photosSpriteCollectionName", out string photosSpriteCollectionName)
            || !collectionData.TryGetValue(photosSpriteCollectionName, out var photoCollection)
            || !_sprites.TryGetSpriteLookup(photoCollection, out var photoLookup, out var photoTextureInfo)
            || !_sprites.TryGetSpriteLookup(_thumbnailCollection, out var thumbLookup, out var thumbTextureInfo)
            || !girlDef.TryGetValue("photos", out List<object> photos))
        {
            return;
        }

        var (censoredIndex, nudeIndex, wetIndex) = girlConfig.PhotoIndexes;
        var datePhotos = new List<RelativeId>();

        int j = -1;
        foreach (var girlPhoto in photos.OfType<OrderedDictionary>())
        {
            j++;
            var photoMod = new PhotoDataMod(new RelativeId(Plugin.ModId, Photos.Count++), InsertStyle.replace)
            {
                Name = j == BonusRoundPhotoIndex
                    ? $"{_assetPrefix}_BonusPhoto"
                    : $"{_assetPrefix}_DatePhoto{j + 1}"
            };

            if (j == BonusRoundPhotoIndex)
            {
                _addGirlSexPhotos?.Invoke(girlConfig.Mod.Id, [(photoMod.Id, RelativeId.Default)]);
            }
            else
            {
                datePhotos.Add(photoMod.Id);
            }

            if (!girlPhoto.TryGetValue("fullSpriteName", out List<object> fullSpriteName)
                || !girlPhoto.TryGetValue("thumbnailSpriteName", out List<object> thumbnailSpriteName))
            {
                continue;
            }

            // HP1 lists the uncensored thumbnail first and the censored one second
            var thumbnailInfo = new IGameDefinitionInfo<UnityEngine.Sprite>[thumbnailSpriteName.Count];
            int i = 0;
            foreach (var thumbName in thumbnailSpriteName.OfType<string>())
            {
                if (!string.IsNullOrEmpty(thumbName)
                    && thumbLookup.TryGetValue(thumbName, out var thumbDef)
                    && _sprites.TryMakeSpriteInfo(thumbDef, thumbTextureInfo,
                        thumbnailSpriteName.Count == 1
                            ? $"{_assetPrefix}_Photo{j + 1}_Thumbnail"
                            : $"{_assetPrefix}_Photo{j + 1}_Thumbnail_{(i == 0 ? "Uncensored" : "Censored")}",
                        out var thumbInfo))
                {
                    thumbnailInfo[i] = thumbInfo;
                }
                i++;
            }

            var isSinglePhoto = fullSpriteName.Count == 1;
            int nameIndex = -1;

            foreach (var name in fullSpriteName.OfType<string>())
            {
                nameIndex++;
                var isNsfw = j == BonusRoundPhotoIndex || girlConfig.IsTextPhotoIndexNsfw(j);

                if (string.IsNullOrEmpty(name)
                    || !photoLookup.TryGetValue(name, out var photoDef)
                    || (nameIndex == censoredIndex && isNsfw && !isSinglePhoto))
                {
                    continue;
                }

                var variant = isSinglePhoto ? (isNsfw ? "Uncensored" : "Censored")
                    : nameIndex == censoredIndex ? "Censored"
                    : nameIndex == nudeIndex ? "Uncensored"
                    : nameIndex == wetIndex ? "Wet"
                    : $"Variant{nameIndex}";

                if (!_sprites.TryMakeSpriteInfoTiled(Path.Combine(Plugin.IMAGES_DIR, $"{name}.png"), $"{_assetPrefix}_Photo{j + 1}_{variant}", photoDef, photoTextureInfo, out var photoInfo))
                {
                    continue;
                }

                if (isSinglePhoto)
                {
                    if (isNsfw)
                    {
                        photoMod.BigPhotoUncensored = photoInfo;
                        photoMod.ThumbnailUncensored = thumbnailInfo[0];
                    }
                    else
                    {
                        photoMod.BigPhotoCensored = photoInfo;
                        photoMod.ThumbnailCensored = thumbnailInfo[0];
                    }
                }
                else if (nameIndex == censoredIndex)
                {
                    photoMod.BigPhotoCensored = photoInfo;
                    photoMod.ThumbnailCensored = thumbnailInfo[1];
                }
                else if (nameIndex == nudeIndex)
                {
                    photoMod.BigPhotoUncensored = photoInfo;
                    photoMod.ThumbnailUncensored = thumbnailInfo[0];
                }
                else if (nameIndex == wetIndex)
                {
                    photoMod.BigPhotoWet = photoInfo;
                }
            }

            ModInterface.DataMod.AddDataMod(photoMod);
        }

        int datePhotoIndex = 0;
        _addGirlDatePhotos?.Invoke(girlConfig.Mod.Id, datePhotos.Select(x => (x, datePhotoIndex++ / 4f)));
    }

    /// <summary>
    /// Extracts the questions the girl asks the player, with their answers.
    /// </summary>
    /// <remarks>
    /// Each HP1 question is a scene with a line for the question and a step listing the
    /// possible answers. The first answer is taken as the correct one and the rest as
    /// incorrect. A question is only added if it has a dialog line and a correct answer.
    /// </remarks>
    /// <param name="questions">Receives the questions, keyed by an id local to the girl.</param>
    private void ExtractQuestions(RelativeId girlId, OrderedDictionary girlDef, SerializedFile file, Dictionary<RelativeId, IHerQuestionDataInfo> questions)
    {
        if (!girlDef.TryGetValue("talkQuestions", out List<object> talkQuestions))
        {
            return;
        }

        var questionCount = 0;
        foreach (var talkQ in talkQuestions.OfType<OrderedDictionary>())
        {
            var questionId = new RelativeId(Plugin.ModId, questionCount++);
            var question = new HerQuestionInfo() { IncorrectAnswers = new() };
            var questionName = $"HPU_{Girls.IdToName(girlId)}_HerQuestion{questionCount}";

            if (!UnityAssetPath.TryExtract(talkQ, out var talkQPath)
                || !_extractor.TryExtractMonoBehavior(file, talkQPath, out var talkQuery)
                || !talkQuery.TryGetValue("steps", out List<object> steps))
            {
                continue;
            }

            OrderedDictionary dialogStep = null;
            OrderedDictionary answersStep = null;

            foreach (var step in steps.OfType<OrderedDictionary>())
            {
                if (!step.TryGetValue("type", out int type))
                {
                    continue;
                }

                if (type == 0)
                {
                    dialogStep = step;
                }
                else if (type == 1)
                {
                    answersStep = step;
                }
            }

            if (dialogStep == null || answersStep == null)
            {
                ModInterface.Log.Warning("Failed to parse questions steps");
            }

            if (dialogStep != null
                && dialogStep.TryGetValue("sceneLine", out OrderedDictionary sceneLine)
                && sceneLine.TryGetValue("dialogLine", out OrderedDictionary dialogLine)
                && _dialog.TryExtractDialogLine(dialogLine, file, Cutscenes.NextDialogLineId, questionName, out var dialogLineMod))
            {
                question.DialogLine = dialogLineMod;
            }
            else
            {
                ModInterface.Log.Error("Failed to find dialog step");
                continue;
            }

            if (answersStep != null
                && answersStep.TryGetValue("responseOptions", out List<object> responseOptions))
            {
                var answerCount = 0;
                var optionNumber = 0;
                foreach (var option in responseOptions.OfType<OrderedDictionary>())
                {
                    if (TryExtractAnswer(option, file, $"{questionName}_Answer{++optionNumber}", out var answerMod))
                    {
                        if (answerCount++ == 0)
                        {
                            question.CorrectAnswer = answerMod;
                        }
                        else
                        {
                            question.IncorrectAnswers[new RelativeId(Plugin.ModId, answerCount)] = answerMod;
                        }
                    }
                }
            }
            else
            {
                ModInterface.Log.Error("Failed to find answer step");
                continue;
            }

            if (question.CorrectAnswer == null)
            {
                ModInterface.Log.Error("Failed to extract a correct answer");
                continue;
            }

            questions[questionId] = question;
        }
    }

    /// <summary>
    /// Extracts one answer option and the girl's response to it.
    /// </summary>
    /// <remarks>
    /// An answer whose first step is a dialog trigger rather than a line of dialog has no
    /// response line of its own, but is still kept.
    /// </remarks>
    /// <returns>False if the option is malformed.</returns>
    private bool TryExtractAnswer(OrderedDictionary answerDef, SerializedFile file, string clipName, out HerQuestionAnswerInfo answer)
    {
        if (!answerDef.TryGetValue("text", out string text)
            || !answerDef.TryGetValue("secondary", out bool secondary)
            || !answerDef.TryGetValue("secondaryText", out string secondaryText)
            || !answerDef.TryGetValue("steps", out List<object> optionSteps)
            || !optionSteps.Any()
            || optionSteps[0] is not OrderedDictionary step
            || !step.TryGetValue("type", out int type))
        {
            answer = null;
            return false;
        }

        answer = new() { text = text };
        if (secondary)
        {
            answer.altText = secondaryText;
        }

        if (type == 11)
        {
            return true;
        }

        if (type == 0
            && step.TryGetValue("sceneLine", out OrderedDictionary answerSceneLine)
            && answerSceneLine.TryGetValue("dialogLine", out OrderedDictionary answerDialogLine)
            && _dialog.TryExtractDialogLine(answerDialogLine, file, Cutscenes.NextDialogLineId, clipName, out answer.Response))
        {
            return true;
        }

        ModInterface.Log.Error($"Unhandled step type {type}");
        answer = null;
        return false;
    }

    /// <summary>
    /// Extracts the girl's response lines for being asked about each of her favorites.
    /// </summary>
    /// <remarks>
    /// The lines are assigned to favorite questions by position, following
    /// <see cref="IGirlConfigurator.FavQuestionOrder"/>. Lines left over once the order
    /// runs out are dropped. Nothing is extracted if the configurator has no order.
    /// </remarks>
    private void ExtractQueries(RelativeId girlId, IGirlConfigurator config, OrderedDictionary girlDef, SerializedFile file, Dictionary<RelativeId, IDialogLineDataMod> favoriteDialogLines)
    {
        if (!girlDef.TryGetValue("talkQueries", out List<object> talkQueries))
        {
            return;
        }

        var questionOrder = config.FavQuestionOrder;
        if (questionOrder == null)
        {
            HpDebugLog.GirlWarning($"No question order for girl {girlId}");
            return;
        }

        var questionOrderEnum = questionOrder.GetEnumerator();
        var girlName = Girls.IdToName(girlId);
        var lineNumber = 0;
        foreach (var talkQ in talkQueries.OfType<OrderedDictionary>())
        {
            if (!UnityAssetPath.TryExtract(talkQ, out var talkQPath)
                || !_extractor.TryExtractMonoBehavior(file, talkQPath, out var talkQuery)
                || !talkQuery.TryGetValue("steps", out List<object> steps))
            {
                continue;
            }

            foreach (var step in steps.OfType<OrderedDictionary>().Skip(1))
            {
                foreach (var line in ExtractQueryLines(step, file, () => $"HPU_{girlName}_FavoriteAnswer{++lineNumber}"))
                {
                    if (!questionOrderEnum.MoveNext())
                    {
                        break;
                    }

                    if (favoriteDialogLines.ContainsKey(questionOrderEnum.Current))
                    {
                        HpDebugLog.GirlWarning($"Duplicate question {questionOrderEnum.Current} in FavQuestionOrder for girl {girlId}");
                    }

                    favoriteDialogLines[questionOrderEnum.Current] = line;
                }
            }
        }
    }

    /// <summary>
    /// Yields the dialog lines found in the conditional branches under each answer
    /// option of a query step.
    /// </summary>
    private IEnumerable<DialogLineDataMod> ExtractQueryLines(OrderedDictionary dialogSceneStep, SerializedFile file, Func<string> nextClipName)
    {
        if (!dialogSceneStep.TryGetValue("responseOptions", out List<object> responseOptions))
        {
            yield break;
        }

        foreach (var branch in responseOptions.OfType<OrderedDictionary>())
        {
            if (!branch.TryGetValue("steps", out List<object> steps))
            {
                continue;
            }

            foreach (var step in steps.OfType<OrderedDictionary>())
            {
                if (!step.TryGetValue("conditionalBranchs", out List<object> conditionalBranches))
                {
                    continue;
                }

                foreach (var conditionalBranch in conditionalBranches.OfType<OrderedDictionary>())
                {
                    if (!conditionalBranch.TryGetValue("steps", out List<object> conditionalBranchSteps))
                    {
                        continue;
                    }

                    foreach (var conditionalBranchStep in conditionalBranchSteps.OfType<OrderedDictionary>())
                    {
                        if (conditionalBranchStep.TryGetValue("type", out int type)
                            && type == 0
                            && conditionalBranchStep.TryGetValue("sceneLine", out OrderedDictionary sceneLine)
                            && sceneLine.TryGetValue("dialogLine", out OrderedDictionary dialogLine)
                            && _dialog.TryExtractDialogLine(dialogLine, file, Cutscenes.NextDialogLineId, nextClipName(), out var dialogLineMod))
                        {
                            yield return dialogLineMod;
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Starts the hairstyle Kyu uses as her human disguise. Its hair parts are filled
    /// in as the matching extras are found.
    /// </summary>
    private static HairstyleDataMod MakeKyuDisguise()
        => new HairstyleDataMod(Styles.KyuDisguise, InsertStyle.append) { HideSpecial = true };
}

