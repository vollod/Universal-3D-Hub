using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed class DazLibraryEntry
{
    public string FullPath { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string LibraryRoot { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Generation { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string[] Tokens { get; set; } = [];
    public string[] FileNameTokens { get; set; } = [];
    public long LastWriteUtcTicks { get; set; }
}

public sealed class DazLibraryIndexSnapshot
{
    public int SchemaVersion { get; set; } = 1;
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    public List<string> LibraryRoots { get; set; } = [];
    public List<DazLibraryEntry> Entries { get; set; } = [];
}

public sealed record DazLibrarySearchFilter(
    string? Category = null,
    string? Generation = null,
    string? Gender = null,
    int Limit = 25);

public sealed record DazLibrarySearchMatch(DazLibraryEntry Entry, int Score);

public sealed record DazLibrarySearchResult(
    bool IndexWasEmpty,
    int IndexedEntryCount,
    long ElapsedMilliseconds,
    IReadOnlyList<DazLibrarySearchMatch> Matches);

/// <summary>
/// Быстрый локальный индексатор личных библиотек DAZ (.duf / .dsa / .dhdm).
/// Кэширует индекс в %LOCALAPPDATA%\Universal3DHub\daz_library_index.json и выполняет
/// токенный (по словам, не по подстрокам) поиск с фильтрацией по категории, поколению и полу.
/// </summary>
public sealed partial class DazLibraryIndexService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".duf",
        ".dsa",
        ".dhdm"
    };

    private static readonly HashSet<string> IgnoredDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "data",
        "runtime",
        ".git",
        "cloud",
        "thumbnails"
    };

    private static readonly TimeSpan DefaultCacheTtl = TimeSpan.FromHours(6);

    private readonly object _cacheLock = new();
    private DazLibraryIndexSnapshot? _cachedSnapshot;
    private string? _cachedSnapshotKey;

    public static string GetDefaultIndexFilePath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "Universal3DHub", "daz_library_index.json");
    }

    public static IReadOnlyList<string> ResolveLibraryRoots(AppSettings settings)
    {
        return new[] { settings.DazCustomLibrary1Dir, settings.DazCustomLibrary2Dir }
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Select(NormalizePathForStorage)
            .Where(Directory.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public async Task<DazLibraryIndexSnapshot> GetOrBuildIndexAsync(
        IReadOnlyList<string> libraryRoots,
        string? indexFilePath = null,
        bool forceRebuild = false,
        CancellationToken ct = default)
    {
        var normalizedRoots = libraryRoots
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Select(NormalizePathForStorage)
            .Where(Directory.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalizedRoots.Count == 0)
        {
            return new DazLibraryIndexSnapshot();
        }

        var targetPath = string.IsNullOrWhiteSpace(indexFilePath) ? GetDefaultIndexFilePath() : indexFilePath;
        var cacheKey = $"{targetPath}|{string.Join(";", normalizedRoots)}";

        if (!forceRebuild)
        {
            lock (_cacheLock)
            {
                if (_cachedSnapshot is not null
                    && string.Equals(_cachedSnapshotKey, cacheKey, StringComparison.OrdinalIgnoreCase)
                    && IsSnapshotFresh(_cachedSnapshot, normalizedRoots))
                {
                    return _cachedSnapshot;
                }
            }

            var diskSnapshot = await TryLoadSnapshotAsync(targetPath, ct).ConfigureAwait(false);
            if (diskSnapshot is not null && IsSnapshotFresh(diskSnapshot, normalizedRoots))
            {
                lock (_cacheLock)
                {
                    _cachedSnapshot = diskSnapshot;
                    _cachedSnapshotKey = cacheKey;
                }
                return diskSnapshot;
            }
        }

        var rebuilt = await Task.Run(() => ScanLibraryRoots(normalizedRoots, ct), ct).ConfigureAwait(false);
        await SaveSnapshotAsync(rebuilt, targetPath, ct).ConfigureAwait(false);

        lock (_cacheLock)
        {
            _cachedSnapshot = rebuilt;
            _cachedSnapshotKey = cacheKey;
        }

        return rebuilt;
    }

    public async Task<DazLibrarySearchResult> SearchAsync(
        IReadOnlyList<string> libraryRoots,
        string query,
        DazLibrarySearchFilter? filter = null,
        string? indexFilePath = null,
        bool forceRebuild = false,
        CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var snapshot = await GetOrBuildIndexAsync(libraryRoots, indexFilePath, forceRebuild, ct).ConfigureAwait(false);
        if (snapshot.Entries.Count == 0)
        {
            sw.Stop();
            return new DazLibrarySearchResult(
                IndexWasEmpty: true,
                IndexedEntryCount: 0,
                ElapsedMilliseconds: sw.ElapsedMilliseconds,
                Matches: []);
        }

        var matches = Search(snapshot, query, filter);
        sw.Stop();
        return new DazLibrarySearchResult(
            IndexWasEmpty: false,
            IndexedEntryCount: snapshot.Entries.Count,
            ElapsedMilliseconds: sw.ElapsedMilliseconds,
            Matches: matches);
    }

    public static IReadOnlyList<DazLibrarySearchMatch> Search(
        DazLibraryIndexSnapshot snapshot,
        string query,
        DazLibrarySearchFilter? filter = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        filter ??= new DazLibrarySearchFilter();
        var limit = filter.Limit <= 0 ? 25 : Math.Min(filter.Limit, 200);
        var queryTokens = TokenizeText(query);

        var requestedCategory = NormalizeCategoryFilter(filter.Category);
        var requestedGeneration = NormalizeGenerationFilter(filter.Generation);
        var requestedGender = NormalizeGenderFilter(filter.Gender);

        if (queryTokens.Length == 0
            && string.IsNullOrEmpty(requestedCategory)
            && string.IsNullOrEmpty(requestedGeneration)
            && string.IsNullOrEmpty(requestedGender))
        {
            return [];
        }

        var results = new List<DazLibrarySearchMatch>();
        foreach (var entry in snapshot.Entries)
        {
            if (!string.IsNullOrEmpty(requestedCategory)
                && !string.Equals(entry.Category, requestedCategory, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(requestedGeneration)
                && !string.Equals(entry.Generation, requestedGeneration, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(requestedGender)
                && !string.Equals(entry.Gender, requestedGender, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var score = ScoreEntry(entry, queryTokens);
            if (score <= 0)
            {
                continue;
            }

            results.Add(new DazLibrarySearchMatch(entry, score));
        }

        return results
            .OrderByDescending(m => m.Score)
            .ThenBy(m => m.Entry.RelativePath.Length)
            .ThenBy(m => m.Entry.FileName, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .ToArray();
    }

    public static string[] TokenizeText(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return [];
        }

        var expanded = CamelCaseBoundaryRegex().Replace(input, "$1 $2");
        expanded = DigitBoundaryRegex().Replace(expanded, "$1 $2");

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var tokens = new List<string>();
        foreach (Match match in WordTokenRegex().Matches(expanded))
        {
            var token = match.Value.ToLowerInvariant();
            if (seen.Add(token))
            {
                tokens.Add(token);
            }
        }

        // Добавляем компактные токены поколений (g8f / g9m / genesis8), если встречаются в сырой строке
        foreach (Match match in WordTokenRegex().Matches(input))
        {
            var rawToken = match.Value.ToLowerInvariant();
            if (seen.Add(rawToken))
            {
                tokens.Add(rawToken);
            }
        }

        return [.. tokens];
    }

    public static DazLibraryEntry CreateEntry(string libraryRoot, string fullPath, long lastWriteUtcTicks = 0)
    {
        var normalizedRoot = NormalizePathForStorage(libraryRoot);
        var normalizedFull = NormalizePathForStorage(fullPath);
        var relative = Path.GetRelativePath(normalizedRoot, normalizedFull).Replace('\\', '/');
        var fileName = Path.GetFileName(normalizedFull);
        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(normalizedFull);
        var relWithoutExt = Path.ChangeExtension(relative, null) ?? relative;

        var tokens = TokenizeText(relWithoutExt);
        var fileNameTokens = TokenizeText(fileNameWithoutExt);
        var generation = InferGeneration(relative, tokens);
        var gender = InferGender(relative, tokens);
        var category = InferCategory(relative, tokens);

        return new DazLibraryEntry
        {
            FullPath = normalizedFull,
            RelativePath = relative,
            FileName = fileName,
            LibraryRoot = normalizedRoot,
            Extension = Path.GetExtension(fileName).ToLowerInvariant(),
            Category = category,
            Generation = generation,
            Gender = gender,
            Tokens = tokens,
            FileNameTokens = fileNameTokens,
            LastWriteUtcTicks = lastWriteUtcTicks
        };
    }

    private static DazLibraryIndexSnapshot ScanLibraryRoots(List<string> normalizedRoots, CancellationToken ct)
    {
        var entries = new List<DazLibraryEntry>();
        var pendingDirs = new Queue<(string Root, string Dir)>();

        foreach (var root in normalizedRoots)
        {
            pendingDirs.Enqueue((root, root));
        }

        while (pendingDirs.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var (root, currentDir) = pendingDirs.Dequeue();

            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(currentDir);
            }
            catch
            {
                continue;
            }

            foreach (var file in files)
            {
                ct.ThrowIfCancellationRequested();
                var ext = Path.GetExtension(file);
                if (!SupportedExtensions.Contains(ext))
                {
                    continue;
                }

                long ticks = 0;
                try
                {
                    ticks = File.GetLastWriteTimeUtc(file).Ticks;
                }
                catch
                {
                    // Игнорируем ошибку чтения timestamp
                }

                entries.Add(CreateEntry(root, file, ticks));
            }

            IEnumerable<string> subDirs;
            try
            {
                subDirs = Directory.EnumerateDirectories(currentDir);
            }
            catch
            {
                continue;
            }

            foreach (var subDir in subDirs)
            {
                var name = Path.GetFileName(subDir);
                if (string.IsNullOrWhiteSpace(name) || IgnoredDirectoryNames.Contains(name))
                {
                    continue;
                }
                pendingDirs.Enqueue((root, subDir));
            }
        }

        return new DazLibraryIndexSnapshot
        {
            SchemaVersion = 1,
            GeneratedAtUtc = DateTime.UtcNow,
            LibraryRoots = normalizedRoots,
            Entries = entries
        };
    }

    private static int ScoreEntry(DazLibraryEntry entry, string[] queryTokens)
    {
        if (queryTokens.Length == 0)
        {
            var filterScore = 10;
            if (!string.IsNullOrEmpty(entry.Generation)) filterScore += 2;
            if (!string.IsNullOrEmpty(entry.Category)) filterScore += 2;
            return filterScore;
        }

        var totalScore = 0;
        foreach (var q in queryTokens)
        {
            var tokenScore = ScoreTokenAgainstEntry(q, entry);
            if (tokenScore <= 0)
            {
                return 0;
            }
            totalScore += tokenScore;
        }

        if (string.Equals(entry.Extension, ".duf", StringComparison.OrdinalIgnoreCase))
        {
            totalScore += 5;
        }

        return totalScore;
    }

    private static int ScoreTokenAgainstEntry(string queryToken, DazLibraryEntry entry)
    {
        var best = 0;

        foreach (var fnToken in entry.FileNameTokens)
        {
            var s = MatchWordTokens(queryToken, fnToken);
            if (s > 0)
            {
                best = Math.Max(best, s + 40);
            }
        }

        foreach (var pathToken in entry.Tokens)
        {
            var s = MatchWordTokens(queryToken, pathToken);
            if (s > 0)
            {
                best = Math.Max(best, s);
            }
        }

        return best;
    }

    private static int MatchWordTokens(string queryToken, string candidateToken)
    {
        if (string.Equals(queryToken, candidateToken, StringComparison.Ordinal))
        {
            return 100;
        }

        if (queryToken.Length >= 3)
        {
            if (string.Equals(candidateToken, queryToken + "s", StringComparison.Ordinal)
                || string.Equals(candidateToken, queryToken + "es", StringComparison.Ordinal)
                || string.Equals(queryToken, candidateToken + "s", StringComparison.Ordinal)
                || string.Equals(queryToken, candidateToken + "es", StringComparison.Ordinal))
            {
                return 75;
            }
        }

        return 0;
    }

    private static bool IsSnapshotFresh(DazLibraryIndexSnapshot snapshot, IReadOnlyList<string> expectedRoots)
    {
        if (snapshot.Entries.Count == 0 || snapshot.LibraryRoots.Count != expectedRoots.Count)
        {
            return false;
        }

        for (var i = 0; i < expectedRoots.Count; i++)
        {
            if (!string.Equals(snapshot.LibraryRoots[i], expectedRoots[i], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return (DateTime.UtcNow - snapshot.GeneratedAtUtc) <= DefaultCacheTtl;
    }

    private static async Task<DazLibraryIndexSnapshot?> TryLoadSnapshotAsync(string path, CancellationToken ct)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<DazLibraryIndexSnapshot>(stream, JsonOptions, ct).ConfigureAwait(false);
        }
        catch
        {
            return null;
        }
    }

    private static async Task SaveSnapshotAsync(DazLibraryIndexSnapshot snapshot, string path, CancellationToken ct)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, snapshot, JsonOptions, ct).ConfigureAwait(false);
            }

            File.Move(tempPath, path, overwrite: true);
        }
        catch
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch
            {
                // Игнорируем ошибку удаления временного файла
            }
        }
    }

    private static string NormalizePathForStorage(string path)
    {
        var full = Path.GetFullPath(path.Trim());
        return full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace('\\', '/');
    }

    public static string? NormalizeGenerationFilter(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var norm = InferGeneration(raw, TokenizeText(raw));
        return string.IsNullOrEmpty(norm) ? raw.Trim().ToUpperInvariant() : norm;
    }

    public static string? NormalizeGenderFilter(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var t = raw.Trim().ToLowerInvariant();
        if (t is "f" or "female" or "woman" or "women" or "girl" or "ж" or "жен") return "female";
        if (t is "m" or "male" or "man" or "men" or "boy" or "м" or "муж") return "male";
        return t;
    }

    public static string? NormalizeCategoryFilter(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var t = raw.Trim().ToLowerInvariant();
        return t switch
        {
            "shoe" or "boots" or "heels" or "footwear" => "shoes",
            "morphs" or "shape" or "shapes" => "morph",
            "poses" => "pose",
            "props" => "prop",
            "accessory" => "accessories",
            "lingerie" or "panties" or "bra" => "underwear",
            "creatures" or "monster" or "fantasy" => "creature",
            "clothes" or "outfit" or "outfits" => "clothing",
            _ => t
        };
    }

    private static string InferGeneration(string relativePath, string[] tokens)
    {
        var lower = relativePath.ToLowerInvariant();
        if (lower.Contains("genesis 9", StringComparison.Ordinal) || lower.Contains("genesis9", StringComparison.Ordinal)
            || HasAnyToken(tokens, "g9", "g9f", "g9m", "genesis9"))
            return "G9";

        if (lower.Contains("genesis 8", StringComparison.Ordinal) || lower.Contains("genesis8", StringComparison.Ordinal)
            || lower.Contains("g8.1", StringComparison.Ordinal) || lower.Contains("g8_1", StringComparison.Ordinal)
            || HasAnyToken(tokens, "g8", "g8f", "g8m", "g81f", "g81m", "genesis8"))
            return "G8";

        if (lower.Contains("genesis 3", StringComparison.Ordinal) || lower.Contains("genesis3", StringComparison.Ordinal)
            || HasAnyToken(tokens, "g3", "g3f", "g3m", "genesis3"))
            return "G3";

        if (lower.Contains("genesis 2", StringComparison.Ordinal) || lower.Contains("genesis2", StringComparison.Ordinal)
            || HasAnyToken(tokens, "g2", "g2f", "g2m", "genesis2"))
            return "G2";

        if (lower.Contains("genesis 1", StringComparison.Ordinal) || lower.Contains("genesis1", StringComparison.Ordinal)
            || HasAnyToken(tokens, "g1", "genesis1", "genesis"))
            return "G1";

        return string.Empty;
    }

    private static string InferGender(string relativePath, string[] tokens)
    {
        var lower = relativePath.ToLowerInvariant();
        if (HasAnyToken(tokens, "female", "women", "woman", "girl", "g9f", "g8f", "g81f", "g3f", "g2f")
            || lower.Contains("g8.1f", StringComparison.Ordinal)
            || Regex.IsMatch(relativePath, @"\b(female|g[2389]f)\b", RegexOptions.IgnoreCase))
        {
            return "female";
        }

        if (HasAnyToken(tokens, "male", "men", "man", "boy", "g9m", "g8m", "g81m", "g3m", "g2m")
            || lower.Contains("g8.1m", StringComparison.Ordinal)
            || Regex.IsMatch(relativePath, @"\b(male|g[2389]m)\b", RegexOptions.IgnoreCase))
        {
            return "male";
        }

        return string.Empty;
    }

    private static string InferCategory(string relativePath, string[] tokens)
    {
        if (HasAnyToken(tokens, "underwear", "lingerie", "panties", "briefs", "bra", "bras", "bikini", "swimwear", "stockings"))
            return "underwear";

        if (HasAnyToken(tokens, "shoes", "shoe", "boots", "boot", "heels", "heel", "footwear", "sandals", "sneakers", "pumps"))
            return "shoes";

        if (HasAnyToken(tokens, "jewelry", "jewellery", "earring", "earrings", "necklace", "bracelet", "ring", "rings", "tiara", "crown", "pendant", "choker"))
            return "jewelry";

        if (HasAnyToken(tokens, "hair", "hairs", "ponytail", "braid", "braids", "bangs", "beard", "eyebrows", "lashes"))
            return "hair";

        if (HasAnyToken(tokens, "pose", "poses", "expression", "expressions", "animation", "animations", "aniblock"))
            return "pose";

        if (HasAnyToken(tokens, "morph", "morphs", "shape", "shapes", "slider", "sliders")
            || Path.GetExtension(relativePath).Equals(".dhdm", StringComparison.OrdinalIgnoreCase))
            return "morph";

        if (HasAnyToken(tokens, "furniture", "chair", "chairs", "sofa", "couch", "bed", "beds", "table", "tables", "desk", "throne", "bench", "stool"))
            return "furniture";

        if (HasAnyToken(tokens, "creature", "creatures", "monster", "monsters", "dragon", "centaur", "fairy", "harpy", "naga", "wings", "wing", "horn", "horns", "tail", "tails"))
            return "creature";

        if (HasAnyToken(tokens, "accessories", "accessory", "glasses", "sunglasses", "belt", "belts", "bag", "bags", "hat", "hats", "headwear", "gloves", "scarf", "cape", "cloak"))
            return "accessories";

        if (HasAnyToken(tokens, "prop", "props", "weapon", "weapons", "sword", "swords", "staff", "shield", "lamp", "lantern"))
            return "prop";

        if (HasAnyToken(tokens, "clothing", "clothes", "outfit", "outfits", "dress", "dresses", "shirt", "pants", "trousers", "jeans", "jacket", "skirt", "coat", "armor", "armour", "suit", "top", "bodysuit", "wardrobe"))
            return "clothing";

        return relativePath.Contains("/anatomy/", StringComparison.OrdinalIgnoreCase) ? "creature" : string.Empty;
    }

    private static bool HasAnyToken(string[] tokens, params string[] candidates)
    {
        foreach (var token in tokens)
        {
            foreach (var candidate in candidates)
            {
                if (string.Equals(token, candidate, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }
        return false;
    }

    [GeneratedRegex(@"([a-z])([A-Z])")]
    private static partial Regex CamelCaseBoundaryRegex();

    [GeneratedRegex(@"([a-zA-Z])([0-9])|([0-9])([a-zA-Z])")]
    private static partial Regex DigitBoundaryRegex();

    [GeneratedRegex(@"[a-zA-Z0-9]+")]
    private static partial Regex WordTokenRegex();
}
