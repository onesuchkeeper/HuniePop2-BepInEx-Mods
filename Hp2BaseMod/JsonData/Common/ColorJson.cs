using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using UnityEngine;

namespace Hp2BaseMod.JsonData.Common;

public class ColorJson
{
    public float? R { get; set; }
    public float? G { get; set; }
    public float? B { get; set; }
    public float? A { get; set; }

    public ColorJson() { }

    public static ColorJson FromUnity(Color color) => new()
    {
        R = color.r,
        G = color.g,
        B = color.b,
        A = color.a
    };

    public Color ToUnity() => new(R ?? 1f, G ?? 1f, B ?? 1f, A ?? 1f);

    public IGameDefinitionInfo<Color> ToInfo() => new ColorInfo(R ?? 1f, G ?? 1f, B ?? 1f, A ?? 1f);
}
