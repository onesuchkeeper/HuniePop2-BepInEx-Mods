using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.Extension;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.Questions;

public class FavQuestionAnswerJson
{
    public RelativeId Id { get; set; }
    public string Text { get; set; }
}

public class FavQuestionJson
{
    public RelativeId Id { get; set; }
    public InsertStyle InsertStyle { get; set; } = InsertStyle.replace;
    public int LoadPriority { get; set; }

    public string QuestionName { get; set; }
    public string QuestionText { get; set; }
    public List<FavQuestionAnswerJson> QuestionAnswers { get; set; } = new();

    public FavQuestionJson() { }

    public static FavQuestionJson FromDefinition(QuestionDefinition def, ModData modData = null)
    {
        if (def == null) return null;
        var exp = def.GetExpansion();
        var answers = new List<FavQuestionAnswerJson>();
        if (def.questionAnswers != null)
        {
            for (int i = 0; i < def.questionAnswers.Count; i++)
            {
                var ansId = exp != null && exp.AnswerLookup.TryGetId(i, out var resolved)
                    ? resolved
                    : new RelativeId(-1, i);
                answers.Add(new FavQuestionAnswerJson
                {
                    Id = ansId,
                    Text = def.questionAnswers[i]
                });
            }
        }

        return new FavQuestionJson
        {
            Id = GameDataJsonUtility.GetId(def, modData),
            QuestionName = def.questionName,
            QuestionText = def.questionText,
            QuestionAnswers = answers
        };
    }

    public IFavQuestionDataMod ToDataMod() => new FavQuestionMod(this);

    public static void LoadFromDirectory(string dir)
    {
        GameDataJsonUtility.LoadDirectory<FavQuestionJson>(dir, "FavQuestion", (m, f) =>
        {
            ModInterface.DataMod.AddDataMod(m.ToDataMod());
            ModInterface.Log.Message($"DataLoader: Loaded FavQuestion {m.Id} ({m.QuestionName}) from '{f}'.");
        });
    }

    public static string SaveToFile(QuestionDefinition def, string dir, InsertStyle insertStyle = InsertStyle.replace, int priority = 0)
    {
        var model = FromDefinition(def);
        model.InsertStyle = insertStyle;
        model.LoadPriority = priority;
        return GameDataJsonUtility.SaveJson(model, dir, $"question_{model.Id.SourceId}_{model.Id.LocalId}_{model.QuestionName}");
    }

    private sealed class FavQuestionMod : Hp2BaseMod.GameDataInfo.DataMod, IFavQuestionDataMod
    {
        private readonly FavQuestionJson _src;

        public FavQuestionMod(FavQuestionJson src) : base(src.Id, src.InsertStyle, src.LoadPriority) => _src = src;

        public void SetData(QuestionDefinition def, GameDefinitionProvider gameData, AssetProvider assetProvider)
        {
            ValidatedSet.SetValue(ref def.questionName, _src.QuestionName, InsertStyle);
            ValidatedSet.SetValue(ref def.questionText, _src.QuestionText, InsertStyle);

            if (_src.QuestionAnswers != null)
            {
                def.questionAnswers ??= new List<string>();
                if (InsertStyle == InsertStyle.replace)
                {
                    def.questionAnswers.Clear();
                }

                var exp = def.GetExpansion();
                foreach (var entry in _src.QuestionAnswers)
                {
                    if (entry == null) continue;
                    def.questionAnswers.FillSet(exp.AnswerLookup[entry.Id], entry.Text ?? string.Empty);
                }
            }
        }

        public IEnumerable<RelativeId> GetAnswerIds() => _src.QuestionAnswers?.Where(a => a != null).Select(a => a.Id);

        public void RequestInternals(AssetProvider assetProvider) { }
    }
}
