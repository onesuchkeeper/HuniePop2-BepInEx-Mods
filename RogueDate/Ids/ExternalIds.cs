using Hp2BaseMod;

namespace RogueDate.Ids;

public static class ExternalIds
{
    public const string BaseModGuid = "OSK.BepInEx.Hp2BaseMod";
    public const string HuniePopUltimateGuid = "OSK.BepInEx.HuniePopUltimate";

    private static int _hpuSourceId = -1;

    public static int HpuSourceId => _hpuSourceId != -1
        ? _hpuSourceId
        : (_hpuSourceId = ModInterface.GetSourceId(HuniePopUltimateGuid));

    public static RelativeId Celeste => new(HpuSourceId, 7);
}
