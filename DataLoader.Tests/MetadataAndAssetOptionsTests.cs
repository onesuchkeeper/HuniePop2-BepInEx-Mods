using System;
using System.IO;
using System.Linq;
using DataLoader.GameData.Metadata;
using Hp2BaseMod.JsonData.Common;
using Hp2BaseMod.JsonData.Metadata;
using UnityEngine;
using Xunit;

namespace DataLoader.Tests;

public class MetadataAndAssetOptionsTests
{
    [Fact]
    public void ModMetadataManager_SaveAndLoad_PreservesPathRootsAndRegistersTokens()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "dl_meta_test_" + Guid.NewGuid().ToString("N"));
        var modDir = Path.Combine(tempRoot, "Mod");
        var ostDir = Path.Combine(tempRoot, "OST");
        var dacDir = Path.Combine(tempRoot, "DAC");
        Directory.CreateDirectory(modDir);
        Directory.CreateDirectory(ostDir);
        Directory.CreateDirectory(dacDir);

        File.WriteAllText(Path.Combine(ostDir, "track01.wav"), string.Empty);
        File.WriteAllText(Path.Combine(dacDir, "bg.png"), string.Empty);

        var prevFolders = ModMetadataManager.ResolvedAssetFolders.ToList();
        var prevBundles = ModMetadataManager.ResolvedAssetBundles.ToList();
        var prevRoots = ModMetadataManager.ResolvedPathRoots.ToDictionary(k => k.Key, v => v.Value);

        try
        {
            ModMetadataManager.ResolvedAssetFolders.Clear();
            ModMetadataManager.ResolvedAssetBundles.Clear();
            ModMetadataManager.ResolvedPathRoots.Clear();

            ModMetadataManager.SetPathRoot("ost", ostDir);
            ModMetadataManager.SetPathRoot("dac", dacDir);

            var metaPath = Path.Combine(modDir, "metadata.json");
            ModMetadataManager.SaveToFile(metaPath);

            var json = File.ReadAllText(metaPath);
            Assert.Contains("PathRoots", json);
            var parsedMeta = Newtonsoft.Json.JsonConvert.DeserializeObject<ModMetadataJson>(json);
            Assert.Equal(@"..\OST", parsedMeta.PathRoots["ost"]);

            ModMetadataManager.ResolvedPathRoots.Clear();
            ModMetadataManager.LoadFromFileIfExists(metaPath);

            Assert.True(ModMetadataManager.ResolvedPathRoots.ContainsKey("ost"));
            Assert.Equal(Path.GetFullPath(ostDir), ModMetadataManager.ResolvedPathRoots["ost"]);
            Assert.Equal(
                Path.GetFullPath(Path.Combine(ostDir, "track01.wav")),
                ModPathUtility.ResolvePath(modDir, "${ost}/track01.wav"));

            ModMetadataManager.RescanCatalog();
            var audioEntry = Assert.Single(ModAssetCatalog.AudioEntries, e => e.TokenName == "ost");
            Assert.Equal("track01.wav", audioEntry.TokenRelativePath);
            Assert.Equal("[Root:${ost}] track01.wav", audioEntry.DisplayName);

            var spriteEntry = Assert.Single(ModAssetCatalog.SpriteEntries, e => e.TokenName == "dac");
            Assert.Equal("bg.png", spriteEntry.TokenRelativePath);
            Assert.Equal("[Root:${dac}] bg.png", spriteEntry.DisplayName);

            // Verify FromUnity emits ${token}/... when origin has TokenName + TokenRelativePath
            var stubClip = (AudioClip)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(AudioClip));
            ModAssetCatalog.RegisterAudioSource(stubClip, audioEntry.FullFilePath, null, "track01", audioEntry.TokenName, audioEntry.TokenRelativePath);
            var exportedClip = AudioClipJson.FromUnity(stubClip);
            Assert.Equal("${ost}/track01.wav", exportedClip.Path);
            Assert.True(exportedClip.IsExternal);
        }
        finally
        {
            ModMetadataManager.ResolvedAssetFolders.Clear();
            ModMetadataManager.ResolvedAssetFolders.AddRange(prevFolders);
            ModMetadataManager.ResolvedAssetBundles.Clear();
            ModMetadataManager.ResolvedAssetBundles.AddRange(prevBundles);
            ModMetadataManager.ResolvedPathRoots.Clear();
            foreach (var kv in prevRoots)
            {
                ModMetadataManager.SetPathRoot(kv.Key, kv.Value);
            }
            Directory.Delete(tempRoot, true);
        }
    }
}
