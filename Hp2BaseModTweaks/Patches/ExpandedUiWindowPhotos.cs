using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using Hp2BaseMod.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseModTweaks.CellphoneApps
{
    [UiHandler(typeof(UiWindowPhotos))]
    public partial class UiWindowPhotosUiHandler : PhotosWindowUiHandler
    {
        private const int PHOTOS_PER_PAGE = 29;
        private static Sprite _emptyPhotoSlot;

        private int _pageIndex;
        private int _pageMax;

        private Hp2ButtonWrapper _previousPage;
        private Hp2ButtonWrapper _nextPage;
        private Image _bg_image;

        private void OnInit()
        {
            _core.bigPhotoImage.useSpriteMesh = true;
            _core.bigPhotoImage.preserveAspect = true;

            var bg_go = new GameObject();
            bg_go.layer = _core.bigPhotoImage.gameObject.layer;
            _bg_image = bg_go.AddComponent<Image>();
            _bg_image.rectTransform.sizeDelta = new Vector2(2000, 1160);
            _bg_image.transform.SetParent(_core.bigPhotoImage.transform.parent);
            _bg_image.transform.localPosition = _core.bigPhotoImage.transform.localPosition;
            _bg_image.transform.SetAsFirstSibling();
            _bg_image.useSpriteMesh = true;
            if (UiPrefabs.BgBlur != null)
            {
                _bg_image.material = GameObject.Instantiate<Material>(UiPrefabs.BgBlur);
            }
            else
            {
                _bg_image.enabled = false;
            }

            var earnedPhotos = ModInterface.RequestPlayerPhotos();

            if (!Game.Persistence.playerData.uncensored)
            {
                earnedPhotos = earnedPhotos.Where(x => x?.GetBigPhotoImage(0) != null);
            }

            var earnedPhotosList = earnedPhotos.ToList();

            f_earnedPhotos.SetValue(_core, earnedPhotosList);

            _pageMax = earnedPhotosList.Count > 1
                ? (earnedPhotosList.Count - 1) / PHOTOS_PER_PAGE
                : 0;

            _emptyPhotoSlot = ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_PhotoAlbumSlot);

            if (!f_singlePhoto.GetValue<bool>(_core) && _pageMax > 0)
            {
                var albumContainer = _core.transform.Find("AlbumContainer");

                var cellphoneButtonPressedKlip = new AudioKlip()
                {
                    clip = ModInterface.Assets.GetInternalAsset<AudioClip>(Common.Sfx_PhoneAppButtonPressed),
                    volume = 1f
                };

                _previousPage = Hp2ButtonWrapper.MakeCellphoneButton("PreviousPage",
                    ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_PhotoButtonLeft),
                    ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_PhotoButtonLeft),
                    cellphoneButtonPressedKlip);

                _previousPage.GameObject.transform.SetParent(albumContainer, false);
                _previousPage.RectTransform.anchoredPosition = new Vector2(42, 1038);
                _previousPage.RectTransform.localScale = Vector3.one * 0.5f;
                _previousPage.Image.color = ColorUtils.ColorAlpha(_previousPage.Image.color, 0f);
                _previousPage.ButtonBehavior.ButtonPressedEvent += (_) =>
                {
                    _pageIndex--;
                    Refresh();
                };

                _nextPage = Hp2ButtonWrapper.MakeCellphoneButton("NextPage",
                    ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_PhotoButtonRight),
                    ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_PhotoButtonRight),
                    cellphoneButtonPressedKlip);

                _nextPage.GameObject.transform.SetParent(albumContainer, false);
                _nextPage.RectTransform.anchoredPosition = new Vector2(1878, 1038);
                _nextPage.RectTransform.localScale = Vector3.one * 0.5f;
                _nextPage.Image.color = ColorUtils.ColorAlpha(_nextPage.Image.color, 0f);
                _nextPage.ButtonBehavior.ButtonPressedEvent += (_) =>
                {
                    _pageIndex++;
                    Refresh();
                };
            }
        }

        public override void Init(UiWindowPhotos window)
        {
            var singlePhoto = f_singlePhoto.GetValue<bool>(_core);
            _bg_image.rectTransform.localScale = Vector2.one * (singlePhoto ? 2 : 1);

            var earnedPhotos = f_earnedPhotos.GetValue<List<PhotoDefinition>>(_core);
            var hasMultiplePhotos = !singlePhoto && earnedPhotos.Count > 1;
            _core.bpButtonsSWCanvasGroup.blocksRaycasts = hasMultiplePhotos;
            _core.bpButtonsSWCanvasGroup.alpha = hasMultiplePhotos ? 1f : 0f;
        }

        public override void Show(UiWindowPhotos window, Sequence sequence)
        {
            if (f_singlePhoto.GetValue<bool>(_core))
            {
                _previousPage?.ButtonBehavior.Disable();
                _previousPage?.CanvasRenderer.SetAlpha(0f);

                _nextPage?.ButtonBehavior.Disable();
                _nextPage?.CanvasRenderer.SetAlpha(0f);
                return;
            }

            _previousPage?.ButtonBehavior.Enable();
            _nextPage?.ButtonBehavior.Enable();
            Refresh();

            AnimatePageButtonIn(_previousPage, sequence);
            AnimatePageButtonIn(_nextPage, sequence);
        }

        public override void Hide(UiWindowPhotos window, Sequence sequence)
        {
            if (f_singlePhoto.GetValue<bool>(_core)) return;

            AnimatePageButtonOut(_previousPage, sequence);
            AnimatePageButtonOut(_nextPage, sequence);
        }

        private static void AnimatePageButtonIn(Hp2ButtonWrapper button, Sequence sequence)
        {
            if (button == null || sequence == null) return;

            var targetAlpha = button.ButtonBehavior.disabled ? 0.25f : 1f;
            button.RectTransform.localScale = Vector3.one * 0.5f;
            button.Image.color = ColorUtils.ColorAlpha(button.Image.color, 0f);

            sequence.Insert(0.75f, button.RectTransform.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
            sequence.Insert(0.75f, button.Image.DOFade(targetAlpha, 0.2f).SetEase(Ease.Linear));
        }

        private static void AnimatePageButtonOut(Hp2ButtonWrapper button, Sequence sequence)
        {
            if (button == null || sequence == null) return;

            sequence.Insert(0f, button.RectTransform.DOScale(0.5f, 0.25f).SetEase(Ease.InBack));
            sequence.Insert(0.05f, button.Image.DOFade(0f, 0.2f).SetEase(Ease.Linear));
        }

        public override void PreRefresh(CancelableUiArgs<UiWindowPhotos> args)
        {
            var photoDef = _core.GetBigPhotoDefinition();
            if (photoDef != null)
            {
                for (int i = 0; i < _core.viewModeButtons.Count; i++)
                {
                    if (i >= photoDef.bigPhotoImages.Count
                        || photoDef.bigPhotoImages[i] == null)
                    {
                        _core.viewModeButtons[i].Disable();
                    }
                    else
                    {
                        _core.viewModeButtons[i].Enable();
                    }
                }
            }

            if (!Game.Persistence.playerData.uncensored
                || !ModInterface.GameData.IsCodeUnlocked(ToggleCodeMods.FemaleJizzToggleCodeID))
            {
                return;
            }

            _core.bpButtonJizzCanvasGroup.blocksRaycasts = true;
            _core.bpButtonJizzCanvasGroup.alpha = 1f;
        }

        public override void Refresh(UiWindowPhotos window, bool initial) => Refresh();

        public override void RefreshBigPhoto(UiWindowPhotos window) => RefreshBigPhoto_Postfix();

        public override void ClosePressed(UiWindowPhotos window) => OnCloseButtonPressed();

        public override void GetDefaultViewMode(PhotosDefaultViewModeArgs args)
        {
            if (args.ViewMode == 1
                && ModInterface.GameData.IsCodeUnlocked(ToggleCodeMods.FemaleJizzToggleCodeID))
            {
                args.ViewMode = 2;
            }
        }

        internal void Refresh()
        {
            var photoViewMode = f_photoViewMode.GetValue<int>(_core);

            if (f_singlePhoto.GetValue<bool>(_core)) return;

            //photos
            var photoIndex = _pageIndex * PHOTOS_PER_PAGE;
            var earnedPhotos = f_earnedPhotos.GetValue<List<PhotoDefinition>>(_core);
            var photoEnumerator = earnedPhotos.Skip(photoIndex).GetEnumerator();

            foreach (var slot in _core.photoSlots.Take(PHOTOS_PER_PAGE))
            {
                if (photoEnumerator.MoveNext())
                {
                    slot.SetPhotoDefinition(photoEnumerator.Current);

                    slot.buttonBehavior.Enable();
                    slot.Refresh(photoViewMode);
                }
                else
                {
                    slot.buttonBehavior.Disable();
                    slot.thumbnailImage.sprite = _emptyPhotoSlot;
                }
            }

            foreach (var slot in _core.photoSlots.Skip(PHOTOS_PER_PAGE))
            {
                slot.buttonBehavior.Disable();
                slot.thumbnailImage.sprite = _emptyPhotoSlot;
            }

            //buttons
            if (_pageMax > 0)
            {
                if (_pageIndex <= 0)
                {
                    _pageIndex = 0;
                    _previousPage.ButtonBehavior.Disable();
                }
                else
                {
                    _previousPage.ButtonBehavior.Enable();
                }

                if (_pageIndex >= _pageMax)
                {
                    _pageIndex = _pageMax;
                    _nextPage.ButtonBehavior.Disable();
                }
                else
                {
                    _nextPage.ButtonBehavior.Enable();
                }
            }

            UpdateViewModeButtons();
        }

        internal void RefreshBigPhoto_Postfix()
        {
            var photoDef = f_bigPhotoDefinition.GetValue<PhotoDefinition>(_core);
            if (photoDef == null)
            {
                return;
            }

            var sprite = GetBigPhotoSprite(photoDef, out var photoViewMode) ?? UiPrefabs.CensoredBig;
            UpdateViewModeButtons(photoViewMode, photoDef);

            _core.bigPhotoImage.sprite = sprite;
            _bg_image.sprite = sprite;

            if (_bg_image.enabled
                && _bg_image.sprite != null
                && _bg_image.material != null
                && _bg_image.material.HasProperty("_AspectRatio"))
            {
                var ratio = (_bg_image.sprite.rect.size.x / _bg_image.sprite.rect.size.y)
                    / (_bg_image.rectTransform.sizeDelta.x / _bg_image.rectTransform.sizeDelta.y);

                _bg_image.material.SetFloat("_AspectRatio", ratio);
            }
        }

        private Sprite GetBigPhotoSprite(PhotoDefinition photoDef, out int usedPhotoViewMode)
        {
            usedPhotoViewMode = f_photoViewMode.GetValue<int>(_core);
            var sprite = photoDef.GetBigPhotoImage(usedPhotoViewMode);

            while (sprite == null && usedPhotoViewMode != 0)
            {
                usedPhotoViewMode--;
                sprite = photoDef.GetBigPhotoImage(usedPhotoViewMode);
            }

            return sprite;
        }

        private void UpdateViewModeButtons()
        {
            var photoDef = f_bigPhotoDefinition.GetValue<PhotoDefinition>(_core);

            if (photoDef == null)
            {
                return;
            }

            GetBigPhotoSprite(photoDef, out var photoViewMode);
            UpdateViewModeButtons(photoViewMode, photoDef);
        }

        private void UpdateViewModeButtons(int photoViewMode, PhotoDefinition photoDef)
        {
            if (photoDef == null)
            {
                return;
            }

            var index = 0;
            foreach (var button in _core.viewModeButtons)
            {
                if (index == photoViewMode || photoDef.GetBigPhotoImage(index) == null)
                {
                    button.Disable();
                }
                else
                {
                    button.Enable();
                }

                index++;
            }
        }

        internal void OnCloseButtonPressed()
        {
            if (f_singlePhoto.GetValue<bool>(_core)
                && f_nextPhotos.GetValue<List<PhotoDefinition>>(_core).Count <= 0)
            {
                var mat = _bg_image.material;
                if (_bg_image.enabled && mat != null && mat.HasProperty("_BlurSize"))
                {
                    DOTween.To(
                        () => mat.GetFloat("_BlurSize"),
                        x => mat.SetFloat("_BlurSize", x),
                        0f,
                        0.5f
                    );
                }
            }
        }
    }
}
