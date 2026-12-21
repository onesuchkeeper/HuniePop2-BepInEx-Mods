using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DataLoader.Cutscenes.Ui;
using Hp2BaseMod;
using Hp2BaseMod.ModGameData;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DataLoader.Ui;

/// <summary>
/// Standalone, reusable doll portrait preview decoupled from <see cref="UiDoll"/> and <c>Game.Session</c>.
/// Renders layered <see cref="GirlDefinition"/> / <see cref="GirlBodySubDefinition"/> parts,
/// expressions, phoneme mouth shapes, and a speech bubble.
/// </summary>
public class DollPreviewView
{
    private static readonly string[] PhonemeGroups =
    {
        "a,e,i,l",
        "b,m,p",
        "o,q,u,w",
        "f,v",
        "c,d,g,h,j,k,n,r,s,t,x,y,z"
    };

    // Tweak these constants to adjust where dolls appear in Normal Scale (1:1) mode.
    public const float NormalScaleOffsetX = -710f;
    public const float NormalScaleOffsetY = -520f;

    private const float ReferenceRightEdgeX = 920f;
    private static readonly Vector2 ReferenceFrameSize = new(960f, 1080f);

    private static readonly FieldInfo UiDollGirlDefField =
        typeof(UiDoll).GetField("_girlDefinition", BindingFlags.Instance | BindingFlags.NonPublic);

    // Match UiDoll.PHONEME_SPECIAL_CHARS: only these characters preserve the previous mouth shape.
    // Pauses ('▸'), spaces, and punctuation fall through to ResetMouth() (neutral closed mouth).
    private static readonly HashSet<char> PhonemeSkipChars = new() { '[', ']', '\'', '-' };

    private readonly Dictionary<char, int> _letterMouths = new();
    private readonly Dictionary<Image, GirlPartSubDefinition> _loadedParts = new();
    private readonly List<GirlDefinition> _girls = new();
    private readonly List<GirlBodySubDefinition> _bodies = new();
    private readonly List<Image> _partSpecials = new();
    private readonly List<Image> _coreLayers = new();

    private GameObject _root;
    private GameObject _hdrRow;
    private RectTransform _stageRt;
    private RectTransform _mirrorRt;
    private RectTransform _animRt;
    private RectTransform _partsRt;
    private RectTransform _specialEffectContainer;
    private StageAutoScaler _fitter;
    private StageDragHandler _dragHandler;
    private Dropdown _girlDropdown;
    private GameObject _bodyRow;
    private Dropdown _bodyDropdown;
    private GameObject _speechBubble;
    private Text _speechText;
    private GameObject _dialogOptionsPanel;
    private RectTransform _dialogOptionsContent;

    private GameObject _proxyDollGo;
    private UiDoll _proxyDoll;
    private GirlDefinition _proxyGirlDef;
    private UiDollSpecialEffect _activeSpecialEffect;
    private bool _hasSpecialEffectOverride;
    private UiDollSpecialEffect _specialEffectOverridePrefab;
    private bool _useGameScale;
    private bool _eyesGlowing;
    private int _currentExpressionIndex = -1;

    private Image _partBackhair;
    private Image _partBody;
    private Image _partNipples;
    private Image _partOutfit;
    private Image _partMouth;
    private Image _partBlushLight;
    private Image _partBlushHeavy;
    private Image _partEyes;
    private Image _partBlink;
    private Image _partFronthair;
    private Image _partEyebrows;

    public GirlDefinition CurrentGirl { get; private set; }
    public GirlBodySubDefinition CurrentBody { get; private set; }
    public int CurrentHairstyleIndex { get; private set; }
    public int CurrentOutfitIndex { get; private set; }
    public bool Mirrored { get; private set; }
    public bool EyesGlowing => _eyesGlowing;
    public bool UseGameScale => _useGameScale;
    public float StageScale => _stageRt != null ? _stageRt.localScale.x : 1f;
    public float BodyScale => _partsRt != null ? _partsRt.localScale.x : 1f;
    public IReadOnlyList<GirlDefinition> Girls => _girls;
    public IReadOnlyList<GirlBodySubDefinition> Bodies => _bodies;
    public IReadOnlyList<GirlPartSubDefinition> Parts => ActiveParts;
    public IReadOnlyList<GirlExpressionSubDefinition> Expressions => ActiveExpressions;
    public IReadOnlyList<GirlHairstyleSubDefinition> Hairstyles => ActiveHairstyles;
    public IReadOnlyList<GirlOutfitSubDefinition> Outfits => ActiveOutfits;

    private GirlExpressionSubDefinition _currentExpression;
    private bool _eyesClosed;
    private bool _showSelectors = true;

    public GameObject Root => _root;

    private IReadOnlyList<GirlPartSubDefinition> ActiveParts =>
        CurrentBody != null && CurrentBody.Parts != null && CurrentBody.Parts.Count > 0
            ? CurrentBody.Parts
            : CurrentGirl?.parts;

    private IReadOnlyList<GirlExpressionSubDefinition> ActiveExpressions =>
        CurrentBody != null && CurrentBody.Expressions != null && CurrentBody.Expressions.Count > 0
            ? CurrentBody.Expressions
            : CurrentGirl?.expressions;

    private IReadOnlyList<GirlHairstyleSubDefinition> ActiveHairstyles =>
        CurrentBody != null && CurrentBody.Hairstyles != null && CurrentBody.Hairstyles.Count > 0
            ? CurrentBody.Hairstyles
            : CurrentGirl?.hairstyles;

    private IReadOnlyList<GirlOutfitSubDefinition> ActiveOutfits =>
        CurrentBody != null && CurrentBody.Outfits != null && CurrentBody.Outfits.Count > 0
            ? CurrentBody.Outfits
            : CurrentGirl?.outfits;

    private IReadOnlyList<GirlSpecialPartSubDefinition> ActiveSpecialParts =>
        CurrentBody != null && CurrentBody.SpecialParts != null && CurrentBody.SpecialParts.Count > 0
            ? CurrentBody.SpecialParts
            : CurrentGirl?.specialParts;

    private int PartIndexBody => CurrentBody != null ? CurrentBody.PartIndexBody : (CurrentGirl?.partIndexBody ?? -1);
    private int PartIndexNipples => CurrentBody != null ? CurrentBody.PartIndexNipples : (CurrentGirl?.partIndexNipples ?? -1);
    private int PartIndexBlink => CurrentBody != null ? CurrentBody.PartIndexBlink : (CurrentGirl?.partIndexBlink ?? -1);
    private int PartIndexMouthNeutral => CurrentBody != null ? CurrentBody.PartIndexMouthNeutral : (CurrentGirl?.partIndexMouthNeutral ?? -1);
    private IReadOnlyList<int> PartIndexesPhonemes => CurrentBody != null ? CurrentBody.PartIndexesPhonemes : CurrentGirl?.partIndexesPhonemes;
    private int DefaultExpressionIndex => CurrentBody != null ? CurrentBody.DefaultExpressionIndex : (CurrentGirl?.defaultExpressionIndex ?? -1);
    private int DefaultHairstyleIndex => CurrentBody != null ? CurrentBody.DefaultHairstyleIndex : (CurrentGirl?.defaultHairstyleIndex ?? 0);
    private int DefaultOutfitIndex => CurrentBody != null ? CurrentBody.DefaultOutfitIndex : (CurrentGirl?.defaultOutfitIndex ?? 0);

    public void BuildUi(Transform parent, bool showSelectors = true)
    {
        _showSelectors = showSelectors;
        _root = UiFactory.CreatePanel("DollPreviewPanel", parent, UiFactory.BgPanel);
        var rootLe = _root.AddComponent<LayoutElement>();
        rootLe.minHeight = 0f;
        rootLe.preferredHeight = 0f;
        rootLe.flexibleHeight = 1f;

        var vlg = _root.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 6, 6);
        vlg.spacing = 4;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Header + Girl Selector
        _hdrRow = new GameObject("Header", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        _hdrRow.transform.SetParent(_root.transform, false);
        var hdrLe = _hdrRow.AddComponent<LayoutElement>();
        hdrLe.minHeight = 26f;
        hdrLe.preferredHeight = 26f;
        hdrLe.flexibleHeight = 0f;

        var hHlg = _hdrRow.GetComponent<HorizontalLayoutGroup>();
        hHlg.spacing = 6;
        hHlg.childControlWidth = true;
        hHlg.childControlHeight = true;
        hHlg.childForceExpandWidth = false;

        UiFactory.CreateText("Title", _hdrRow.transform, "Doll", 13, TextAnchor.MiddleLeft, UiFactory.TextPrimary, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 36f;

        _girls.Clear();
        var loadedGirls = Game.Data?.Girls?.GetAll();
        var girlNames = new List<string>();
        if (loadedGirls != null)
        {
            foreach (var g in loadedGirls)
            {
                if (g == null) continue;
                _girls.Add(g);
                girlNames.Add(string.IsNullOrWhiteSpace(g.girlName) ? $"Girl {g.id}" : g.girlName);
            }
        }
        if (girlNames.Count == 0) girlNames.Add("(No Girls)");

        _girlDropdown = UiFactory.CreateDropdown("GirlDd", _hdrRow.transform, girlNames, 0, idx =>
        {
            if (idx >= 0 && idx < _girls.Count)
            {
                SetGirl(_girls[idx]);
            }
        }, 26f);
        _girlDropdown.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        _hdrRow.SetActive(showSelectors);

        // Body Selector (only visible when the selected character has multiple bodies and selectors are shown)
        _bodyRow = new GameObject("BodyRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        _bodyRow.transform.SetParent(_root.transform, false);
        var bodyLe = _bodyRow.AddComponent<LayoutElement>();
        bodyLe.minHeight = 24f;
        bodyLe.preferredHeight = 24f;
        bodyLe.flexibleHeight = 0f;

        var bHlg = _bodyRow.GetComponent<HorizontalLayoutGroup>();
        bHlg.spacing = 6;
        bHlg.childControlWidth = true;
        bHlg.childControlHeight = true;
        bHlg.childForceExpandWidth = false;

        UiFactory.CreateText("BodyLbl", _bodyRow.transform, "Body", 12, TextAnchor.MiddleLeft, UiFactory.TextMuted)
            .gameObject.AddComponent<LayoutElement>().preferredWidth = 36f;

        _bodyDropdown = UiFactory.CreateDropdown("BodyDd", _bodyRow.transform, new[] { "(Default)" }, 0, idx =>
        {
            if (idx >= 0 && idx < _bodies.Count)
            {
                SetBody(_bodies[idx]);
            }
        }, 24f);
        _bodyDropdown.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        _bodyRow.SetActive(false);

        // Clipped Doll Stage
        var viewport = UiFactory.CreatePanel("DollStageViewport", _root.transform, UiFactory.BgInput);
        viewport.AddComponent<RectMask2D>();
        var vpLe = viewport.AddComponent<LayoutElement>();
        vpLe.minHeight = 0f;
        vpLe.preferredHeight = 0f;
        vpLe.flexibleHeight = 1f;

        _dragHandler = viewport.AddComponent<StageDragHandler>();
        _dragHandler.Preview = this;

        var stageGo = new GameObject("DollStage", typeof(RectTransform));
        stageGo.transform.SetParent(viewport.transform, false);
        _stageRt = stageGo.GetComponent<RectTransform>();
        _stageRt.anchorMin = new Vector2(0.5f, 0.5f);
        _stageRt.anchorMax = new Vector2(0.5f, 0.5f);
        _stageRt.pivot = new Vector2(0.5f, 0.5f);
        _stageRt.sizeDelta = Vector2.zero;
        _stageRt.anchoredPosition = Vector2.zero;
        _stageRt.localScale = Vector3.one;

        var mirrorGo = new GameObject("MirrorLayer", typeof(RectTransform));
        mirrorGo.transform.SetParent(_stageRt, false);
        _mirrorRt = mirrorGo.GetComponent<RectTransform>();
        _mirrorRt.anchorMin = new Vector2(0.5f, 0.5f);
        _mirrorRt.anchorMax = new Vector2(0.5f, 0.5f);
        _mirrorRt.pivot = new Vector2(0.5f, 0.5f);
        _mirrorRt.sizeDelta = Vector2.zero;
        _mirrorRt.anchoredPosition = Vector2.zero;
        _mirrorRt.localScale = Vector3.one;

        var fxGo = new GameObject("SpecialEffectContainer", typeof(RectTransform));
        fxGo.transform.SetParent(_mirrorRt, false);
        _specialEffectContainer = fxGo.GetComponent<RectTransform>();
        _specialEffectContainer.anchorMin = new Vector2(0.5f, 0.5f);
        _specialEffectContainer.anchorMax = new Vector2(0.5f, 0.5f);
        _specialEffectContainer.pivot = new Vector2(0.5f, 0.5f);
        _specialEffectContainer.sizeDelta = Vector2.zero;
        _specialEffectContainer.anchoredPosition = Vector2.zero;

        var animGo = new GameObject("AnimLayer", typeof(RectTransform));
        animGo.transform.SetParent(_mirrorRt, false);
        _animRt = animGo.GetComponent<RectTransform>();
        _animRt.anchorMin = new Vector2(0.5f, 0.5f);
        _animRt.anchorMax = new Vector2(0.5f, 0.5f);
        _animRt.pivot = new Vector2(0.5f, 0.5f);
        _animRt.sizeDelta = Vector2.zero;
        _animRt.anchoredPosition = Vector2.zero;
        _animRt.localScale = Vector3.one;

        var partsGo = new GameObject("PartsLayer", typeof(RectTransform));
        partsGo.transform.SetParent(_animRt, false);
        _partsRt = partsGo.GetComponent<RectTransform>();
        _partsRt.anchorMin = new Vector2(0.5f, 0.5f);
        _partsRt.anchorMax = new Vector2(0.5f, 0.5f);
        _partsRt.pivot = new Vector2(0.5f, 0.5f);
        _partsRt.sizeDelta = Vector2.zero;
        _partsRt.anchoredPosition = Vector2.zero;
        _partsRt.localScale = Vector3.one;

        var cleaner = _root.AddComponent<CleanupHook>();
        cleaner.OnDestroyed = CleanupSpecialEffectAndProxy;

        _coreLayers.Clear();
        _partBackhair = CreateCoreLayer("Backhair");
        _partBody = CreateCoreLayer("Body");
        _partNipples = CreateCoreLayer("Nipples");
        _partOutfit = CreateCoreLayer("Outfit");
        _partMouth = CreateCoreLayer("Mouth");
        _partBlushLight = CreateCoreLayer("BlushLight");
        _partBlushHeavy = CreateCoreLayer("BlushHeavy");
        _partBlink = CreateCoreLayer("Blink");
        _partEyes = CreateCoreLayer("Eyes");
        _partFronthair = CreateCoreLayer("Fronthair");
        _partEyebrows = CreateCoreLayer("Eyebrows");
        _partBlushLight.gameObject.SetActive(false);
        _partBlushHeavy.gameObject.SetActive(false);

        // Auto-fit and center stage whenever viewport resizes or parts change
        _fitter = viewport.AddComponent<StageAutoScaler>();
        _fitter.Viewport = viewport.GetComponent<RectTransform>();
        _fitter.Stage = _stageRt;

        // Speech Bubble at the bottom of the viewport
        _speechBubble = UiFactory.CreatePanel("SpeechBubble", viewport.transform, new Color(0.06f, 0.07f, 0.10f, 0.90f));
        var sbRt = _speechBubble.GetComponent<RectTransform>();
        sbRt.anchorMin = new Vector2(0.03f, 0.02f);
        sbRt.anchorMax = new Vector2(0.97f, 0.02f);
        sbRt.pivot = new Vector2(0.5f, 0f);
        sbRt.sizeDelta = new Vector2(0f, 64f);
        sbRt.anchoredPosition = Vector2.zero;

        _speechText = UiFactory.CreateText("SpeechText", _speechBubble.transform, string.Empty, 12, TextAnchor.UpperLeft, Color.white);
        _speechText.raycastTarget = false;
        var stRt = _speechText.rectTransform;
        stRt.anchorMin = Vector2.zero;
        stRt.anchorMax = Vector2.one;
        stRt.offsetMin = new Vector2(6f, 4f);
        stRt.offsetMax = new Vector2(-6f, -4f);
        _speechBubble.SetActive(false);

        // Interactive Dialog Options Panel (for cutscene choice playback)
        _dialogOptionsPanel = UiFactory.CreatePanel("DialogOptionsPanel", viewport.transform, new Color(0.06f, 0.08f, 0.12f, 0.92f));
        var optRt = _dialogOptionsPanel.GetComponent<RectTransform>();
        optRt.anchorMin = new Vector2(0.06f, 0.22f);
        optRt.anchorMax = new Vector2(0.94f, 0.78f);
        optRt.offsetMin = Vector2.zero;
        optRt.offsetMax = Vector2.zero;
        var optVlg = _dialogOptionsPanel.AddComponent<VerticalLayoutGroup>();
        optVlg.padding = new RectOffset(8, 8, 8, 8);
        optVlg.spacing = 6;
        optVlg.childAlignment = TextAnchor.MiddleCenter;
        optVlg.childControlWidth = true;
        optVlg.childControlHeight = true;
        optVlg.childForceExpandWidth = true;
        optVlg.childForceExpandHeight = false;
        _dialogOptionsContent = _dialogOptionsPanel.GetComponent<RectTransform>();
        _dialogOptionsPanel.SetActive(false);

        if (_girls.Count > 0)
        {
            SetGirl(_girls[0]);
        }
    }

    public void ConfigurePartDrag(Action onDragBegin, Action<Vector2> onDragStageDelta)
    {
        if (_dragHandler == null) return;
        _dragHandler.OnDragBegin = onDragBegin;
        _dragHandler.OnDragStageDelta = onDragStageDelta;
    }

    public void SetHairstyle(int hairstyleIndex)
    {
        if (CurrentGirl == null) return;
        SetGirl(CurrentGirl, hairstyleIndex, CurrentOutfitIndex, Mirrored, CurrentBody);
    }

    public void SetOutfit(int outfitIndex)
    {
        if (CurrentGirl == null) return;
        SetGirl(CurrentGirl, CurrentHairstyleIndex, outfitIndex, Mirrored, CurrentBody);
    }

    public void SetMirrored(bool mirrored)
    {
        if (CurrentGirl == null) return;
        SetGirl(CurrentGirl, CurrentHairstyleIndex, CurrentOutfitIndex, mirrored, CurrentBody);
    }

    public void PreviewPart(int partIndex)
    {
        var parts = ActiveParts;
        if (parts == null || partIndex < 0 || partIndex >= parts.Count) return;

        // Re-apply base girl layers cleanly first so previous temporary part previews don't linger
        _partBlushLight.gameObject.SetActive(false);
        _partBlushHeavy.gameObject.SetActive(false);
        SetGirl(CurrentGirl, CurrentHairstyleIndex, CurrentOutfitIndex, Mirrored, CurrentBody);

        var part = parts[partIndex];
        if (part == null) return;

        Image targetLayer = part.partType switch
        {
            GirlPartType.BACKHAIR => _partBackhair,
            GirlPartType.BODY => _partBody,
            GirlPartType.NIPPLES => _partNipples,
            GirlPartType.OUTFIT => _partOutfit,
            GirlPartType.MOUTH or GirlPartType.MOUTHOPEN or GirlPartType.PHONEMES or GirlPartType.PHONEMESTEETH => _partMouth,
            GirlPartType.BLUSHLIGHT => _partBlushLight,
            GirlPartType.BLUSHHEAVY => _partBlushHeavy,
            GirlPartType.BLINK => _partBlink,
            GirlPartType.EYES or GirlPartType.EYESGLOW => _partEyes,
            GirlPartType.FRONTHAIR => _partFronthair,
            GirlPartType.EYEBROWS => _partEyebrows,
            _ => null
        };

        if (part.partType == GirlPartType.BLINK)
        {
            _partEyes.gameObject.SetActive(false);
            _partBlink.gameObject.SetActive(true);
        }
        else if (part.partType == GirlPartType.EYES || part.partType == GirlPartType.EYESGLOW)
        {
            _partBlink.gameObject.SetActive(false);
            _partEyes.gameObject.SetActive(true);
        }
        else if (targetLayer == null)
        {
            while (_partSpecials.Count == 0)
            {
                _partSpecials.Add(CreateLayer("Special_0", _partsRt != null ? _partsRt : _stageRt));
            }
            targetLayer = _partSpecials[0];
        }

        targetLayer.gameObject.SetActive(true);
        LoadPartDirect(targetLayer, part);
    }

    public void RefreshPartPositions()
    {
        foreach (var kv in _loadedParts)
        {
            if (kv.Key != null && kv.Value != null)
            {
                kv.Key.rectTransform.anchoredPosition = new Vector2(kv.Value.x, kv.Value.y);
            }
        }
    }

    public void RecenterView()
    {
        if (_fitter != null)
        {
            _fitter.SetBodyScale(CurrentBody != null ? CurrentBody.Scale : 1f);
        }
        RecalculateStageBounds();
    }

    public void SetUseGameScale(bool useGameScale)
    {
        _useGameScale = useGameScale;
        if (_fitter != null)
        {
            _fitter.SetUseGameScale(useGameScale);
        }
    }

    public void SetAlwaysCenter(bool alwaysCenter)
    {
        // Kept for API compatibility; preview now always respects ReferenceFrameSize & NormalScaleOffset.
    }

    public void SetEyesGlowing(bool eyesGlowing)
    {
        if (_eyesGlowing == eyesGlowing) return;
        _eyesGlowing = eyesGlowing;
        if (CurrentGirl != null)
        {
            SetExpression(_currentExpressionIndex, _eyesClosed);
        }
    }

    public void RefreshBodyScale()
    {
        var scale = CurrentBody != null && CurrentBody.Scale > 0.01f ? CurrentBody.Scale : 1f;
        if (_partsRt != null)
        {
            _partsRt.localScale = new Vector3(scale, scale, 1f);
        }
    }

    public void SetSpecialEffectOverride(UiDollSpecialEffect prefab, bool useOverride)
    {
        _hasSpecialEffectOverride = useOverride;
        _specialEffectOverridePrefab = prefab;
        RefreshSpecialEffect();
    }

    public void RefreshSpecialEffect()
    {
        ClearActiveSpecialEffect();
        if (_specialEffectContainer == null || CurrentGirl == null) return;

        var prefab = _hasSpecialEffectOverride
            ? _specialEffectOverridePrefab
            : (CurrentBody?.SpecialEffectPrefab ?? CurrentGirl.specialEffectPrefab);

        if (prefab == null) return;

        var hideSpecial = false;
        var hairstyles = ActiveHairstyles;
        if (hairstyles != null && CurrentHairstyleIndex >= 0 && CurrentHairstyleIndex < hairstyles.Count && hairstyles[CurrentHairstyleIndex] != null)
        {
            hideSpecial |= hairstyles[CurrentHairstyleIndex].hideSpecials || hairstyles[CurrentHairstyleIndex].GetExpansion().HideSpecial;
        }
        var outfits = ActiveOutfits;
        if (outfits != null && CurrentOutfitIndex >= 0 && CurrentOutfitIndex < outfits.Count && outfits[CurrentOutfitIndex] != null)
        {
            hideSpecial |= outfits[CurrentOutfitIndex].GetExpansion().HideSpecial;
        }

        EnsureProxyDoll();
        _proxyGirlDef.specialEffectOffset = ResolveSpecialEffectOffset(prefab);
        UiDollGirlDefField?.SetValue(_proxyDoll, _proxyGirlDef);
        _proxyDoll.mirrored = false;
        _proxyDoll.orientation = DollOrientationType.RIGHT;

        try
        {
            _activeSpecialEffect = UnityEngine.Object.Instantiate(prefab);
            _activeSpecialEffect.transform.SetParent(_specialEffectContainer, false);
            _activeSpecialEffect.Init(_proxyDoll);
            if (_activeSpecialEffect.rectTransform != null)
            {
                // Effects using 1920px right screen edge (FairyWings/GloWings) subtract offset.x from it;
                // align 1920 -> ReferenceRightEdgeX so BackPos/HeadPos land directly on the doll's partsLayer.
                var fxPos = _activeSpecialEffect.rectTransform.anchoredPosition;
                _activeSpecialEffect.rectTransform.anchoredPosition = fxPos.x > 1000f
                    ? new Vector2(ReferenceRightEdgeX + (fxPos.x - 1920f), fxPos.y)
                    : Vector2.zero;
            }
            _activeSpecialEffect.gameObject.SetActive(!hideSpecial || _hasSpecialEffectOverride);
        }
        catch (Exception ex)
        {
            ModInterface.Log.Warning($"DataLoader: Failed to preview special effect '{prefab.name}': {ex.Message}");
            ClearActiveSpecialEffect();
        }
    }

    public void UpdateSpecialEffectOffset()
    {
        if (_activeSpecialEffect == null || _proxyGirlDef == null) return;
        var prefab = _hasSpecialEffectOverride
            ? _specialEffectOverridePrefab
            : (CurrentBody?.SpecialEffectPrefab ?? CurrentGirl?.specialEffectPrefab);
        if (prefab != null)
        {
            _proxyGirlDef.specialEffectOffset = ResolveSpecialEffectOffset(prefab);
        }
    }

    private Vector2 ResolveSpecialEffectOffset(UiDollSpecialEffect prefab)
    {
        if (prefab == null) return Vector2.zero;
        if (prefab is UiDollSpecialEffectFairyWings)
        {
            return CurrentBody?.BackPos ?? CurrentGirl?.specialEffectOffset ?? Vector2.zero;
        }
        if (prefab is UiDollSpecialEffectGloWings)
        {
            return CurrentBody?.HeadPos ?? CurrentGirl?.specialEffectOffset ?? Vector2.zero;
        }
        if (prefab is IUiDollSpecialEffect customEffect && CurrentGirl != null)
        {
            return customEffect.GetSpecialEffectOffset(CurrentGirl);
        }
        return CurrentGirl?.specialEffectOffset ?? Vector2.zero;
    }

    private void EnsureProxyDoll()
    {
        if (_proxyGirlDef == null)
        {
            _proxyGirlDef = ScriptableObject.CreateInstance<GirlDefinition>();
        }

        if (_proxyDoll != null) return;

        // Keep inactive so UiDoll.Awake/Start never register into Game.Session.Dialog
        _proxyDollGo = new GameObject("SpecialEffectDollProxy", typeof(RectTransform));
        _proxyDollGo.transform.SetParent(_stageRt, false);
        _proxyDollGo.SetActive(false);

        _proxyDoll = _proxyDollGo.AddComponent<UiDoll>();
        _proxyDoll.enabled = false;
        _proxyDoll.rectTransform = _proxyDollGo.GetComponent<RectTransform>();
        _proxyDoll.animLayer = _animRt;

        var zeroLayer = _animRt;
        RectTransform MakeDummyLayer(string n)
        {
            var g = new GameObject(n, typeof(RectTransform));
            g.transform.SetParent(_proxyDollGo.transform, false);
            var r = g.GetComponent<RectTransform>();
            r.anchoredPosition = Vector2.zero;
            r.localScale = Vector3.one;
            return r;
        }

        _proxyDoll.shiftLayer = MakeDummyLayer("Shift");
        _proxyDoll.slideLayer = MakeDummyLayer("Slide");
        _proxyDoll.verticalLayer = MakeDummyLayer("Vertical");
        _proxyDoll.panLayer = MakeDummyLayer("Pan");
        _proxyDoll.reactLayer = MakeDummyLayer("React");
        _proxyDoll.breathLayer = MakeDummyLayer("Breath");
        _proxyDoll.breathLayer.localScale = Vector3.one;
    }

    private void ClearActiveSpecialEffect()
    {
        if (_activeSpecialEffect != null)
        {
            try { _activeSpecialEffect.Clear(); }
            catch { }
            UnityEngine.Object.Destroy(_activeSpecialEffect.gameObject);
            _activeSpecialEffect = null;
        }
        if (_animRt != null)
        {
            _animRt.anchoredPosition = Vector2.zero;
        }
    }

    private void CleanupSpecialEffectAndProxy()
    {
        ClearActiveSpecialEffect();
        if (_proxyGirlDef != null)
        {
            UnityEngine.Object.Destroy(_proxyGirlDef);
            _proxyGirlDef = null;
        }
    }

    public void SetBody(GirlBodySubDefinition body, int? hairstyleIndex = null, int? outfitIndex = null, bool mirrored = false)
    {
        if (CurrentGirl == null) return;
        SetGirl(CurrentGirl, hairstyleIndex, outfitIndex, mirrored, body);
    }

    public void SetGirl(GirlDefinition girl, int? hairstyleIndex = null, int? outfitIndex = null, bool mirrored = false, GirlBodySubDefinition bodyOverride = null)
    {
        if (girl == null) return;

        var resolvedBody = ResolveBody(girl, bodyOverride);
        var changed = CurrentGirl != girl || CurrentBody != resolvedBody || Mirrored != mirrored;

        CurrentGirl = girl;
        CurrentBody = resolvedBody;
        Mirrored = mirrored;

        if (_mirrorRt != null)
        {
            _mirrorRt.localScale = mirrored ? new Vector3(-1f, 1f, 1f) : Vector3.one;
            _mirrorRt.anchoredPosition = mirrored ? new Vector2(-2f * NormalScaleOffsetX, 0f) : Vector2.zero;
        }

        if (_girlDropdown != null)
        {
            var idx = _girls.IndexOf(girl);
            if (idx >= 0) _girlDropdown.SetValueWithoutNotify(idx);
        }

        RefreshBodySelector(girl, resolvedBody);

        if (changed)
        {
            ResetCoreLayerOrder();

            _letterMouths.Clear();
            var phonemes = PartIndexesPhonemes;
            if (phonemes != null)
            {
                for (int i = 0; i < Math.Min(PhonemeGroups.Length, phonemes.Count); i++)
                {
                    foreach (var letter in PhonemeGroups[i].Split(','))
                    {
                        if (letter.Length > 0)
                        {
                            _letterMouths[letter[0]] = phonemes[i];
                        }
                    }
                }
            }

            _partBody.gameObject.SetActive(true);
            _partNipples.gameObject.SetActive(true);
            _partEyes.gameObject.SetActive(true);
            _partBlink.gameObject.SetActive(false);
            _partBlushLight.gameObject.SetActive(false);
            _partBlushHeavy.gameObject.SetActive(false);

            LoadPart(_partBody, PartIndexBody);
            LoadPart(_partNipples, PartIndexNipples);
            LoadPart(_partBlink, PartIndexBlink);
        }

        var hairstyles = ActiveHairstyles;
        if (hairstyles != null && hairstyles.Count > 0)
        {
            var hIdx = Mathf.Clamp(hairstyleIndex ?? DefaultHairstyleIndex, 0, hairstyles.Count - 1);
            CurrentHairstyleIndex = hIdx;
            var hair = hairstyles[hIdx];
            if (hair != null)
            {
                LoadPart(_partBackhair, hair.partIndexBackhair);
                LoadPart(_partFronthair, hair.partIndexFronthair);
                LoadSpecialParts(hair.hideSpecials);
            }
            else
            {
                LoadPart(_partBackhair, -1);
                LoadPart(_partFronthair, -1);
                LoadSpecialParts(true);
            }
        }
        else
        {
            CurrentHairstyleIndex = 0;
            LoadPart(_partBackhair, -1);
            LoadPart(_partFronthair, -1);
            LoadSpecialParts(true);
        }

        var outfits = ActiveOutfits;
        if (outfits != null && outfits.Count > 0)
        {
            var oIdx = Mathf.Clamp(outfitIndex ?? DefaultOutfitIndex, 0, outfits.Count - 1);
            CurrentOutfitIndex = oIdx;
            var outfit = outfits[oIdx];
            if (outfit != null)
            {
                LoadPart(_partOutfit, outfit.partIndexOutfit);
                _partNipples?.gameObject.SetActive(!outfit.hideNipples);
            }
            else
            {
                LoadPart(_partOutfit, -1);
                _partNipples?.gameObject.SetActive(true);
            }
        }
        else
        {
            CurrentOutfitIndex = 0;
            LoadPart(_partOutfit, -1);
            _partNipples?.gameObject.SetActive(true);
        }

        if (_currentExpression == null || changed)
        {
            SetExpression(DefaultExpressionIndex, false);
        }

        RefreshBodyScale();
        if (_fitter != null)
        {
            _fitter.SetBodyScale(CurrentBody != null ? CurrentBody.Scale : 1f);
        }

        ResetMouth();
        RecalculateStageBounds();
        RefreshSpecialEffect();
    }

    public void SetExpression(GirlExpressionType expressionType, bool eyesClosed = false)
    {
        var expressions = ActiveExpressions;
        if (expressions == null) return;

        int foundIndex = -1;
        for (int i = 0; i < expressions.Count; i++)
        {
            if (expressions[i] != null && expressions[i].expressionType == expressionType)
            {
                foundIndex = i;
                break;
            }
        }

        SetExpression(foundIndex, eyesClosed);
    }

    public void SetExpression(int expressionIndex, bool eyesClosed = false, bool applyExpressionMouth = false)
    {
        var expressions = ActiveExpressions;
        if (expressions == null || expressions.Count == 0)
        {
            _currentExpression = null;
            LoadPart(_partEyes, -1);
            LoadPart(_partBlink, -1);
            LoadPart(_partEyebrows, -1);
            RecalculateStageBounds();
            return;
        }

        var idx = expressionIndex < 0 ? DefaultExpressionIndex : expressionIndex;
        idx = Mathf.Clamp(idx, 0, expressions.Count - 1);
        _currentExpressionIndex = idx;

        _currentExpression = expressions[idx];
        if (_currentExpression == null)
        {
            LoadPart(_partEyes, -1);
            LoadPart(_partBlink, -1);
            LoadPart(_partEyebrows, -1);
            RecalculateStageBounds();
            return;
        }

        _eyesClosed = _currentExpression.eyesClosed || eyesClosed;

        if (_eyesClosed && PartIndexBlink >= 0)
        {
            _partEyes.gameObject.SetActive(false);
            _partBlink.gameObject.SetActive(true);
            LoadPart(_partBlink, PartIndexBlink);
        }
        else
        {
            _partBlink.gameObject.SetActive(false);
            _partEyes.gameObject.SetActive(true);
            int eyeIdx = _currentExpression.partIndexEyes;
            if (_eyesGlowing)
            {
                if (_currentExpression.partIndexEyesGlow >= 0)
                {
                    eyeIdx = _currentExpression.partIndexEyesGlow;
                }
                else
                {
                    var neutral = expressions.FirstOrDefault(e => e != null && e.expressionType == GirlExpressionType.NEUTRAL);
                    if (neutral != null && neutral.partIndexEyesGlow >= 0)
                    {
                        eyeIdx = neutral.partIndexEyesGlow;
                    }
                }
            }
            if (eyeIdx < 0) eyeIdx = _currentExpression.partIndexEyesGlow;
            LoadPart(_partEyes, eyeIdx);
        }

        LoadPart(_partEyebrows, _currentExpression.partIndexEyebrows);
        if (applyExpressionMouth)
        {
            var mouthIdx = _currentExpression.mouthOpen
                ? _currentExpression.partIndexMouthOpen
                : _currentExpression.partIndexMouthClosed;
            LoadPart(_partMouth, mouthIdx >= 0 ? mouthIdx : PartIndexMouthNeutral);
        }
        RecalculateStageBounds();
    }

    public void SetMouthForChar(char? ch)
    {
        if (CurrentGirl == null) return;
        if (!ch.HasValue)
        {
            ResetMouth();
            return;
        }

        var lower = char.ToLowerInvariant(ch.Value);
        if (_letterMouths.TryGetValue(lower, out var partIdx) && partIdx >= 0)
        {
            LoadPart(_partMouth, partIdx);
        }
        else if (!PhonemeSkipChars.Contains(lower))
        {
            ResetMouth();
        }
    }

    public void ResetMouth()
    {
        if (CurrentGirl == null) return;
        var mouthIdx = PartIndexMouthNeutral;
        if (mouthIdx < 0 && _currentExpression != null)
        {
            mouthIdx = _currentExpression.mouthOpen
                ? _currentExpression.partIndexMouthOpen
                : _currentExpression.partIndexMouthClosed;
        }
        LoadPart(_partMouth, mouthIdx);
    }

    public void SetSpeechText(string purifiedText)
    {
        if (_speechBubble == null || _speechText == null) return;
        if (string.IsNullOrEmpty(purifiedText))
        {
            _speechBubble.SetActive(false);
            _speechText.text = string.Empty;
        }
        else
        {
            _speechBubble.SetActive(true);
            _speechText.text = purifiedText;
        }
    }

    public void ShowDialogOptions(IReadOnlyList<(string label, Action onPick)> options)
    {
        ClearDialogOptions();
        if (_dialogOptionsPanel == null || _dialogOptionsContent == null || options == null || options.Count == 0) return;

        UiFactory.CreateText("OptTitle", _dialogOptionsContent, "Choose an option:", 12, TextAnchor.MiddleCenter, UiFactory.TextMuted, FontStyle.Bold)
            .gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

        for (int i = 0; i < options.Count; i++)
        {
            var opt = options[i];
            var btn = UiFactory.CreateButton($"Opt_{i}", _dialogOptionsContent, opt.label, () =>
            {
                ClearDialogOptions();
                opt.onPick?.Invoke();
            }, UiFactory.BgButtonAccent, 12, null, 28f);
            btn.gameObject.GetComponent<LayoutElement>().flexibleHeight = 0f;
        }

        _dialogOptionsPanel.SetActive(true);
    }

    public void ClearDialogOptions()
    {
        if (_dialogOptionsContent != null)
        {
            for (int i = _dialogOptionsContent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(_dialogOptionsContent.GetChild(i).gameObject);
            }
        }
        if (_dialogOptionsPanel != null) _dialogOptionsPanel.SetActive(false);
    }

    public void ClearSpeech()
    {
        SetSpeechText(string.Empty);
        ClearDialogOptions();
        ResetMouth();
    }

    private GirlBodySubDefinition ResolveBody(GirlDefinition girl, GirlBodySubDefinition bodyOverride)
    {
        if (bodyOverride != null) return bodyOverride;

        var expansion = girl?.GetExpansion();
        var bodies = expansion?.Bodies;
        if (bodies == null || bodies.Count == 0) return null;

        if (CurrentGirl == girl && CurrentBody != null && bodies.ContainsValue(CurrentBody))
        {
            return CurrentBody;
        }

        // Modded characters populate expansion.Bodies instead of GirlDefinition fields until a save loads.
        // If girl.parts is already populated (e.g. inside an active save), still prefer the active/first populated body.
        try
        {
            if (Game.Persistence != null && Game.Persistence.loadedFileIndex >= 0 && Game.Persistence.playerFile != null)
            {
                var current = expansion.GetCurrentBody();
                if (current != null && ((current.Parts != null && current.Parts.Count > 0) || girl.parts == null || girl.parts.Count == 0))
                {
                    return current;
                }
            }
        }
        catch
        {
            // Ignore when save manager is uninitialized on title screen
        }

        foreach (var kv in bodies)
        {
            if (kv.Value != null && kv.Value.Parts != null && kv.Value.Parts.Count > 0)
            {
                return kv.Value;
            }
        }

        foreach (var kv in bodies)
        {
            if (kv.Value != null) return kv.Value;
        }

        return null;
    }

    private void RefreshBodySelector(GirlDefinition girl, GirlBodySubDefinition activeBody)
    {
        _bodies.Clear();
        if (_bodyRow == null || _bodyDropdown == null) return;

        var bodies = girl?.GetExpansion()?.Bodies;
        var labels = new List<string>();
        int activeIdx = 0;

        if (bodies != null)
        {
            var seenNames = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in bodies)
            {
                if (kv.Value == null) continue;
                var rawName = string.IsNullOrWhiteSpace(kv.Value.BodyName) ? $"Body {kv.Key}" : kv.Value.BodyName.Trim();
                seenNames.TryGetValue(rawName, out var count);
                seenNames[rawName] = count + 1;
            }

            foreach (var kv in bodies)
            {
                if (kv.Value == null) continue;
                if (kv.Value == activeBody) activeIdx = _bodies.Count;
                _bodies.Add(kv.Value);

                var rawName = string.IsNullOrWhiteSpace(kv.Value.BodyName) ? $"Body {kv.Key}" : kv.Value.BodyName.Trim();
                var label = seenNames[rawName] > 1 ? $"{rawName} [{kv.Key}]" : rawName;
                labels.Add(label);
            }
        }

        if (_bodies.Count <= 1 || !_showSelectors)
        {
            _bodyRow.SetActive(false);
            return;
        }

        _bodyRow.SetActive(true);
        _bodyDropdown.ClearOptions();
        _bodyDropdown.AddOptions(labels);
        _bodyDropdown.SetValueWithoutNotify(Mathf.Clamp(activeIdx, 0, labels.Count - 1));
        _bodyDropdown.RefreshShownValue();
    }

    private bool ShouldUseAltStylesSafe()
    {
        if (CurrentGirl == null || !CurrentGirl.hasAltStyles) return false;
        try
        {
            if (Game.Persistence?.playerFile == null) return false;
            return CurrentGirl.ShouldUseAltStyles();
        }
        catch
        {
            return false;
        }
    }

    private void LoadSpecialParts(bool hideSpecials)
    {
        foreach (var spImg in _partSpecials)
        {
            if (spImg != null) spImg.gameObject.SetActive(false);
        }

        if (hideSpecials) return;
        var specialParts = ActiveSpecialParts;
        if (specialParts == null || specialParts.Count == 0) return;

        ResetCoreLayerOrder();

        for (int i = 0; i < specialParts.Count; i++)
        {
            var sp = specialParts[i];
            if (sp == null) continue;

            while (_partSpecials.Count <= i)
            {
                _partSpecials.Add(CreateLayer($"Special_{_partSpecials.Count}", _partsRt != null ? _partsRt : _stageRt));
            }

            var img = _partSpecials[i];
            img.gameObject.SetActive(true);
            LoadPart(img, sp.partIndexSpecial);

            var anchorLayer = GetLayerByPartType(sp.sortingPartType);
            if (anchorLayer != null)
            {
                img.rectTransform.SetSiblingIndex(anchorLayer.rectTransform.GetSiblingIndex());
            }
        }
    }

    private void ResetCoreLayerOrder()
    {
        for (int i = 0; i < _coreLayers.Count; i++)
        {
            _coreLayers[i].rectTransform.SetSiblingIndex(i);
        }
    }

    private Image GetLayerByPartType(GirlPartType partType) => partType switch
    {
        GirlPartType.BACKHAIR => _partBackhair,
        GirlPartType.BODY => _partBody,
        GirlPartType.NIPPLES => _partNipples,
        GirlPartType.OUTFIT => _partOutfit,
        GirlPartType.MOUTH => _partMouth,
        GirlPartType.EYES => _partEyes,
        GirlPartType.BLINK => _partBlink,
        GirlPartType.FRONTHAIR => _partFronthair,
        GirlPartType.EYEBROWS => _partEyebrows,
        _ => null
    };

    private void LoadPart(Image target, int partIndex)
    {
        if (target == null) return;
        var parts = ActiveParts;
        if (parts == null || partIndex < 0 || partIndex >= parts.Count)
        {
            target.sprite = null;
            target.enabled = false;
            return;
        }

        var initial = parts[partIndex];
        if (initial != null && initial.altPartIndex >= 0 && initial.altPartIndex < parts.Count && ShouldUseAltStylesSafe())
        {
            partIndex = initial.altPartIndex;
        }

        var afterAlt = parts[partIndex];
        if (afterAlt != null && afterAlt.mirroredPartIndex >= 0 && afterAlt.mirroredPartIndex < parts.Count && Mirrored)
        {
            partIndex = afterAlt.mirroredPartIndex;
        }

        var part = parts[partIndex];
        LoadPartDirect(target, part);
    }

    private void LoadPartDirect(Image target, GirlPartSubDefinition part)
    {
        if (target == null) return;
        if (part?.sprite == null)
        {
            target.sprite = null;
            target.enabled = false;
            _loadedParts.Remove(target);
            return;
        }

        _loadedParts[target] = part;
        target.enabled = true;
        target.useSpriteMesh = true;
        target.sprite = part.sprite;
        target.SetNativeSize();
        target.rectTransform.anchoredPosition = new Vector2(part.x, part.y);
    }

    private sealed class StageDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        public DollPreviewView Preview;
        public Action OnDragBegin;
        public Action<Vector2> OnDragStageDelta;

        public void OnBeginDrag(PointerEventData eventData)
        {
            OnDragBegin?.Invoke();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (OnDragStageDelta == null || Preview == null) return;
            var scale = Mathf.Max(0.01f, Preview.StageScale * Preview.BodyScale);
            var sx = Preview.Mirrored ? -scale : scale;
            OnDragStageDelta.Invoke(new Vector2(eventData.delta.x / sx, eventData.delta.y / scale));
        }
    }

    private void RecalculateStageBounds()
    {
        if (_fitter == null) return;

        bool any = false;
        Vector2 min = Vector2.zero;
        Vector2 max = Vector2.zero;

        var bodyScale = BodyScale;
        var sx = Mirrored ? -1f : 1f;
        var mirrorOffsetX = Mirrored ? ReferenceRightEdgeX : 0f;

        void Accumulate(Image img)
        {
            if (img == null || !img.enabled || !img.gameObject.activeSelf || img.sprite == null) return;
            var rt = img.rectTransform;
            // All part layers use anchor=(0.5, 0.5) and top-left pivot=(0, 1) to match UiDollPart.
            var rawLeft = rt.anchoredPosition.x * bodyScale;
            var rawRight = (rt.anchoredPosition.x + rt.sizeDelta.x) * bodyScale;
            var left = Mathf.Min(rawLeft * sx + mirrorOffsetX, rawRight * sx + mirrorOffsetX);
            var right = Mathf.Max(rawLeft * sx + mirrorOffsetX, rawRight * sx + mirrorOffsetX);
            var top = rt.anchoredPosition.y * bodyScale;
            var bottom = (rt.anchoredPosition.y - rt.sizeDelta.y) * bodyScale;

            if (!any)
            {
                min = new Vector2(left, bottom);
                max = new Vector2(right, top);
                any = true;
            }
            else
            {
                min.x = Mathf.Min(min.x, left);
                min.y = Mathf.Min(min.y, bottom);
                max.x = Mathf.Max(max.x, right);
                max.y = Mathf.Max(max.y, top);
            }
        }

        for (int i = 0; i < _coreLayers.Count; i++) Accumulate(_coreLayers[i]);
        for (int i = 0; i < _partSpecials.Count; i++) Accumulate(_partSpecials[i]);

        if (any)
        {
            _fitter.SetContentBounds(min, max);
        }
        else
        {
            _fitter.ClearContentBounds();
        }
    }

    private Image CreateCoreLayer(string name)
    {
        var img = CreateLayer(name, _partsRt != null ? _partsRt : (_animRt != null ? _animRt : _stageRt));
        _coreLayers.Add(img);
        return img;
    }

    private sealed class CleanupHook : MonoBehaviour
    {
        public Action OnDestroyed;
        private void OnDestroy() => OnDestroyed?.Invoke();
    }

    private static Image CreateLayer(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.preserveAspect = true;
        img.useSpriteMesh = true;
        img.enabled = false;
        var rt = img.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        // GirlPartSubDefinition (x, y) coordinates are top-left offsets (left edge, top edge).
        rt.pivot = new Vector2(0f, 1f);
        return img;
    }

    private sealed class StageAutoScaler : MonoBehaviour
    {
        public RectTransform Viewport;
        public RectTransform Stage;

        private bool _useGameScale;

        public void SetUseGameScale(bool useGameScale)
        {
            _useGameScale = useGameScale;
            UpdateScale();
        }

        public void SetBodyScale(float bodyScale)
        {
            UpdateScale();
        }

        public void SetContentBounds(Vector2 min, Vector2 max)
        {
            UpdateScale();
        }

        public void ClearContentBounds()
        {
        }

        private void OnRectTransformDimensionsChange()
        {
            UpdateScale();
        }

        private void Start()
        {
            UpdateScale();
        }

        private void UpdateScale()
        {
            if (Viewport == null || Stage == null) return;
            var w = Viewport.rect.width;
            var h = Viewport.rect.height;
            if (w <= 1f || h <= 1f) return;

            if (_useGameScale)
            {
                // Keep 1:1 game scale (PartsLayer already applies body.Scale) at the fixed stage offset without per-girl centering
                Stage.localScale = Vector3.one;
                Stage.anchoredPosition = new Vector2(NormalScaleOffsetX, NormalScaleOffsetY);
                return;
            }

            // Offset at normal scale using the fixed stage frame, then scale uniformly down to fit the preview viewport
            var fitScale = Mathf.Clamp(Mathf.Min(w / ReferenceFrameSize.x, h / ReferenceFrameSize.y), 0.05f, 1.5f);
            Stage.localScale = new Vector3(fitScale, fitScale, 1f);
            Stage.anchoredPosition = new Vector2(NormalScaleOffsetX * fitScale, NormalScaleOffsetY * fitScale);
        }
    }
}
