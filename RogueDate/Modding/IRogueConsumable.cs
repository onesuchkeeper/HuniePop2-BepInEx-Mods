using RogueDate.Data;

namespace RogueDate.Modding;

/// <summary>
/// Encapsulates an immediate-use Food consumable sold in the Rogue Date shop.
/// </summary>
public interface IRogueConsumable : IRogueIdentifiable
{
    string DisplayName { get; }
    string Description { get; }
    int Price { get; }
    void Apply(RogueRunState run);
}
