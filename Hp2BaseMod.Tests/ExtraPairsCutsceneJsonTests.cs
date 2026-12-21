using System;
using System.IO;
using Hp2BaseMod.JsonData.Cutscenes;
using Hp2BaseMod.Serialization;
using Xunit;

namespace Hp2BaseMod.Tests;

public class ExtraPairsCutsceneJsonTests
{
    private sealed class ExtraPairsResolver : ISourceIdResolver
    {
        public string GetSourceGuid(int sourceId) => sourceId.ToString();

        public int GetSourceId(string sourceGuid) => sourceGuid switch
        {
            "HP2" => -1,
            "OSK.BepInEx.ExtraPairs" => 42,
            "OSK.BepInEx.HuniePopUltimate" => 77,
            _ => 0
        };
    }

    private static string FindExtraPairsCutscenesDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "ExtraPairs", "Cutscenes");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
            dir = dir.Parent;
        }
        return null;
    }

    [Fact]
    public void ExtraPairsCutsceneJsonFiles_DeserializeAndMapToRuntimeMods()
    {
        var dir = FindExtraPairsCutscenesDir();
        Assert.NotNull(dir);

        var files = Directory.GetFiles(dir, "*.json");
        Assert.Equal(10, files.Length);

        var resolver = new ExtraPairsResolver();
        foreach (var file in files)
        {
            var json = File.ReadAllText(file);
            var doc = DataSerializer.DeserializeDocument<CutsceneJson>(json, resolver);
            Assert.NotNull(doc?.Data);
            Assert.Contains("OSK.BepInEx.ExtraPairs", doc.Sources.Values);
            Assert.Contains("OSK.BepInEx.HuniePopUltimate", doc.Sources.Values);
            Assert.Equal(42, doc.Data.Id.SourceId);

            var mod = doc.Data.ToDataMod();
            Assert.NotNull(mod);
            Assert.NotEmpty(mod.Steps);
        }
    }
}
