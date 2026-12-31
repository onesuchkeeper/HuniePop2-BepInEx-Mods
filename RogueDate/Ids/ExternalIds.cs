using Hp2BaseMod;

namespace RogueDate.Ids;

public static class ExternalIds
{
    public const string BaseModGuid = "OSK.BepInEx.Hp2BaseMod";
    public const string HuniePopUltimateGuid = "OSK.BepInEx.HuniePopUltimate";
    public const string SingleDateGuid = "OSK.BepInEx.SingleDate";

    private static int _hpuSourceId = -1;
    private static int _singleDateSourceId = -1;

    public static int HpuSourceId => _hpuSourceId != -1
        ? _hpuSourceId
        : (_hpuSourceId = ModInterface.GetSourceId(HuniePopUltimateGuid));

    public static int SingleDateSourceId => _singleDateSourceId != -1
        ? _singleDateSourceId
        : (_singleDateSourceId = ModInterface.GetSourceId(SingleDateGuid));

    public static RelativeId Celeste => new(HpuSourceId, 7);
    public static RelativeId Momo => new(HpuSourceId, 6);
    public static RelativeId Venus => new(HpuSourceId, 8);
    public static RelativeId Beli => HpuSourceId >= 0 ? new(HpuSourceId, 5) : RelativeId.Default;
    public static RelativeId BeliBaggage1 => HpuSourceId >= 0 ? new(HpuSourceId, 102_000) : RelativeId.Default;
}
