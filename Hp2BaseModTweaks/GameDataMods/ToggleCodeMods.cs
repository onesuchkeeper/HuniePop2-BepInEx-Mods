using Hp2BaseMod;

namespace Hp2BaseModTweaks;

public static class ToggleCodeMods
{
    public static RelativeId FemaleJizzToggleCodeID => _femaleJizzToggleCodeID;
    private static RelativeId _femaleJizzToggleCodeID;

    public static RelativeId RunInBackgroundCodeId => _runInBackgroundCodeId;
    private static RelativeId _runInBackgroundCodeId;

    public static RelativeId FairyWingsCodeId => _fairyWingsCodeId;
    private static RelativeId _fairyWingsCodeId;

    public static RelativeId KyuHoleCodeId => _kyuHoleCodeId;
    private static RelativeId _kyuHoleCodeId;

    public static void InitIds(int modId)
    {
        _femaleJizzToggleCodeID = new RelativeId(modId, 0);
        _runInBackgroundCodeId = new RelativeId(modId, 2);
        _fairyWingsCodeId = new RelativeId(modId, 3);
        _kyuHoleCodeId = new RelativeId(modId, 4);
    }
}
