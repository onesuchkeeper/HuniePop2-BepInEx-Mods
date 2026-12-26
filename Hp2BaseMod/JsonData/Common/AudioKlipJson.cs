using Hp2BaseMod.GameDataInfo;
using Hp2BaseMod.GameDataInfo.Interface;
using Hp2BaseMod.JsonData.Metadata;
using Hp2BaseMod.Utility;

namespace Hp2BaseMod.JsonData.Common;

public class AudioKlipJson
{
    public AudioClipJson AudioClip { get; set; }
    public float? Volume { get; set; }

    public AudioKlipJson() { }

    public static AudioKlipJson FromDefinition(AudioKlip def)
    {
        if (def == null) return null;
        var clipJson = ModAssetCatalog.TryGetAudioKlipSpec(def, out var spec)
            ? spec
            : AudioClipJson.FromUnity(def.clip);

        return new AudioKlipJson
        {
            Volume = def.volume,
            AudioClip = clipJson
        };
    }

    public IGameDefinitionInfo<AudioKlip> ToInfo() => new AudioKlipWithSpecInfo
    {
        Inner = new AudioKlipInfo
        {
            Volume = Volume,
            AudioClipInfo = AudioClip?.ToInfo()
        },
        ClipSpec = AudioClip?.Clone()
    };

    private sealed class AudioKlipWithSpecInfo : IGameDefinitionInfo<AudioKlip>
    {
        public AudioKlipInfo Inner;
        public AudioClipJson ClipSpec;

        public void SetData(ref AudioKlip def, GameDefinitionProvider gameDataProvider, AssetProvider assetProvider, InsertStyle insertStyle)
        {
            Inner.SetData(ref def, gameDataProvider, assetProvider, insertStyle);
            if (def != null && ClipSpec != null)
            {
                ModAssetCatalog.RegisterAudioKlipSpec(def, ClipSpec);
            }
        }

        public void RequestInternals(AssetProvider assetProvider)
            => Inner.RequestInternals(assetProvider);
    }
}
