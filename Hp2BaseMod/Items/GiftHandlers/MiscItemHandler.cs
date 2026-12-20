namespace Hp2BaseMod;

public class MiscItemHandler : NonGiftItemHandler
{
    public override bool TryGetDirectGiftGiveError(out string errorStr)
    {
        errorStr = "This item can't be given as a gift.";
        return true;
    }
}
