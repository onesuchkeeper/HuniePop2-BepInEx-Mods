using System;
using System.Collections.Generic;
using System.Linq;
using Hp2BaseMod.JsonData.Common;

namespace DataLoader.Ui.RenderSteps;

/// <summary>
/// UI registration descriptor pairing a render step <see cref="TypeId"/> with an
/// <see cref="ITextureRenderStepEditorUi"/> factory.
/// </summary>
public sealed class TextureRenderStepUiDescriptor
{
    public string TypeId { get; }
    public string DisplayName { get; }
    public Func<ITextureRenderStepEditorUi> CreateEditorUi { get; }
    public Func<TextureRenderStepJson> CreateDefaultStep { get; }

    public TextureRenderStepUiDescriptor(
        string typeId,
        string displayName,
        Func<ITextureRenderStepEditorUi> createEditorUi,
        Func<TextureRenderStepJson> createDefaultStep = null)
    {
        if (string.IsNullOrWhiteSpace(typeId))
        {
            throw new ArgumentException("Render step TypeId cannot be empty.", nameof(typeId));
        }

        TypeId = typeId.Trim();
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? TypeId : displayName.Trim();
        CreateEditorUi = createEditorUi ?? throw new ArgumentNullException(nameof(createEditorUi));
        CreateDefaultStep = createDefaultStep;
    }
}

/// <summary>
/// Extensible registry mapping <see cref="TextureRenderStepJson.Type"/> IDs to
/// <see cref="ITextureRenderStepEditorUi"/> implementations for <see cref="AssetOptionsModal"/>.
/// </summary>
public sealed class TextureRenderStepUiRegistry
{
    private static readonly Lazy<TextureRenderStepUiRegistry> _default = new(CreateDefault);
    public static TextureRenderStepUiRegistry Default => _default.Value;

    private readonly object _sync = new();
    private readonly List<TextureRenderStepUiDescriptor> _ordered = new();
    private readonly Dictionary<string, TextureRenderStepUiDescriptor> _byId = new(StringComparer.OrdinalIgnoreCase);
    private readonly ITextureRenderStepEditorUi _genericFallback = new GenericRenderStepEditorUi();

    public static TextureRenderStepUiRegistry CreateDefault()
    {
        var registry = new TextureRenderStepUiRegistry();
        BuiltInRenderStepUis.RegisterBuiltIns(registry);
        return registry;
    }

    public void Register(TextureRenderStepUiDescriptor descriptor)
    {
        if (descriptor == null) throw new ArgumentNullException(nameof(descriptor));

        lock (_sync)
        {
            if (_byId.TryGetValue(descriptor.TypeId, out var existing))
            {
                var idx = _ordered.IndexOf(existing);
                if (idx >= 0) _ordered[idx] = descriptor;
                else _ordered.Add(descriptor);
            }
            else
            {
                _ordered.Add(descriptor);
            }

            _byId[descriptor.TypeId] = descriptor;
        }
    }

    public void Register(
        string typeId,
        string displayName,
        Func<ITextureRenderStepEditorUi> createEditorUi,
        Func<TextureRenderStepJson> createDefaultStep = null)
        => Register(new TextureRenderStepUiDescriptor(typeId, displayName, createEditorUi, createDefaultStep));

    public void Register(
        string typeId,
        string displayName,
        ITextureRenderStepEditorUi uiInstance,
        Func<TextureRenderStepJson> createDefaultStep = null)
    {
        if (uiInstance == null) throw new ArgumentNullException(nameof(uiInstance));
        Register(new TextureRenderStepUiDescriptor(typeId, displayName, () => uiInstance, createDefaultStep));
    }

    public ITextureRenderStepEditorUi ResolveUi(string typeId)
    {
        if (!string.IsNullOrWhiteSpace(typeId))
        {
            lock (_sync)
            {
                if (_byId.TryGetValue(typeId.Trim(), out var descriptor))
                {
                    return descriptor.CreateEditorUi() ?? _genericFallback;
                }
            }
        }

        return _genericFallback;
    }

    public string GetDisplayName(string typeId)
    {
        if (string.IsNullOrWhiteSpace(typeId)) return "(Unknown)";
        var clean = typeId.Trim();

        lock (_sync)
        {
            if (_byId.TryGetValue(clean, out var uiDesc))
            {
                return uiDesc.DisplayName;
            }
        }

        return TextureRenderStepRegistry.TryGet(clean, out var regDesc)
            ? regDesc.DisplayName
            : clean;
    }

    public TextureRenderStepJson CreateDefaultStep(string typeId)
    {
        if (!string.IsNullOrWhiteSpace(typeId))
        {
            var clean = typeId.Trim();
            lock (_sync)
            {
                if (_byId.TryGetValue(clean, out var uiDesc) && uiDesc.CreateDefaultStep != null)
                {
                    var created = uiDesc.CreateDefaultStep();
                    if (created != null)
                    {
                        if (string.IsNullOrWhiteSpace(created.Type)) created.Type = clean;
                        return created;
                    }
                }
            }
        }

        return TextureRenderStepRegistry.CreateDefaultJson(typeId);
    }

    /// <summary>
    /// Returns all creatable step choices combining <see cref="TextureRenderStepRegistry"/>
    /// (including mod-registered runtime steps) and any UI-only registrations.
    /// </summary>
    public IReadOnlyList<(string TypeId, string DisplayName)> GetAvailableStepTypes()
    {
        var result = new List<(string TypeId, string DisplayName)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var reg in TextureRenderStepRegistry.GetAll())
        {
            if (seen.Add(reg.TypeId))
            {
                result.Add((reg.TypeId, GetDisplayName(reg.TypeId)));
            }
        }

        lock (_sync)
        {
            foreach (var uiDesc in _ordered)
            {
                if (seen.Add(uiDesc.TypeId))
                {
                    result.Add((uiDesc.TypeId, uiDesc.DisplayName));
                }
            }
        }

        return result;
    }
}
