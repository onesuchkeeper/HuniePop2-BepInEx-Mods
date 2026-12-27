using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;

namespace Hp2BaseMod;

/// <summary>
/// A log for modded info
/// </summary>
public class ModLog : ILogger
{
    private const int MAX_RECENT_LINES = 150;

    /// <summary>
    /// If debug messages should be printed to the log
    /// </summary>
    public bool ShowDebug { get; set; } = false;

    /// <summary>
    /// Raised whenever a formatted line is written to this log.
    /// </summary>
    public event Action<string> LogWritten;

    /// <summary>
    /// How indented the log messages will be
    /// </summary>
    private int _indent;

    private List<string> _errors = new();
    private List<string> _saveChanges = new();
    private readonly Queue<string> _recentLines = new();
    private readonly object _recentLock = new();

    /// <summary>
    /// loader log
    /// </summary>
    private readonly ManualLogSource _logSource;

    public ModLog(string sourceName)
    {
        _logSource = new ManualLogSource(sourceName);
        BepInEx.Logging.Logger.Sources.Add(_logSource);
    }

    public ILogger.Indent MakeIndent(string title = null)
    {
        if (title != null) Message(title);
        return new ILogger.Indent(this);
    }

    /// <summary>
    /// Increases how indented the log messages will be
    /// </summary>
    public void IncreaseIndent()// => _indent++;
    {
        _indent++;
    }

    /// <summary>
    /// Decreases how indented the log messages will be
    /// </summary>
    public void DecreaseIndent()// => _indent = Math.Max(0, _indent - 1);
    {
        _indent = Math.Max(0, _indent - 1);
    }

    public void Debug(string message)
    {
        if (ShowDebug) Message(message);
    }

    /// <summary>
    /// outputs a formatted error message to the log
    /// </summary>
    /// <param name="message"></param>
    public void Error(string message)
    {
        _errors.Add(message);

        var lines = message.Split([Environment.NewLine], StringSplitOptions.None);
        var tab = new string('-', Math.Max(1, (_indent * 2) - 5));

        foreach (var l in lines)
        {
            var formatted = $"-ERROR{tab} {l}";
            _logSource.LogError(formatted);
            RecordLine(formatted);
        }
    }

    /// <summary>
    /// outputs a formatted error message to the log
    /// </summary>
    /// <param name="message"></param>
    public void Error(string context, Exception exception)
    {
        IEnumerable<string> lines = exception.ToString().Split([Environment.NewLine], StringSplitOptions.None);

        var tab = new string('-', Math.Max(1, (_indent * 2) - 5));

        foreach (var l in lines.Prepend(context))
        {
            var formatted = $"-ERROR{tab} {l}";
            _logSource.LogError(formatted);
            RecordLine(formatted);
        }
    }

    /// <summary>
    /// for debugging, logs an error if the target is null.
    /// Returns true if the target is null, false otherwise.
    /// </summary>
    /// <param name="line"></param>
    public bool IsNull(object target, string name = null)
    {
        var isNull = target == null;
        if (isNull)
        {
            Error($"{name} is null");
        }
        return isNull;
    }

    /// <summary>
    /// outputs to the log
    /// </summary>
    /// <param name="line"></param>
    public void Message([System.Runtime.CompilerServices.CallerMemberName] string line = "")
    {
        if (line == null) line = "null";

        var lines = line.Split([Environment.NewLine], StringSplitOptions.None);
        var tab = new string(' ', _indent * 2);

        foreach (var l in lines)
        {
            var formatted = tab + l;
            _logSource.LogInfo(formatted);
            RecordLine(formatted);
        }
    }

    /// <summary>
    /// outputs to the log
    /// </summary>
    /// <param name="line"></param>
    public void Message(IEnumerable values) => Message(values == null ? null : $"[{string.Join(", ", values)}]");

    public void Warning(string line)
    {
        if (line == null) line = "null";

        var lines = line.Split([Environment.NewLine], StringSplitOptions.None);
        var tab = new string(' ', _indent * 2);

        foreach (var l in lines)
        {
            var formatted = tab + l;
            _logSource.LogWarning(formatted);
            RecordLine($"-WARNING {formatted}");
        }
    }

    public void SaveChange(string message)
    {
        if (message == null) message = "null";

        _saveChanges.Add(message);

        var lines = message.Split([Environment.NewLine], StringSplitOptions.None);
        var tab = new string(' ', _indent * 2);

        foreach (var l in lines)
        {
            var formatted = $"-SAVE_CHANGE {tab}{l}";
            _logSource.LogInfo(formatted);
            RecordLine(formatted);
        }
    }

    public void LogMissingIdError(string descriptor, RelativeId id) => LogMissingIdError(descriptor, id.LocalId, id.SourceId);

    public void LogMissingIdError(string descriptor, int localId, int SourceId) => Message($"{descriptor} with local id {localId} and mod id {SourceId}, but no mod with that id exists. Make sure you're obtaining your mod ids correctly by looking the mod up from the {nameof(ModInterface)}.");

    public void DisplayErrors()
    {
        if (_errors.Any())
        {
            ErrorPopup.Show(string.Join("\n\n", _errors));
            _errors.Clear();
        }
    }

    public void DisplaySaveChanges()
    {
        if (_saveChanges.Any())
        {
            SaveChangesPopup.Show(string.Join("\n\n", _saveChanges));
            _saveChanges.Clear();
        }
    }

    /// <summary>
    /// Returns a snapshot of the most recent formatted log lines.
    /// </summary>
    public string[] GetRecentLines()
    {
        lock (_recentLock)
        {
            return _recentLines.ToArray();
        }
    }

    private void RecordLine(string line)
    {
        lock (_recentLock)
        {
            if (_recentLines.Count >= MAX_RECENT_LINES)
            {
                _recentLines.Dequeue();
            }

            _recentLines.Enqueue(line);
        }

        LogWritten?.Invoke(line);
    }
}
