// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using Hp2BaseMod.Extension;

namespace Hp2BaseMod;

/// <summary>
/// Basic implementation of <see cref="IAffection"/>
/// </summary>
public class Affection : IAffection
{
    ///<inheritdoc/>
    public RelativeId Id => _id;
    private readonly RelativeId _id;

    ///<inheritdoc/>
    public string Name => _name;
    private string _name;

    ///<inheritdoc/>
    public bool HasFruit => _fruitItemIds.Length > 0;

    public RelativeId FruitId => _fruitId;
    private RelativeId _fruitId;

    private readonly RelativeId[] _fruitItemIds;

    /// <summary>
    /// Constructor
    /// </summary>
    /// <param name="id">The affection's Id</param>
    /// <param name="name">The name of the affection displayed to the user.</param>
    /// <param name="fruitItemIds">Ids of fruit items, used for <see cref="GetRandomFruitItem"/> .</param>
    public Affection(RelativeId id, string name, RelativeId fruitId, RelativeId[] fruitItemIds)
    {
        _id = id;
        _name = name;
        _fruitId = fruitId;
        _fruitItemIds = fruitItemIds ?? [];
    }

    ///<inheritdoc/>
    public ItemDefinition GetRandomFruitItem() => HasFruit 
        ? ModInterface.GameData.GetItem(_fruitItemIds.GetRandom()) 
        : throw new Exception($"Affection {_name} does not have any fruits");
}
