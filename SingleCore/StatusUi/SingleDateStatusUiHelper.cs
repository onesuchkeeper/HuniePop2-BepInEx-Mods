using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Hp2BaseMod;
using Hp2BaseMod.Extension;
using UnityEngine;
using UnityEngine.UI;

namespace SingleCore;

/// <summary>
/// Builds and reversibly restores the single-date status bar layout (half-circle heart ring,
/// portrait backdrop, animated charm, centered baggage slots, aligned sentiment roller)
/// on <see cref="UiCellphoneAppStatus"/> for either right-girl or left-girl solo dates.
/// </summary>
public sealed class SingleDateStatusUiHelper
{
    private const float HEART_DIST = 96f;
    private static readonly Vector3 HEART_SIZE = new(100f, 100f, 1f);
    private static readonly Vector2 CHARM_SIZE = new(220f, 220f);

    /// <summary>
    /// Gets whether the single-date layout is currently applied.
    /// </summary>
    public bool IsApplied => _applied;

    private UiCellphoneAppStatus _app;
    private bool _applied;
    private bool _activeOnRight;

    private Vector2 _origLeftSentimentPos;
    private Vector2 _origRightSentimentPos;
    private Vector2 _origLeftPortraitPos;
    private Vector2 _origRightPortraitPos;
    private Vector3[] _origLeftBaggagePositions;
    private Vector3[] _origRightBaggagePositions;

    private GameObject _charmBgGo;
    private GameObject _charmGo;
    private RectTransform _charmTransform;
    private RelativeId _girlId;
    private readonly List<GameObject> _heartObjects = new();
    private readonly List<Sequence> _heartSequences = new();
    private Sequence _charmSequence;
    private SharedCharmAnimationContext _charmContext;

    /// <summary>
    /// Applies the solo-date layout to <paramref name="app"/>.
    /// </summary>
    public void Apply(
        UiCellphoneAppStatus app,
        bool activeGirlOnRight,
        RelativeId girlId,
        int relationshipLevel,
        int maxRelationshipLevel,
        bool isBonusRound,
        bool hideStamina,
        Sprite charmSpriteOverride = null)
    {
        if (app == null || _applied) return;

        _app = app;
        _applied = true;
        _activeOnRight = activeGirlOnRight;
        _girlId = girlId;

        var canvasRect = _app.GetComponent<RectTransform>();
        var leftSentimentRect = _app.sentimentRollerLeft.GetComponent<RectTransform>();
        var rightSentimentRect = _app.sentimentRollerRight.GetComponent<RectTransform>();
        var leftPassionRect = _app.passionRollerLeft.GetComponent<RectTransform>();
        var rightPassionRect = _app.passionRollerRight.GetComponent<RectTransform>();
        var leftPortraitRect = _app.statusPortraitLeft.GetComponent<RectTransform>();
        var rightPortraitRect = _app.statusPortraitRight.GetComponent<RectTransform>();
        var leftStaminaRect = _app.staminaMeterLeft.GetComponent<RectTransform>();
        var rightStaminaRect = _app.staminaMeterRight.GetComponent<RectTransform>();

        _origLeftSentimentPos = leftSentimentRect.anchoredPosition;
        _origRightSentimentPos = rightSentimentRect.anchoredPosition;
        _origLeftPortraitPos = leftPortraitRect.anchoredPosition;
        _origRightPortraitPos = rightPortraitRect.anchoredPosition;
        _origLeftBaggagePositions = _app.baggageSlotsLeft.Select(x => x.GetComponent<RectTransform>().position).ToArray();
        _origRightBaggagePositions = _app.baggageSlotsRight.Select(x => x.GetComponent<RectTransform>().position).ToArray();

        if (_activeOnRight)
        {
            var leftReversed = _app.baggageSlotsLeft.Reverse().ToArray();
            for (var i = 0; i < _app.baggageSlotsRight.Length && i < leftReversed.Length; i++)
            {
                var rRect = _app.baggageSlotsRight[i].GetComponent<RectTransform>();
                var lRect = leftReversed[i].GetComponent<RectTransform>();
                rRect.position = (lRect.position + rRect.position) * 0.5f;
            }

            rightSentimentRect.anchoredPosition = leftPassionRect.anchoredPosition;
            if (hideStamina)
            {
                _app.staminaMeterRight.gameObject.SetActive(false);
                rightPortraitRect.anchoredPosition -= new Vector2(rightStaminaRect.sizeDelta.x * 0.5f, 0f);
            }

            _app.canvasGroupLeft.gameObject.SetActive(false);
            _app.statusPortraitLeft.gameObject.SetActive(false);
            _app.relationshipSlot.gameObject.SetActive(false);
        }
        else
        {
            var rightReversed = _app.baggageSlotsRight.Reverse().ToArray();
            for (var i = 0; i < _app.baggageSlotsLeft.Length && i < rightReversed.Length; i++)
            {
                var lRect = _app.baggageSlotsLeft[i].GetComponent<RectTransform>();
                var rRect = rightReversed[i].GetComponent<RectTransform>();
                lRect.position = (lRect.position + rRect.position) * 0.5f;
            }

            leftSentimentRect.anchoredPosition = rightPassionRect.anchoredPosition;
            if (hideStamina)
            {
                _app.staminaMeterLeft.gameObject.SetActive(false);
                leftPortraitRect.anchoredPosition += new Vector2(leftStaminaRect.sizeDelta.x * 0.5f, 0f);
            }

            _app.canvasGroupRight.gameObject.SetActive(false);
            _app.statusPortraitRight.gameObject.SetActive(false);
            _app.relationshipSlot.gameObject.SetActive(false);
        }

        // Position charm and heart arc where the inactive girl's portrait sat.
        var inactivePortraitRect = _activeOnRight ? leftPortraitRect : rightPortraitRect;
        var activePortrait = _activeOnRight ? _app.statusPortraitRight : _app.statusPortraitLeft;
        var sideShift = _activeOnRight ? 37.5f : -37.5f;
        var heartOffset = new Vector2(sideShift, -4f);
        var charmOffset = new Vector2(sideShift, -140f);

        var portraitImage = activePortrait.buttonBehavior?.GetImage();
        if (portraitImage != null)
        {
            _charmBgGo = new GameObject("SingleCore_CharmBG", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _charmBgGo.layer = canvasRect.gameObject.layer;
            var bgRect = _charmBgGo.GetComponent<RectTransform>();
            bgRect.SetParent(canvasRect, false);
            bgRect.sizeDelta = portraitImage.rectTransform.sizeDelta;
            bgRect.anchoredPosition = inactivePortraitRect.anchoredPosition + new Vector2(sideShift, 0f);
            var bgImg = _charmBgGo.GetComponent<Image>();
            bgImg.sprite = portraitImage.sprite;
            bgImg.raycastTarget = false;
        }

        var maxLevels = Math.Max(1, maxRelationshipLevel);
        var clampedLevel = Mathf.Clamp(relationshipLevel, 0, maxLevels);
        var radAllotment = Mathf.PI / maxLevels;
        var pauseDef = _app.relationshipSlot.pauseDefinition;

        if (isBonusRound && _app.relationshipSlot.hornyIcon != null)
        {
            for (var i = 0; i < maxLevels; i++)
            {
                MakeHeart(_app.relationshipSlot.hornyIcon, i, radAllotment, pauseDef, inactivePortraitRect, heartOffset);
            }
        }
        else if (clampedLevel >= maxLevels)
        {
            var icon = _app.relationshipSlot.relationshipIcons[3];
            for (var i = 0; i < maxLevels; i++)
            {
                MakeHeart(icon, i, radAllotment, pauseDef, inactivePortraitRect, heartOffset);
            }
        }
        else
        {
            var emptyIcon = _app.relationshipSlot.relationshipIcons[0];
            var filledIcon = _app.relationshipSlot.relationshipIcons[2];
            for (var i = 0; i < maxLevels - clampedLevel; i++)
            {
                MakeHeart(emptyIcon, i, radAllotment, pauseDef, inactivePortraitRect, heartOffset);
            }

            for (var i = maxLevels - clampedLevel; i < maxLevels; i++)
            {
                MakeHeart(filledIcon, i, radAllotment, pauseDef, inactivePortraitRect, heartOffset);
            }
        }

        var charmSprite = charmSpriteOverride ?? SingleGirlCharmCache.GetCharmSprite(_girlId);
        if (charmSprite != null)
        {
            _charmGo = new GameObject("SingleCore_Charm", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _charmGo.layer = canvasRect.gameObject.layer;
            _charmTransform = _charmGo.GetComponent<RectTransform>();
            _charmTransform.sizeDelta = CHARM_SIZE;
            _charmTransform.SetParent(canvasRect, false);
            _charmTransform.anchoredPosition = inactivePortraitRect.anchoredPosition + charmOffset;
            _charmTransform.pivot = new Vector2(0.5f, 0f);
            var charmImg = _charmGo.GetComponent<Image>();
            charmImg.sprite = charmSprite;
            charmImg.preserveAspect = true;
            charmImg.raycastTarget = false;

            PlayNextCharmSequence();
        }
    }

    /// <summary>
    /// Starts the next randomized idle charm animation sequence.
    /// </summary>
    public void PlayNextCharmSequence()
    {
        if (_charmTransform == null || _app == null) return;

        if (_charmSequence != null)
        {
            Game.Manager?.Time?.KillTween(_charmSequence);
        }
        else
        {
            _charmContext = new SharedCharmAnimationContext
            {
                Dir = _activeOnRight ? 1f : -1f,
                GirlId = _girlId,
                Transform = _charmTransform
            };
        }

        _charmSequence = SharedCharmAnimationRegistry.Global.CreateSequence(_charmContext, 15f);
        _charmSequence.OnComplete(PlayNextCharmSequence);
        _charmSequence.Append(_charmTransform.DOLocalJump(_charmTransform.localPosition, 20f, 2, 3f).SetEase(Ease.OutBounce));
        _charmSequence.Join(_charmTransform.DOScaleX(_charmContext.Dir, 1.5f).SetEase(Ease.InOutElastic));
        _charmSequence.Join(_charmTransform.DOScaleY(1f, 1.5f).SetEase(Ease.InOutElastic));
        _charmSequence.AppendInterval(1f);

        Game.Manager?.Time?.Play(_charmSequence, _app.relationshipSlot.pauseDefinition, 0f);
    }

    /// <summary>
    /// Kills active heart and charm animations without destroying layout objects.
    /// </summary>
    public void CleanupAnimations()
    {
        for (var i = 0; i < _heartSequences.Count; i++)
        {
            Game.Manager?.Time?.KillTween(_heartSequences[i], false, false);
        }
        _heartSequences.Clear();

        if (_charmSequence != null)
        {
            Game.Manager?.Time?.KillTween(_charmSequence, false, false);
            _charmSequence = null;
        }
    }

    /// <summary>
    /// Destroys spawned solo-date UI elements and restores the original status app layout.
    /// </summary>
    public void Restore()
    {
        CleanupAnimations();

        for (var i = 0; i < _heartObjects.Count; i++)
        {
            if (_heartObjects[i] != null) UnityEngine.Object.Destroy(_heartObjects[i]);
        }
        _heartObjects.Clear();

        if (_charmGo != null) UnityEngine.Object.Destroy(_charmGo);
        _charmGo = null;
        _charmTransform = null;

        if (_charmBgGo != null) UnityEngine.Object.Destroy(_charmBgGo);
        _charmBgGo = null;

        if (!_applied || _app == null)
        {
            _applied = false;
            return;
        }

        _applied = false;

        _app.sentimentRollerLeft.GetComponent<RectTransform>().anchoredPosition = _origLeftSentimentPos;
        _app.sentimentRollerRight.GetComponent<RectTransform>().anchoredPosition = _origRightSentimentPos;
        _app.statusPortraitLeft.GetComponent<RectTransform>().anchoredPosition = _origLeftPortraitPos;
        _app.statusPortraitRight.GetComponent<RectTransform>().anchoredPosition = _origRightPortraitPos;

        if (_origLeftBaggagePositions != null)
        {
            for (var i = 0; i < _app.baggageSlotsLeft.Length && i < _origLeftBaggagePositions.Length; i++)
            {
                _app.baggageSlotsLeft[i].GetComponent<RectTransform>().position = _origLeftBaggagePositions[i];
            }
        }

        if (_origRightBaggagePositions != null)
        {
            for (var i = 0; i < _app.baggageSlotsRight.Length && i < _origRightBaggagePositions.Length; i++)
            {
                _app.baggageSlotsRight[i].GetComponent<RectTransform>().position = _origRightBaggagePositions[i];
            }
        }

        _app.staminaMeterLeft.gameObject.SetActive(true);
        _app.staminaMeterRight.gameObject.SetActive(true);
        _app.canvasGroupLeft.gameObject.SetActive(true);
        _app.canvasGroupRight.gameObject.SetActive(true);
        _app.statusPortraitLeft.gameObject.SetActive(true);
        _app.statusPortraitRight.gameObject.SetActive(true);
        _app.relationshipSlot.gameObject.SetActive(true);
    }

    private void MakeHeart(
        Sprite sprite,
        int index,
        float radAllotment,
        PauseDefinition pauseDef,
        RectTransform parentRect,
        Vector2 heartOffset)
    {
        var heartGo = new GameObject($"SingleCore_Heart_{index}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        heartGo.layer = parentRect.gameObject.layer;
        var rt = heartGo.GetComponent<RectTransform>();
        rt.sizeDelta = HEART_SIZE;
        var img = heartGo.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;

        rt.SetParent(parentRect.parent, false);
        var rads = radAllotment * (index + 0.5f);
        rt.anchoredPosition = parentRect.anchoredPosition
            + heartOffset
            + new Vector2(Mathf.Cos(rads), Mathf.Sin(rads)) * HEART_DIST;

        _heartObjects.Add(heartGo);

        var seq = DOTween.Sequence().SetLoops(-1, LoopType.Restart);
        _heartSequences.Add(seq);
        seq.Append(rt.DOLocalMoveY(rt.localPosition.y + 8f, 0.7f).SetEase(Ease.InOutSine));
        seq.Append(rt.DOLocalMoveY(rt.localPosition.y, 2.5f).SetEase(Ease.OutElastic));
        seq.AppendInterval(3f);

        Game.Manager?.Time?.Play(seq, pauseDef, 0.8f * index);
    }
}
