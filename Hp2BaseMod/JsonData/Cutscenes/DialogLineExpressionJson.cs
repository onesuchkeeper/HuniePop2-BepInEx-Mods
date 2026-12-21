namespace Hp2BaseMod.JsonData.Cutscenes;

public class DialogLineExpressionJson
{
    public GirlExpressionType ExpressionType { get; set; }
    public bool EyesClosed { get; set; }
    public float PercentRead { get; set; }

    public DialogLineExpressionJson() { }

    public static DialogLineExpressionJson FromDefinition(DialogLineExpression def)
    {
        if (def == null) return null;
        return new DialogLineExpressionJson
        {
            ExpressionType = def.expressionType,
            EyesClosed = def.eyesClosed,
            PercentRead = def.percentRead
        };
    }

    public DialogLineExpression ToDefinition() => new()
    {
        expressionType = ExpressionType,
        eyesClosed = EyesClosed,
        percentRead = PercentRead
    };
}
