namespace Hp2BaseMod;

/// <summary>
/// Expansion wrapper for <see cref="WindowManager"/> exposing the active window.
/// </summary>
[Expansion(typeof(WindowManager))]
public partial class ExpandedWindowManager
{
    internal UiWindow CurrentWindowInternal => _currentWindow;
}
