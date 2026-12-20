using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Hp2BaseMod;
using Hp2BaseMod.Ui;
using UnityEngine;

namespace Hp2BaseModTweaks.CellphoneApps
{
    [UiHandler(typeof(UiCellphoneAppGifts))]
    public partial class UiCellphoneAppGiftsUiHandler : GiftsAppUiHandler
    {
        private const int SLOTS_PER_PAGE = 35;
        private const float PAGE_VERTICAL_OFFSET = 24f;

        private static readonly AccessTools.FieldRef<UiCellphoneInventorySlot, PlayerFileInventorySlot> PlayerFileSlotRef
            = AccessTools.FieldRefAccess<UiCellphoneInventorySlot, PlayerFileInventorySlot>("_playerFileInventorySlot");

        private Hp2ButtonWrapper _previousPage;
        private Hp2ButtonWrapper _nextPage;

        private int _currentPage;
        private int _pageMax;
        private int _slotCount;
        private (UiCellphoneInventorySlot Slot, int BaseIndex)[] _playerSlots = Array.Empty<(UiCellphoneInventorySlot, int)>();

        public override void PreStart(UiCellphoneAppGifts app)
        {
            _slotCount = Math.Max(1, ModInterface.State.InventorySlotCount);
            _pageMax = (_slotCount - 1) / SLOTS_PER_PAGE;

            _playerSlots = app.inventorySlots
                .Where(x => x != null && x.sideIndex == 0)
                .Select(x => (Slot: x, BaseIndex: x.slotIndex))
                .ToArray();

            if (_pageMax <= 0)
            {
                return;
            }

            // Move girl heads and girl inventory slots on the left and right down slightly to make room for page arrows.
            var offset = new Vector3(0f, -PAGE_VERTICAL_OFFSET, 0f);
            var movedTransforms = new HashSet<Transform>();

            void MoveOnce(Transform t)
            {
                if (t == null) return;
                for (var p = t; p != null; p = p.parent)
                {
                    if (movedTransforms.Contains(p)) return;
                }

                t.localPosition += offset;
                movedTransforms.Add(t);
            }

            MoveOnce(app.canvasGroupLeft != null ? app.canvasGroupLeft.transform : null);
            MoveOnce(app.canvasGroupRight != null ? app.canvasGroupRight.transform : null);
            MoveOnce(app.girlHeadLeft != null ? app.girlHeadLeft.transform : null);
            MoveOnce(app.girlHeadRight != null ? app.girlHeadRight.transform : null);

            foreach (var slot in app.inventorySlots)
            {
                if (slot != null && slot.sideIndex != 0)
                {
                    MoveOnce(slot.transform);
                }
            }

            var cellphoneButtonPressedKlip = new AudioKlip()
            {
                clip = ModInterface.Assets.GetInternalAsset<AudioClip>(Common.Sfx_PhoneAppButtonPressed),
                volume = 1f
            };

            _previousPage = Hp2ButtonWrapper.MakeCellphoneButton("PreviousPage",
                ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_AppSettingArrowLeft),
                ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_AppSettingArrowLeftOver),
                cellphoneButtonPressedKlip);

            _previousPage.GameObject.transform.SetParent(app.transform, false);
            _previousPage.RectTransform.anchoredPosition = new Vector2(30, -30);
            _previousPage.ButtonBehavior.ButtonPressedEvent += _ =>
            {
                _currentPage = Math.Max(0, _currentPage - 1);
                RefreshPage(rebindSlots: true);
            };

            _nextPage = Hp2ButtonWrapper.MakeCellphoneButton("NextPage",
                ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_AppSettingArrowRight),
                ModInterface.Assets.GetInternalAsset<Sprite>(Common.Ui_AppSettingArrowRightOver),
                cellphoneButtonPressedKlip);

            _nextPage.GameObject.transform.SetParent(app.transform, false);
            _nextPage.RectTransform.anchoredPosition = new Vector2(1024, -30);
            _nextPage.ButtonBehavior.ButtonPressedEvent += _ =>
            {
                _currentPage = Math.Min(_pageMax, _currentPage + 1);
                RefreshPage(rebindSlots: true);
            };
        }

        public override void Start(UiCellphoneAppGifts app)
        {
            RefreshPage(rebindSlots: false);
        }

        public override void Refresh(UiCellphoneAppGifts app)
        {
            RefreshPage(rebindSlots: false);
        }

        public override void Destroy(UiCellphoneAppGifts app)
        {
            _previousPage?.Destroy();
            _nextPage?.Destroy();
        }

        private void RefreshPage(bool rebindSlots)
        {
            var pageOffset = _currentPage * SLOTS_PER_PAGE;

            foreach (var (slot, baseIndex) in _playerSlots)
            {
                var targetIndex = pageOffset + baseIndex;
                var inRange = targetIndex < _slotCount;

                slot.gameObject.SetActive(inRange);

                if (!inRange)
                {
                    continue;
                }

                if (rebindSlots || slot.slotIndex != targetIndex)
                {
                    slot.slotIndex = targetIndex;
                    var pfSlot = Game.Persistence.playerFile.GetPlayerFileInventorySlot(targetIndex);
                    PlayerFileSlotRef(slot) = pfSlot;
                    if (pfSlot != null)
                    {
                        slot.dragBehavior.Populate(new Draggable(pfSlot, null));
                    }
                    slot.Refresh();
                }
            }

            if (_pageMax <= 0)
            {
                return;
            }

            if (_currentPage <= 0)
            {
                _currentPage = 0;
                _previousPage.ButtonBehavior.Disable();
            }
            else
            {
                _previousPage.ButtonBehavior.Enable();
            }

            if (_currentPage >= _pageMax)
            {
                _currentPage = _pageMax;
                _nextPage.ButtonBehavior.Disable();
            }
            else
            {
                _nextPage.ButtonBehavior.Enable();
            }
        }
    }
}
