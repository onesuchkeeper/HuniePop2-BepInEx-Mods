// Hp2BaseMod 2026, By OneSuchKeeper

using System;
using System.Collections;
using Hp2BaseMod.Ui;

namespace Hp2BaseMod;

/// <summary>
/// Startup loading state entered before <see cref="GameStateTitle"/>.
/// Renders a blocking loading overlay while data mods and mod save data are loaded,
/// then starts the title screen once loading completes.
/// </summary>
public class GameStateLoading : IGameState
{
    public class Factory : IGameStateFactory<Payload>
    {
        public IGameState Create(Payload payload) => new GameStateLoading();

        public string GetProfileString(PlayerFile playerFile) => string.Empty;

        public bool ValidateSave(SaveFile saveFile, out string error)
        {
            error = "Individual save files cannot be loaded into loading state";
            return false;
        }
    }

    [Serializable]
    public class Payload : IGameStatePayload
    {
    }

    public RelativeId Id => GameStateId.Loading;

    public bool IsSavable => false;

    private LoadingOverlay _overlay;
    private bool _loadingStarted;
    private bool _disposed;

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (disposing)
        {
            CleanupOverlay();
        }
    }

    public void DepartTransition(IGameStatePayload payload, Action continueTransitionCallback)
    {
        continueTransitionCallback?.Invoke();
    }

    public void DepartTransition(Action continueTransitionCallback)
    {
        continueTransitionCallback?.Invoke();
    }

    public IGameStatePayload GeneratePayload() => new Payload();

    internal void BeginLoading(UiTitleCanvas canvas)
    {
        if (_loadingStarted || _disposed)
        {
            return;
        }

        _loadingStarted = true;

        if (ModInterface.IsDataLoaded)
        {
            ModInterface.GameState.ChangeState(new GameStateTitle.Payload());
            ExpandedUiTitleCanvas.ResumeTitleCanvasStart(canvas);
            return;
        }

        _overlay = LoadingOverlay.Create();
        _overlay.SetProgress(0f, "Loading...");
        _overlay.StartCoroutine(RunLoading(canvas));
    }

    private IEnumerator RunLoading(UiTitleCanvas canvas)
    {
        // Let Unity render the initial loading overlay before doing heavy work.
        yield return null;

        var steps = ModInterface.RunStartupLoadingSteps(
            canvas,
            (progress, status) => _overlay?.SetProgress(progress, status));

        while (steps.MoveNext())
        {
            yield return steps.Current;
        }

        CleanupOverlay();
    }

    private void CleanupOverlay()
    {
        if (_overlay != null)
        {
            _overlay.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(_overlay.gameObject);
            _overlay = null;
        }
    }
}
