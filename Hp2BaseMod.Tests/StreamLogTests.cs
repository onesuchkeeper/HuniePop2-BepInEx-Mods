using System;
using System.IO;
using Xunit;

namespace Hp2BaseMod.Tests;

public class StreamLogTests
{
    [Fact]
    public void MakeIndent_IndentsOnCreateAndRestoresOnDispose()
    {
        using var writer = new StringWriter();
        using var log = new StreamLog(writer, leaveOpen: true);

        log.Message("outer");
        using (log.MakeIndent("section"))
        {
            log.Message("inner");
        }
        log.Message("after");

        var lines = writer.ToString().Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(new[]
        {
            "outer",
            "section",
            "  inner",
            "after",
        }, lines);
    }

    [Fact]
    public void Debug_RespectsShowDebugFlag()
    {
        using var writer = new StringWriter();
        using var log = new StreamLog(writer, leaveOpen: true);

        log.ShowDebug = false;
        log.Debug("hidden");
        Assert.Equal(string.Empty, writer.ToString());

        log.ShowDebug = true;
        log.Debug("visible");
        Assert.Contains("visible", writer.ToString());
    }

    [Fact]
    public void WarningAndError_FormatAsExpected()
    {
        using var writer = new StringWriter();
        using var log = new StreamLog(writer, leaveOpen: true);

        log.Warning("careful");
        log.Error("broken");
        log.SaveChange("trimmed inventory");

        var output = writer.ToString();
        Assert.Contains("WARNING: careful", output);
        Assert.Contains("-ERROR- broken", output);
        Assert.Contains("SAVE_CHANGE: trimmed inventory", output);
    }
}
