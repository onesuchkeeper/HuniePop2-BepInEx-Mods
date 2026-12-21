using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using UnityEngine;

namespace Hp2BaseMod.JsonData.Common;

public class Vector2Json
{
    public float X { get; set; }
    public float Y { get; set; }

    public Vector2Json() { }

    public Vector2Json(Vector2 v)
    {
        X = v.x;
        Y = v.y;
    }

    public Vector2 ToUnity() => new(X, Y);

    public IGameDefinitionInfo<Vector2> ToInfo() => new VectorInfo(X, Y);
}
