using System.IO;
using System.Text.Json;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Xunit;

namespace Universal3DHub.Tests;

public sealed class DazLibraryIndexServiceTests
{
    private static string CreateSampleLibraryRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), $"U3DH_DazLib_{Guid.NewGuid():N}");
        CreateEmptyFile(Path.Combine(root, "People", "Genesis 8 Female", "Clothing", "Footwear", "Leather_Footwear.duf"));
        CreateEmptyFile(Path.Combine(root, "People", "Genesis 8 Female", "Accessories", "Headwear", "Crown_Headwear.duf"));
        CreateEmptyFile(Path.Combine(root, "People", "Genesis 8 Female", "Clothing", "Full_Body_Armor.duf"));
        CreateEmptyFile(Path.Combine(root, "People", "Genesis 8 Female", "Morphs", "Fantasy", "Elf_Ear.duf"));
        CreateEmptyFile(Path.Combine(root, "People", "Genesis 9", "Morphs", "ElfEars_G9F.duf"));
        CreateEmptyFile(Path.Combine(root, "People", "Genesis 8 Male", "Clothing", "Underwear", "Boxer_Briefs.duf"));
        CreateEmptyFile(Path.Combine(root, "People", "Genesis 8 Female", "Shoes", "High_Heel_Boots.duf"));
        CreateEmptyFile(Path.Combine(root, "Props", "Furniture", "Velvet_Sofa.duf"));
        // Служебные каталоги data/ и Runtime/ не должны попадать в индекс
        CreateEmptyFile(Path.Combine(root, "data", "Internal", "Secret_Ear.duf"));
        CreateEmptyFile(Path.Combine(root, "Runtime", "Textures", "Ignore_Ear.duf"));
        return root;
    }

    private static void CreateEmptyFile(string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
        File.WriteAllText(path, "{}");
    }

    [Fact]
    public async Task SearchAsync_WordTokenMatch_DoesNotMatchFootwearOrHeadwearForEar()
    {
        var libRoot = CreateSampleLibraryRoot();
        var indexPath = Path.Combine(libRoot, "_cache", "daz_library_index.json");
        try
        {
            var service = new DazLibraryIndexService();
            var result = await service.SearchAsync([libRoot], "ear", indexFilePath: indexPath);

            Assert.False(result.IndexWasEmpty);
            Assert.Equal(8, result.IndexedEntryCount);
            Assert.Equal(2, result.Matches.Count);

            var fileNames = result.Matches.Select(m => m.Entry.FileName).ToList();
            Assert.Contains("Elf_Ear.duf", fileNames);
            Assert.Contains("ElfEars_G9F.duf", fileNames);
            Assert.DoesNotContain("Leather_Footwear.duf", fileNames);
            Assert.DoesNotContain("Crown_Headwear.duf", fileNames);
            Assert.DoesNotContain("Secret_Ear.duf", fileNames);
            Assert.DoesNotContain("Ignore_Ear.duf", fileNames);
            Assert.True(File.Exists(indexPath));
        }
        finally
        {
            Directory.Delete(libRoot, recursive: true);
        }
    }

    [Fact]
    public async Task SearchAsync_FiltersAccuratelyByCategoryGenerationAndGender()
    {
        var libRoot = CreateSampleLibraryRoot();
        var indexPath = Path.Combine(libRoot, "_cache", "daz_library_index.json");
        try
        {
            var service = new DazLibraryIndexService();

            var g9Ears = await service.SearchAsync(
                [libRoot],
                "ear",
                new DazLibrarySearchFilter(Category: "morph", Generation: "G9", Gender: "female"),
                indexFilePath: indexPath);
            Assert.Single(g9Ears.Matches);
            Assert.Equal("ElfEars_G9F.duf", g9Ears.Matches[0].Entry.FileName);

            var g8Clothing = await service.SearchAsync(
                [libRoot],
                "",
                new DazLibrarySearchFilter(Category: "clothing", Generation: "Genesis 8"),
                indexFilePath: indexPath);
            Assert.Single(g8Clothing.Matches);
            Assert.Equal("Full_Body_Armor.duf", g8Clothing.Matches[0].Entry.FileName);

            var shoes = await service.SearchAsync(
                [libRoot],
                "boots",
                new DazLibrarySearchFilter(Category: "shoes"),
                indexFilePath: indexPath);
            Assert.Single(shoes.Matches);
            Assert.Equal("High_Heel_Boots.duf", shoes.Matches[0].Entry.FileName);
        }
        finally
        {
            Directory.Delete(libRoot, recursive: true);
        }
    }

    [Fact]
    public async Task GetOrBuildIndexAsync_ReloadsPersistedJsonSnapshotFromDisk()
    {
        var libRoot = CreateSampleLibraryRoot();
        var indexPath = Path.Combine(libRoot, "_cache", "daz_library_index.json");
        try
        {
            var firstService = new DazLibraryIndexService();
            var built = await firstService.GetOrBuildIndexAsync([libRoot], indexFilePath: indexPath);
            Assert.Equal(8, built.Entries.Count);

            // Второй инстанс сервиса без прогретого кэша в памяти читает JSON с диска
            var coldService = new DazLibraryIndexService();
            var reloaded = await coldService.SearchAsync([libRoot], "sofa", indexFilePath: indexPath);

            Assert.False(reloaded.IndexWasEmpty);
            Assert.Single(reloaded.Matches);
            Assert.Equal("Velvet_Sofa.duf", reloaded.Matches[0].Entry.FileName);
            Assert.Equal("furniture", reloaded.Matches[0].Entry.Category);
        }
        finally
        {
            Directory.Delete(libRoot, recursive: true);
        }
    }

    [Fact]
    public async Task LiveBridge_SearchDazLibraryAsync_UsesCustomIndexBeforeDazBridge()
    {
        var libRoot = CreateSampleLibraryRoot();
        var indexPath = Path.Combine(libRoot, "_cache", "daz_library_index.json");
        try
        {
            var bridge = new LiveBridgeService(new ProcessRunnerService(), new DazLibraryIndexService(), indexPath);
            var settings = new AppSettings
            {
                DazCustomLibrary1Dir = libRoot
            };

            var res = await bridge.SearchDazLibraryAsync(
                "ear",
                settings,
                CancellationToken.None,
                category: "morph",
                generation: "G8");

            Assert.True(res.Ok);
            Assert.NotNull(res.DataJson);

            using var doc = JsonDocument.Parse(res.DataJson!);
            Assert.Equal("daz_library_index", doc.RootElement.GetProperty("source").GetString());
            var matches = doc.RootElement.GetProperty("matches");
            Assert.Equal(1, matches.GetArrayLength());
            Assert.Equal("Elf_Ear.duf", matches[0].GetProperty("fileName").GetString());
        }
        finally
        {
            Directory.Delete(libRoot, recursive: true);
        }
    }
}
