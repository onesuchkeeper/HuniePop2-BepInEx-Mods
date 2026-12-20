using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using Hp2BaseMod.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseModTweaks.CellphoneApps
{
    [UiHandler(typeof(UiCellphoneAppCredits))]
    public partial class UiCellphoneAppCreditsUiHandler : CreditsAppUiHandler
    {
        private static readonly Vector2 CREDIT_ENTRY_SIZE = new Vector2(400, 127);

        public Hp2ButtonWrapper ModCycleLeft;
        public Hp2ButtonWrapper ModCycleRight;
        public Image ModLogo;
        public GameObject ContributorsPanel;
        public RectTransform ContributorsPanel_RectTransform;
        private AudioKlip _cellphoneButtonPressedKlip;

        private int _creditsIndex;

        private List<Hp2ButtonWrapper> _contributors = new List<Hp2ButtonWrapper>();

        private bool _started = false;

        private void OnInit()
        {
            var backgroundImage = _core.transform.Find("Background").GetComponent<Image>();
            backgroundImage.sprite = UiPrefabs.CreditsBG;
            backgroundImage.SetNativeSize();
            backgroundImage.rectTransform.anchoredPosition = new Vector2(16, -18);

            var modLogoGO = new GameObject("ModLogo");
            modLogoGO.AddComponent<CanvasRenderer>();
            ModLogo = modLogoGO.AddComponent<Image>();
            modLogoGO.transform.SetParent(_core.transform, false);
            ModLogo.rectTransform.anchoredPosition = new Vector2(528, -60);

            var cellphoneButtonPressedKlip = new AudioKlip()
            {
                clip = ModInterface.Assets.GetInternalAsset<AudioClip>(Common.Sfx_PhoneAppButtonPressed),
                volume = 1f
            };

            ModCycleLeft = Hp2ButtonWrapper.MakeCellphoneButton("ModCycleLeft",
                ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_AppSettingArrowLeft),
                ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_AppSettingArrowLeftOver),
                cellphoneButtonPressedKlip);
            ModCycleLeft.GameObject.transform.SetParent(_core.transform, false);
            ModCycleLeft.RectTransform.anchoredPosition = new Vector2(528 - 134, -60);
            ModCycleLeft.ButtonBehavior.ButtonPressedEvent += (x) =>
            {
                _creditsIndex--;
                Refresh();
            };

            ModCycleRight = Hp2ButtonWrapper.MakeCellphoneButton("ModCycleRight",
                ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_AppSettingArrowRight),
                ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_AppSettingArrowRightOver),
                cellphoneButtonPressedKlip);
            ModCycleRight.GameObject.transform.SetParent(_core.transform, false);
            ModCycleRight.RectTransform.anchoredPosition = new Vector2(528 + 134, -60);
            ModCycleRight.ButtonBehavior.ButtonPressedEvent += (x) =>
            {
                _creditsIndex++;
                Refresh();
            };

            // contributors scroll
            var contributorsScroll_GO = new GameObject("ContributorsScroll");
            contributorsScroll_GO.transform.SetParent(_core.transform, false);
            var contributorsScroll_RectTransform = contributorsScroll_GO.AddComponent<RectTransform>();
            contributorsScroll_RectTransform.anchorMin = new Vector2(0.5f, 1);
            contributorsScroll_RectTransform.anchorMax = new Vector2(0.5f, 1);
            contributorsScroll_RectTransform.anchoredPosition = new Vector2(528, -318);
            contributorsScroll_RectTransform.sizeDelta = new Vector2(CREDIT_ENTRY_SIZE.x + 8, 428);

            var contributorsScroll_ScrollRect = contributorsScroll_GO.AddComponent<ScrollRect>();
            contributorsScroll_ScrollRect.scrollSensitivity = 24;
            contributorsScroll_ScrollRect.horizontal = false;
            contributorsScroll_ScrollRect.viewport = contributorsScroll_RectTransform;

            contributorsScroll_GO.AddComponent<Image>();
            var contributorsScroll_Mask = contributorsScroll_GO.AddComponent<Mask>();
            contributorsScroll_Mask.showMaskGraphic = false;

            // contributors panel
            ContributorsPanel = new GameObject("ContributorsPanel");
            ContributorsPanel.transform.SetParent(contributorsScroll_GO.transform, false);

            ContributorsPanel_RectTransform = ContributorsPanel.AddComponent<RectTransform>();
            ContributorsPanel_RectTransform.anchorMin = new Vector2(0.5f, 1);
            ContributorsPanel_RectTransform.anchorMax = new Vector2(0.5f, 1);
            ContributorsPanel_RectTransform.pivot = new Vector2(0.5f, 1);
            contributorsScroll_ScrollRect.content = ContributorsPanel_RectTransform;

            var contributorsPanel_VLG = ContributorsPanel.AddComponent<VerticalLayoutGroup>();
            contributorsPanel_VLG.childForceExpandWidth = false;
            contributorsPanel_VLG.childForceExpandHeight = false;

            _cellphoneButtonPressedKlip = new AudioKlip()
            {
                clip = ModInterface.Assets.GetInternalAsset<AudioClip>(Common.Sfx_PhoneAppButtonPressed),
                volume = 1f
            };

            Refresh();
        }

        public override void Start(UiCellphoneAppCredits app)
        {
            _started = true;
            Refresh();
        }

        public override void Destroy(UiCellphoneAppCredits app)
        {
            ModCycleLeft?.Destroy();
            ModCycleRight?.Destroy();
            GameObject.Destroy(ModLogo);
            GameObject.Destroy(ContributorsPanel);
            foreach (var contributor in _contributors)
            {
                Object.Destroy(contributor.GameObject);
            }
            _contributors.Clear();
        }

        public void Refresh()
        {
            if (!_started) return;

            if (_creditsIndex <= 0)
            {
                _creditsIndex = 0;
                ModCycleLeft.ButtonBehavior.Disable();
            }
            else
            {
                ModCycleLeft.ButtonBehavior.Enable();
            }

            var credits = ModInterface.Credits;
            var maxModIndex = credits.Count - 1;
            if (_creditsIndex >= maxModIndex)
            {
                _creditsIndex = maxModIndex;
                ModCycleRight.ButtonBehavior.Disable();
            }
            else
            {
                ModCycleRight.ButtonBehavior.Enable();
            }

            // remove old contributors
            foreach (var contributor in _contributors)
            {
                Object.Destroy(contributor.GameObject);
            }
            _contributors.Clear();

            if (!credits.Any()) return;

            var modConfig = credits[_creditsIndex];

            ModLogo.sprite = modConfig.LogoSprite;
            ModLogo.SetNativeSize();

            // add new contributors
            ContributorsPanel_RectTransform.sizeDelta = new Vector2(CREDIT_ENTRY_SIZE.x, modConfig.Members.Count * CREDIT_ENTRY_SIZE.y);

            int i = 0;
            foreach (var contributorConfig in modConfig.Members.OrEmptyIfNull())
            {
                var newContributorButton = Hp2ButtonWrapper.MakeCellphoneButton($"Contributor {i++}",
                    contributorConfig.ButtonSprite,
                    contributorConfig.ButtonOverSprite,
                    _cellphoneButtonPressedKlip);

                newContributorButton.GameObject.transform.SetParent(ContributorsPanel.transform, false);

                _contributors.Add(newContributorButton);

                newContributorButton.ButtonBehavior.ButtonPressedEvent += (e) => System.Diagnostics.Process.Start(contributorConfig.RedirectLink);
            }
        }
    }
}
