using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using UE = UnityEngine;

namespace HuniePopUltimate;

/// <summary>
/// Names the sprite made by another definition, for infos built by library helpers.
/// </summary>
public class NamedSpriteDefinition : IGameDefinitionInfo<UE.Sprite>
{
    private readonly string _name;
    private readonly IGameDefinitionInfo<UE.Sprite> _inner;

    public NamedSpriteDefinition(string name, IGameDefinitionInfo<UE.Sprite> inner)
    {
        _name = name;
        _inner = inner;
    }

    public void SetData(ref UE.Sprite def, GameDefinitionProvider gameData, AssetProvider assetProvider, InsertStyle insertStyle)
    {
        _inner.SetData(ref def, gameData, assetProvider, insertStyle);
        if (def == null) return;

        def.name = _name;
        def.texture.name = _name;
    }

    public void RequestInternals(AssetProvider assetProvider)
        => _inner.RequestInternals(assetProvider);
}
