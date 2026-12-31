using System;
using System.Collections.Generic;
using System.Reflection;
using Hp2BaseMod.Ui;
using Hp2BaseMod.Utility;
using UnityEngine;
using Xunit;

namespace Hp2BaseMod.Tests;

[Collection("ModInterface")]
public class Phase4UtilitiesTests
{
    private static readonly FieldInfo F_CACHED_PTR =
        typeof(UnityEngine.Object).GetField("m_CachedPtr", BindingFlags.Instance | BindingFlags.NonPublic);

    private static int _nextUnityPtr = 6000;

    private static T CreateUnityDef<T>() where T : UnityEngine.Object
    {
        var obj = TestFixtures.CreateUninitialized<T>();
        F_CACHED_PTR.SetValue(obj, new IntPtr(_nextUnityPtr++));
        return obj;
    }

    [Fact]
    public void GirlQuestionUtility_GetSharedFavoriteQuestionIds_MatchesSameAnswersAndExcludesMismatches()
    {
        ModInterface.ResetForTesting();
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, 1);
        ModInterface.Data.RegisterDefaultData(GameDataType.Girl, 2);
        ModInterface.Data.RegisterDefaultData(GameDataType.Question, 10);
        ModInterface.Data.RegisterDefaultData(GameDataType.Question, 11);
        ModInterface.Data.RegisterDefaultData(GameDataType.Question, 12);

        var girlA = CreateUnityDef<GirlDefinition>();
        girlA.id = 1;
        var girlB = CreateUnityDef<GirlDefinition>();
        girlB.id = 2;

        var q10 = CreateUnityDef<QuestionDefinition>();
        q10.id = 10;
        var q11 = CreateUnityDef<QuestionDefinition>();
        q11.id = 11;
        var q12 = CreateUnityDef<QuestionDefinition>();
        q12.id = 12;

        var q10Id = new RelativeId(-1, 10);
        var q11Id = new RelativeId(-1, 11);
        var q12Id = new RelativeId(-1, 12);
        var ans1 = new RelativeId(-1, 100);
        var ans2 = new RelativeId(-1, 200);

        ExpandedGirlDefinition.Get(girlA).FavQuestionIdToAnswerId = new Dictionary<RelativeId, RelativeId>
        {
            [q10Id] = ans1,
            [q11Id] = ans1,
            [q12Id] = ans2
        };

        ExpandedGirlDefinition.Get(girlB).FavQuestionIdToAnswerId = new Dictionary<RelativeId, RelativeId>
        {
            [q10Id] = ans1,
            [q11Id] = ans2
        };

        var shared = GirlQuestionUtility.GetSharedFavoriteQuestionIds(girlA, girlB, new[] { q10, null, q11, q12 });
        Assert.Single(shared);
        Assert.Equal((q10Id, ans1), shared[0]);

        var emptyNullLeft = GirlQuestionUtility.GetSharedFavoriteQuestionIds(null, girlB, new[] { q10 });
        Assert.Empty(emptyNullLeft);
        Assert.False(GirlQuestionUtility.HasFavoritesInCommon(null, null));

        var fallbackFiltered = GirlQuestionUtility.GetSharedFavoriteQuestionIds(
            girlA,
            girlB,
            Array.Empty<QuestionDefinition>(),
            id => id == q10Id);
        Assert.Single(fallbackFiltered);
        Assert.Equal((q10Id, ans1), fallbackFiltered[0]);

        var fallbackRejected = GirlQuestionUtility.GetSharedFavoriteQuestionIds(
            girlA,
            girlB,
            Array.Empty<QuestionDefinition>(),
            _ => false);
        Assert.Empty(fallbackRejected);
    }

    [Fact]
    public void ActionBubbleStyle_DefaultsTintColorToWhite()
    {
        var style = new ActionBubbleStyle();
        Assert.Equal(Color.white, style.TintColor);
        Assert.Null(style.NormalSprite);
        Assert.Null(style.OverSprite);
        Assert.Null(style.IconSprite);
        Assert.Null(style.ShineSprite);
        Assert.Null(style.MaskSprite);
        Assert.Null(style.BlurSprite);
    }
}
