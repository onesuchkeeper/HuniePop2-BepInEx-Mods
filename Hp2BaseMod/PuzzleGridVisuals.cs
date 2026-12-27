using System;
using UnityEngine;
using UnityEngine.UI;

namespace Hp2BaseMod;

/// <summary>
/// Describes a replacement sprite and optional scaling parameters for a puzzle grid UI image.
/// </summary>
public sealed class ScalableSpriteOverride
{
    /// <summary>
    /// Replacement sprite to assign to the target <see cref="Image"/>.
    /// </summary>
    public Sprite Sprite
    {
        get => _sprite;
        set => _sprite = value;
    }

    private Sprite _sprite;

    /// <summary>
    /// Optional <see cref="Image.Type"/> override (<see cref="Image.Type.Sliced"/>, <see cref="Image.Type.Tiled"/>, or <see cref="Image.Type.Simple"/>).
    /// When <see langword="null"/>, the type is inferred from the sprite's border and texture wrap mode.
    /// </summary>
    public Image.Type? ImageType
    {
        get => _imageType;
        set => _imageType = value;
    }

    private Image.Type? _imageType;

    /// <summary>
    /// Optional base padding (at 1.0 token scale) added around the slot area (<c>totalWidth - gridWidth</c>, <c>totalHeight - gridHeight</c>).
    /// When <see langword="null"/>, padding is inferred from the sprite or the original UI element.
    /// </summary>
    public Vector2? Padding
    {
        get => _padding;
        set => _padding = value;
    }

    private Vector2? _padding;

    /// <summary>
    /// Optional override for <see cref="Image.useSpriteMesh"/> when using <see cref="Image.Type.Simple"/>.
    /// </summary>
    public bool? UseSpriteMesh
    {
        get => _useSpriteMesh;
        set => _useSpriteMesh = value;
    }

    private bool? _useSpriteMesh;

    /// <summary>
    /// Whether border size, padding, and tile density scale with <see cref="PuzzleGridLayout.TokenScale"/>.
    /// Set <see langword="false"/> for unscaled 9-slice frames/masks/stripes; <see langword="true"/> for token-scaled tiles and guides.
    /// </summary>
    public bool ScaleWithTokens
    {
        get => _scaleWithTokens;
        set => _scaleWithTokens = value;
    }

    private bool _scaleWithTokens = true;
}

/// <summary>
/// Holds scalable asset overrides for the puzzle grid UI.
/// </summary>
public sealed class PuzzleGridVisuals
{
    /// <summary>
    /// Override for <c>ui_puzzle_grid_background</c> (9-slice base background).
    /// </summary>
    public ScalableSpriteOverride Background
    {
        get => _background;
        set => _background = value;
    }

    private ScalableSpriteOverride _background;

    /// <summary>
    /// Override for <c>ui_puzzle_grid_background_tile_mask</c> (9-slice mask clipping <see cref="BackgroundTiles"/>).
    /// </summary>
    public ScalableSpriteOverride BackgroundTileMask
    {
        get => _backgroundTileMask;
        set => _backgroundTileMask = value;
    }

    private ScalableSpriteOverride _backgroundTileMask;

    /// <summary>
    /// Override for <c>ui_puzzle_grid_background_tiles</c> (tilable checkerboard pattern applied over <see cref="Background"/>).
    /// </summary>
    public ScalableSpriteOverride BackgroundTiles
    {
        get => _backgroundTiles;
        set => _backgroundTiles = value;
    }

    private ScalableSpriteOverride _backgroundTiles;

    /// <summary>
    /// Override for <c>ui_puzzle_grid_foreground</c> (9-slice foreground border without stripes).
    /// </summary>
    public ScalableSpriteOverride Foreground
    {
        get => _foreground;
        set => _foreground = value;
    }

    private ScalableSpriteOverride _foreground;

    /// <summary>
    /// Override for <c>ui_puzzle_grid_foreground_stripes_mask</c> (9-slice mask defining where stripes render on the foreground border).
    /// </summary>
    public ScalableSpriteOverride ForegroundStripesMask
    {
        get => _foregroundStripesMask;
        set => _foregroundStripesMask = value;
    }

    private ScalableSpriteOverride _foregroundStripesMask;

    /// <summary>
    /// Override for <c>ui_puzzle_grid_foreground_stripes</c> (tilable stripe pattern clipped by <see cref="ForegroundStripesMask"/>).
    /// </summary>
    public ScalableSpriteOverride ForegroundStripes
    {
        get => _foregroundStripes;
        set => _foregroundStripes = value;
    }

    private ScalableSpriteOverride _foregroundStripes;

    /// <summary>
    /// Override for <c>ui_puzzle_guide_hor</c>.
    /// </summary>
    public ScalableSpriteOverride GuideHorizontal
    {
        get => _guideHorizontal;
        set => _guideHorizontal = value;
    }

    private ScalableSpriteOverride _guideHorizontal;

    /// <summary>
    /// Override for <c>ui_puzzle_guid_ver</c> (or <c>ui_puzzle_guide_ver</c>).
    /// </summary>
    public ScalableSpriteOverride GuideVertical
    {
        get => _guideVertical;
        set => _guideVertical = value;
    }

    private ScalableSpriteOverride _guideVertical;

    /// <summary>
    /// Override for <c>ui_puzzle_grid_blur_mask</c> (9-slice mask clipping <c>backgroundBlur</c> behind the full grid including foreground).
    /// </summary>
    public ScalableSpriteOverride BlurMask
    {
        get => _blurMask;
        set => _blurMask = value;
    }

    private ScalableSpriteOverride _blurMask;

    /// <summary>
    /// Optional override for a dedicated blur/grid mask image (<c>ui_puzzle_grid_mask</c>), if present.
    /// </summary>
    public ScalableSpriteOverride Mask
    {
        get => _mask;
        set => _mask = value;
    }

    private ScalableSpriteOverride _mask;

    /// <summary>
    /// Optional repeating cell-grid overlay (<c>ui_puzzle_grid_cells</c>) drawn inside the grid bounds.
    /// </summary>
    public ScalableSpriteOverride Cells
    {
        get => _cells;
        set => _cells = value;
    }

    private ScalableSpriteOverride _cells;
}

/// <summary>
/// Computes slot positions, spawner positions, token scale, and scalable UI element dimensions for a puzzle grid.
/// </summary>
public sealed class PuzzleGridLayout
{
    /// <summary>
    /// Number of columns in the base vanilla puzzle grid.
    /// </summary>
    public int BaseCols => x_baseCols;
    private readonly int x_baseCols;

    /// <summary>
    /// Number of rows in the base vanilla puzzle grid.
    /// </summary>
    public int BaseRows => x_baseRows;
    private readonly int x_baseRows;

    /// <summary>
    /// Horizontal distance between adjacent slot centers in the base grid.
    /// </summary>
    public float BaseStepX => x_baseStepX;
    private readonly float x_baseStepX;

    /// <summary>
    /// Vertical distance between adjacent slot centers in the base grid.
    /// </summary>
    public float BaseStepY => x_baseStepY;
    private readonly float x_baseStepY;

    /// <summary>
    /// Base slot rect size before scaling.
    /// </summary>
    public Vector2 BaseSlotSize => x_baseSlotSize;
    private readonly Vector2 x_baseSlotSize;

    /// <summary>
    /// Center position of the grid in local anchored coordinates.
    /// </summary>
    public Vector2 GridCenter => x_gridCenter;
    private readonly Vector2 x_gridCenter;

    /// <summary>
    /// Distance from the top edge of row 0 to the spawner anchor at 1.0 token scale.
    /// </summary>
    public float BaseSpawnerGap => x_baseSpawnerGap;
    private readonly float x_baseSpawnerGap;

    /// <summary>
    /// Active column count.
    /// </summary>
    public int Cols => x_cols;
    private readonly int x_cols;

    /// <summary>
    /// Active row count.
    /// </summary>
    public int Rows => x_rows;
    private readonly int x_rows;

    /// <summary>
    /// Uniform scale applied to tokens, slots, and border/tile density (clamped to at most 1.0).
    /// </summary>
    public float TokenScale => x_tokenScale;
    private readonly float x_tokenScale;

    /// <summary>
    /// Scaled horizontal distance between adjacent slot centers.
    /// </summary>
    public float SlotStepX => x_slotStepX;
    private readonly float x_slotStepX;

    /// <summary>
    /// Scaled vertical distance between adjacent slot centers.
    /// </summary>
    public float SlotStepY => x_slotStepY;
    private readonly float x_slotStepY;

    /// <summary>
    /// Scaled slot rect size.
    /// </summary>
    public Vector2 SlotSize => x_slotSize;
    private readonly Vector2 x_slotSize;

    /// <summary>
    /// Total visual width of the slot grid (<c>Cols * SlotStepX</c>).
    /// </summary>
    public float GridWidth => x_gridWidth;
    private readonly float x_gridWidth;

    /// <summary>
    /// Total visual height of the slot grid (<c>Rows * SlotStepY</c>).
    /// </summary>
    public float GridHeight => x_gridHeight;
    private readonly float x_gridHeight;

    /// <summary>
    /// Maximum visual width of the base grid (<c>BaseCols * BaseStepX</c>).
    /// </summary>
    public float BaseGridWidth => x_baseGridWidth;
    private readonly float x_baseGridWidth;

    /// <summary>
    /// Maximum visual height of the base grid (<c>BaseRows * BaseStepY</c>).
    /// </summary>
    public float BaseGridHeight => x_baseGridHeight;
    private readonly float x_baseGridHeight;

    /// <summary>
    /// Initializes a new <see cref="PuzzleGridLayout"/> for the given base metrics and target dimensions.
    /// </summary>
    public PuzzleGridLayout(
        int cols,
        int rows,
        int baseCols = PuzzleManager.GRID_COLS,
        int baseRows = PuzzleManager.GRID_ROWS,
        float baseStepX = PuzzleManager.GRID_SLOT_SIZE,
        float baseStepY = PuzzleManager.GRID_SLOT_SIZE,
        Vector2? baseSlotSize = null,
        Vector2? gridCenter = null,
        float baseSpawnerGap = PuzzleManager.GRID_SLOT_SIZE * 0.5f)
    {
        x_baseCols = Math.Max(1, baseCols);
        x_baseRows = Math.Max(1, baseRows);
        x_baseStepX = baseStepX > 0f ? baseStepX : PuzzleManager.GRID_SLOT_SIZE;
        x_baseStepY = baseStepY > 0f ? baseStepY : PuzzleManager.GRID_SLOT_SIZE;
        x_baseSlotSize = baseSlotSize ?? new Vector2(PuzzleManager.GRID_SLOT_SIZE, PuzzleManager.GRID_SLOT_SIZE);
        x_gridCenter = gridCenter ?? Vector2.zero;
        x_baseSpawnerGap = baseSpawnerGap;

        x_cols = Math.Max(1, cols);
        x_rows = Math.Max(1, rows);

        x_baseGridWidth = x_baseCols * x_baseStepX;
        x_baseGridHeight = x_baseRows * x_baseStepY;

        var scaleX = x_baseGridWidth / (x_cols * x_baseStepX);
        var scaleY = x_baseGridHeight / (x_rows * x_baseStepY);
        x_tokenScale = Mathf.Min(1f, scaleX, scaleY);

        x_slotStepX = x_baseStepX * x_tokenScale;
        x_slotStepY = x_baseStepY * x_tokenScale;
        x_slotSize = x_baseSlotSize * x_tokenScale;
        x_gridWidth = x_cols * x_slotStepX;
        x_gridHeight = x_rows * x_slotStepY;
    }

    /// <summary>
    /// Computes the anchored position for the slot at (<paramref name="col"/>, <paramref name="row"/>),
    /// where row 0 is at the top and column 0 is on the left.
    /// </summary>
    public Vector2 GetSlotPosition(int col, int row)
    {
        var x = GridCenter.x + (col - (Cols - 1) * 0.5f) * SlotStepX;
        var y = GridCenter.y + ((Rows - 1) * 0.5f - row) * SlotStepY;
        return new Vector2(x, y);
    }

    /// <summary>
    /// Computes the anchored position for the spawner of <paramref name="col"/>.
    /// </summary>
    public Vector2 GetSpawnerPosition(int col)
    {
        var x = GridCenter.x + (col - (Cols - 1) * 0.5f) * SlotStepX;
        var y = GridCenter.y + GridHeight * 0.5f + BaseSpawnerGap * TokenScale;
        return new Vector2(x, y);
    }

    /// <summary>
    /// Computes the horizontal inward shift for side panels (ailments, date gifts) when the grid width shrinks.
    /// </summary>
    public float GetSideOffsetDeltaX() => (BaseGridWidth - GridWidth) * 0.5f;

    /// <summary>
    /// Computes the horizontal shifts of the left and right grid edges relative to a <see cref="TokenScale"/> 1.0
    /// base grid with the same visual framing, so positive left shift and negative right shift move side panels inward.
    /// </summary>
    public void GetSideEdgeOffsetsX(
        float baseFrameWidth,
        float currentFrameWidth,
        float baseFrameOffsetX,
        float currentFrameOffsetX,
        out float leftShiftX,
        out float rightShiftX,
        float? baseGridCenterX = null)
    {
        var baseHalfWidth = baseFrameWidth * 0.5f;
        var currentHalfWidth = currentFrameWidth * 0.5f;
        var baseCenterX = (baseGridCenterX ?? GridCenter.x) + baseFrameOffsetX;
        var currentCenterX = GridCenter.x + currentFrameOffsetX;

        leftShiftX = (currentCenterX - currentHalfWidth) - (baseCenterX - baseHalfWidth);
        rightShiftX = (currentCenterX + currentHalfWidth) - (baseCenterX + baseHalfWidth);
    }

    /// <summary>
    /// Computes the <see cref="Image.pixelsPerUnitMultiplier"/> needed so 9-slice borders and repeating tiles
    /// match <see cref="TokenScale"/> when <paramref name="scaleWithTokens"/> is <see langword="true"/>, or <c>1</c> otherwise.
    /// </summary>
    public float GetPixelsPerUnitMultiplier(bool scaleWithTokens = true)
        => scaleWithTokens && TokenScale > 0f ? 1f / TokenScale : 1f;

    /// <summary>
    /// Computes the target rect size for a grid-spanning image (background, foreground, mask, or cells),
    /// scaling <paramref name="basePadding"/> by <see cref="TokenScale"/> when <paramref name="scalePadding"/> is <see langword="true"/>.
    /// </summary>
    public Vector2 GetGridImageSize(Vector2 basePadding, bool scalePadding = true)
        => new Vector2(GridWidth, GridHeight) + (scalePadding ? basePadding * TokenScale : basePadding);

    /// <summary>
    /// Computes the target rect size for the horizontal movement guide.
    /// </summary>
    public Vector2 GetGuideHorizontalSize(float basePadX, float baseThicknessY)
        => new Vector2(GridWidth + basePadX * TokenScale, baseThicknessY * TokenScale);

    /// <summary>
    /// Computes the target rect size for the vertical movement guide.
    /// </summary>
    public Vector2 GetGuideVerticalSize(float baseThicknessX, float basePadY)
        => new Vector2(baseThicknessX * TokenScale, GridHeight + basePadY * TokenScale);

    /// <summary>
    /// Computes the target rect size and anchored position for a top-left-aligned repeating pattern
    /// (such as a 2x2 checkerboard tile) clipped inside a grid mask so row 0 always starts at the top of the tile.
    /// </summary>
    public void GetAlignedTiledPatternRect(float tileHeightAtBaseScale, out Vector2 size, out Vector2 anchoredPosition)
    {
        var rowsPerTile = tileHeightAtBaseScale > BaseStepY * 1.5f
            ? Mathf.Max(2, Mathf.RoundToInt(tileHeightAtBaseScale / BaseStepY))
            : 1;

        var remainder = Rows % rowsPerTile;
        var extraRows = remainder == 0 ? 0 : rowsPerTile - remainder;
        var totalRows = Rows + extraRows;

        size = new Vector2(GridWidth, totalRows * SlotStepY);
        anchoredPosition = new Vector2(GridCenter.x, GridCenter.y - extraRows * SlotStepY * 0.5f);
    }

    /// <summary>
    /// Infers the <see cref="Image.Type"/> for a sprite override when no explicit type is specified.
    /// </summary>
    public static Image.Type ResolveImageType(
        ScalableSpriteOverride spriteOverride,
        Sprite activeSprite,
        Image.Type fallbackType)
    {
        if (spriteOverride?.ImageType is Image.Type explicitType)
        {
            return explicitType;
        }

        if (!ReferenceEquals(activeSprite, null))
        {
            var hasRepeat = !ReferenceEquals(activeSprite.texture, null)
                && activeSprite.texture.wrapMode == TextureWrapMode.Repeat;
            if (hasRepeat)
            {
                return Image.Type.Tiled;
            }

            if (activeSprite.border != Vector4.zero)
            {
                return Image.Type.Sliced;
            }
        }

        return fallbackType;
    }

    /// <summary>
    /// Resolves the base 1.0-scale padding around the token grid for an image.
    /// </summary>
    public Vector2 ResolveGridImagePadding(
        ScalableSpriteOverride spriteOverride,
        Sprite activeSprite,
        Image.Type imageType,
        Vector2 originalPadding,
        float canvasReferencePixelsPerUnit = 100f)
    {
        var isOverrideSprite = !ReferenceEquals(activeSprite, null)
            && ReferenceEquals(spriteOverride?.Sprite, activeSprite);
        var border = isOverrideSprite ? activeSprite.border : Vector4.zero;
        var rectSize = isOverrideSprite ? activeSprite.rect.size : Vector2.zero;
        var spritePpu = isOverrideSprite ? activeSprite.pixelsPerUnit : 100f;

        return ResolveGridImagePadding(
            isOverrideSprite,
            border,
            rectSize,
            spritePpu,
            imageType,
            originalPadding,
            spriteOverride?.Padding,
            canvasReferencePixelsPerUnit);
    }

    /// <summary>
    /// Resolves the base 1.0-scale padding around the token grid from raw sprite geometry.
    /// </summary>
    public Vector2 ResolveGridImagePadding(
        bool isOverrideSprite,
        Vector4 spriteBorder,
        Vector2 spriteRectSize,
        float spritePixelsPerUnit,
        Image.Type imageType,
        Vector2 originalPadding,
        Vector2? overridePadding,
        float canvasReferencePixelsPerUnit = 100f)
    {
        if (overridePadding is Vector2 explicitPadding)
        {
            return explicitPadding;
        }

        if (isOverrideSprite)
        {
            var ppu = spritePixelsPerUnit > 0f ? spritePixelsPerUnit : 100f;
            var unitScale = (canvasReferencePixelsPerUnit > 0f ? canvasReferencePixelsPerUnit : 100f) / ppu;

            if (imageType == Image.Type.Tiled)
            {
                if (spriteBorder == Vector4.zero)
                {
                    return Vector2.zero;
                }

                return new Vector2((spriteBorder.x + spriteBorder.z) * unitScale, (spriteBorder.y + spriteBorder.w) * unitScale);
            }

            var scaledRectSize = spriteRectSize * unitScale;
            if (scaledRectSize.x >= BaseGridWidth && scaledRectSize.y >= BaseGridHeight)
            {
                return scaledRectSize - new Vector2(BaseGridWidth, BaseGridHeight);
            }
        }

        return originalPadding;
    }
}
