using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;

namespace Hp2BaseMod.JsonData.Common;

public class AudioKlipJson
{
    public AudioClipJson AudioClip { get; set; }
    public float? Volume { get; set; }

    public AudioKlipJson() { }

    public static AudioKlipJson FromDefinition(AudioKlip def)
    {
        if (def == null) return null;
        return new AudioKlipJson
        {
            Volume = def.volume,
            AudioClip = AudioClipJson.FromUnity(def.clip)
        };
    }

    public IGameDefinitionInfo<AudioKlip> ToInfo() => new AudioKlipInfo
    {
        Volume = Volume,
        AudioClipInfo = AudioClip?.ToInfo()
    };
}
