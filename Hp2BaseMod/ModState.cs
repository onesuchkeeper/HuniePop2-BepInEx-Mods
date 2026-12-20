namespace Hp2BaseMod;

/// <summary>
/// Values for controlling some basic game functions.
/// </summary>
public class ModState
{
    /// <summary>
    /// The number of favorite question options displayed when asking.
    /// </summary>
    public int FavQuestionOptionCount = 3;

    /// <summary>
    /// If the cellphone ui should appear on the left, same position as in the hub.
    /// </summary>
    public bool CellphoneOnLeft;

    /// <summary>
    /// Multiplies the speed at which you get rewards after the date (the fruit)
    /// </summary>
    public float RewardSpeedMult = 1f;

    /// <summary>
    /// When true, Hp2BaseMod UI patches set <c>useSpriteMesh = true</c> on modded sprite <see cref="UnityEngine.UI.Image"/> components.
    /// </summary>
    public bool UseSpriteMeshForModdedImages;

    /// <summary>
    /// Number of player inventory slots. Defaults to <see cref="PlayerFile.INVENTORY_SLOT_COUNT"/> (35).
    /// </summary>
    public int InventorySlotCount = PlayerFile.INVENTORY_SLOT_COUNT;
}
