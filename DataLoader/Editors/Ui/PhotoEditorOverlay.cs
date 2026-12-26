using System.Collections.Generic;
using Hp2BaseMod.JsonData.Photos;
using DataLoader.Ui;
using Hp2BaseMod;
using Hp2BaseMod.Utility;
using UnityEngine;

namespace DataLoader.Editors.Ui;

public class PhotoEditorOverlay : GameDataEditorOverlayBase<PhotoDefinition>
{
    private static PhotoEditorOverlay _activeInstance;

    public static void Open(UiTitleCanvas titleCanvas)
        => OpenOverlay(titleCanvas, "DataLoader_PhotoEditorCanvas", ref _activeInstance);

    protected override void OnClosing() => _activeInstance = null;

    protected override string EditorTitle => "Photo Editor";
    protected override GameDataType DataType => GameDataType.Photo;
    protected override object GetDataContainer() => Game.Data?.Photos;
    protected override IEnumerable<PhotoDefinition> GetAllDefinitions() => Game.Data?.Photos?.GetAll();

    protected override string FormatDisplayName(PhotoDefinition def)
    {
        if (def == null) return "(null)";
        return def.girlPairDefinition != null
            ? $"{EditorUiHelpers.FormatPairLabel(def.girlPairDefinition)} ({def.name})"
            : (string.IsNullOrWhiteSpace(def.name) ? "(Unnamed Photo)" : def.name);
    }

    protected override PhotoDefinition CloneDefinition(PhotoDefinition source, int runtimeId)
    {
        var copy = ScriptableObject.CreateInstance<PhotoDefinition>();
        copy.name = string.IsNullOrWhiteSpace(source.name) ? $"Photo_{runtimeId}" : $"{source.name}_Copy";
        copy.girlPairDefinition = source.girlPairDefinition;
        copy.nextPhotoDefinition = source.nextPhotoDefinition;
        copy.hasAlts = source.hasAlts;
        copy.altFlagName = source.altFlagName;
        copy.altCodeDefinition = source.altCodeDefinition;
        copy.bigPhotoImages = source.bigPhotoImages != null ? new List<Sprite>(source.bigPhotoImages) : new List<Sprite>();
        copy.thumbnailImages = source.thumbnailImages != null ? new List<Sprite>(source.thumbnailImages) : new List<Sprite>();
        return copy;
    }

    protected override PhotoDefinition CreateBlankDefinition(int runtimeId)
    {
        var def = ScriptableObject.CreateInstance<PhotoDefinition>();
        def.name = $"Photo_{runtimeId}";
        def.bigPhotoImages = new List<Sprite>();
        def.thumbnailImages = new List<Sprite>();
        return def;
    }

    protected override void BuildInspectorContent(RectTransform parent, PhotoDefinition item)
    {
        EditorUiHelpers.CreateSectionHeader(parent, "Photo Metadata");
        EditorUiHelpers.BuildStringField(parent, "Definition Name:", item.name, v => { item.name = v; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Girl Pair:", item.girlPairDefinition, Game.Data?.GirlPairs?.GetAll(), EditorUiHelpers.FormatPairLabel, p =>
        {
            item.girlPairDefinition = p;
            MarkDirty();
        });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Next Photo:", item.nextPhotoDefinition, GetAllDefinitions(), FormatDisplayName, p =>
        {
            item.nextPhotoDefinition = p;
            MarkDirty();
        });
        EditorUiHelpers.BuildToggleField(parent, "Has Alternate Images", item.hasAlts, v => { item.hasAlts = v; MarkDirty(); });
        EditorUiHelpers.BuildStringField(parent, "Alt Flag Name:", item.altFlagName, v => { item.altFlagName = v; MarkDirty(); });
        EditorUiHelpers.BuildDefinitionDropdown(parent, "Alt Unlock Code:", item.altCodeDefinition, Game.Data?.Codes?.GetAll(), c => $"{c.codeType}: {c.onMessage}", c =>
        {
            item.altCodeDefinition = c;
            MarkDirty();
        });

        item.bigPhotoImages ??= new List<Sprite>();
        item.thumbnailImages ??= new List<Sprite>();

        Sprite GetSlot(List<Sprite> list, int idx) => idx < list.Count ? list[idx] : null;
        void SetSlot(List<Sprite> list, int idx, Sprite sp)
        {
            while (list.Count <= idx) list.Add(null);
            list[idx] = sp;
            MarkDirty();
            RefreshInspector();
        }

        EditorUiHelpers.CreateSectionHeader(parent, "Big Photo Sprites");
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Big Censored:", GetSlot(item.bigPhotoImages, 0), s => SetSlot(item.bigPhotoImages, 0, s), 155f, Plugin.OverridesPhotosDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Big Uncensored:", GetSlot(item.bigPhotoImages, 1), s => SetSlot(item.bigPhotoImages, 1, s), 155f, Plugin.OverridesPhotosDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Big Wet:", GetSlot(item.bigPhotoImages, 2), s => SetSlot(item.bigPhotoImages, 2, s), 155f, Plugin.OverridesPhotosDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Big Censored (Alt):", GetSlot(item.bigPhotoImages, 3), s => SetSlot(item.bigPhotoImages, 3, s), 155f, Plugin.OverridesPhotosDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Big Uncensored (Alt):", GetSlot(item.bigPhotoImages, 4), s => SetSlot(item.bigPhotoImages, 4, s), 155f, Plugin.OverridesPhotosDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Big Wet (Alt):", GetSlot(item.bigPhotoImages, 5), s => SetSlot(item.bigPhotoImages, 5, s), 155f, Plugin.OverridesPhotosDir);

        EditorUiHelpers.CreateSectionHeader(parent, "Thumbnail Sprites");
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Thumb Censored:", GetSlot(item.thumbnailImages, 0), s => SetSlot(item.thumbnailImages, 0, s), 155f, Plugin.OverridesPhotosDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Thumb Uncensored:", GetSlot(item.thumbnailImages, 1), s => SetSlot(item.thumbnailImages, 1, s), 155f, Plugin.OverridesPhotosDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Thumb Wet:", GetSlot(item.thumbnailImages, 2), s => SetSlot(item.thumbnailImages, 2, s), 155f, Plugin.OverridesPhotosDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Thumb Censored (Alt):", GetSlot(item.thumbnailImages, 3), s => SetSlot(item.thumbnailImages, 3, s), 155f, Plugin.OverridesPhotosDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Thumb Uncensored (Alt):", GetSlot(item.thumbnailImages, 4), s => SetSlot(item.thumbnailImages, 4, s), 155f, Plugin.OverridesPhotosDir);
        EditorUiHelpers.BuildSpritePickerRow(parent, transform, "Thumb Wet (Alt):", GetSlot(item.thumbnailImages, 5), s => SetSlot(item.thumbnailImages, 5, s), 155f, Plugin.OverridesPhotosDir);
    }

    protected override string SaveItemToDisk(PhotoDefinition item, InsertStyle insertStyle, int priority)
        => PhotoJson.SaveToFile(item, Plugin.OverridesPhotosDir, insertStyle, priority);
}
