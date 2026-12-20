// Hp2BaseModTweaks 2022, By OneSuchKeeper

using System.Linq;
using DG.Tweening;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using UnityEngine.UI;

namespace Hp2BaseModTweaks
{
    internal static class TitleCanvasHandler
    {
        public static void OnTitleInitialAnimationComplete(UiTitleCanvas __instance)
        {
            if (ModInterface.TitleLogos.Any())
            {
                if (__instance.GetCoverArt() is not UiCoverArt coverArt)
                {
                    ModInterface.Log.Warning("Unable to find title canvas cover art");
                    return;
                }

                if (coverArt.logo.TryGetComponent<Image>(out var LogoImage))
                {
                    LogoImage.sprite = ModInterface.TitleLogos[UnityEngine.Random.Range(0, ModInterface.TitleLogos.Count)];

                    LogoImage.rectTransform.DOSpiral(0.7f, null, SpiralMode.Expand, 5).Play();
                    LogoImage.rectTransform.DOShakeAnchorPos(0.7f, 40, 15, 100).Play();

                    Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Data.Tokens.Get(9).sfxMatch);
                    Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Data.Tokens.Get(7).sfxMatch);
                    Game.Manager.Audio.Play(AudioCategory.SOUND, Game.Data.Tokens.Get(5).sfxMatch);
                }
            }
        }
    }
}
