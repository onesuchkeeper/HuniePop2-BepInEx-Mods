using Hp2BaseMod;
using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.Utility;
using UE = UnityEngine;

namespace HuniePopUltimate;

/// <summary>
/// A <see cref="SpriteInfoTexture"/> whose sprite has a readable name.
/// The sprite is still built lazily, and named when it's handed out.
/// </summary>
public class NamedSpriteInfo : SpriteInfoTexture, IGameDefinitionInfo<UE.Sprite>
{
    private readonly bool _ownsTexture;

    public string Name { get; set; }

    /// <param name="ownsTexture">
    /// True if the texture belongs to this sprite alone and should share its name.
    /// Leave false for atlases, which many sprites share.
    /// </param>
    public NamedSpriteInfo(
        string name,
        ITextureInfo texture,
        UE.Rect? spriteRect = null,
        UE.Vector2[] vertices = null,
        UE.Vector2[] uvs = null,
        ushort[] triangles = null,
        bool ownsTexture = false)
        : base(texture, spriteRect, vertices, uvs, triangles)
    {
        Name = name;
        _ownsTexture = ownsTexture;
    }

    public new UE.Sprite GetSprite()
    {
        var sprite = base.GetSprite();
        sprite.name = Name;
        if (_ownsTexture) sprite.texture.name = Name;
        return sprite;
    }

    // Re-implemented so calls through the interface also apply the name
    public new void SetData(ref UE.Sprite def, GameDefinitionProvider gameData, AssetProvider assetProvider, InsertStyle insertStyle)
        => def = GetSprite();
}
