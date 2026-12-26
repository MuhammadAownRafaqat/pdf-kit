using System.Text.Json;
using Windows.Storage;

namespace PdfKit.App.Services;

/// <summary>One entry of the recent files list.</summary>
public sealed class RecentFileEntry
{
    public string Path { get; set; } = string.Empty;

    public string Tool { get; set; } = string.Empty;

    public DateTimeOffset When { get; set; } = DateTimeOffset.Now;
}

/// <summary>
/// Keeps the recent files list in a small JSON file in the app's local folder.
/// </summary>
public static class RecentFilesService
{
    private const int MaxEntries = 8;
    private static readonly object Gate = new();

    private static string StorePath
        => System.IO.Path.Combine(ApplicationData.Current.LocalFolder.Path, "recent-files.json");

    public static IReadOnlyList<RecentFileEntry> Load()
    {
        lock (Gate)
        {
            return LoadUnsafe();
        }
    }

    public static void Add(string path, string tool)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        lock (Gate)
        {
            var list = LoadUnsafe().ToList();
            list.RemoveAll(entry => string.Equals(entry.Path, path, StringComparison.OrdinalIgnoreCase));
            list.Insert(0, new RecentFileEntry { Path = path, Tool = tool, When = DateTimeOffset.Now });
            SaveUnsafe(list.Take(MaxEntries));
        }
    }

    public static void Remove(string path)
    {
        lock (Gate)
        {
            var list = LoadUnsafe().Where(entry => !string.Equals(entry.Path, path, StringComparison.OrdinalIgnoreCase)).ToList();
            SaveUnsafe(list);
        }
    }

    public static void Clear()
    {
        lock (Gate)
        {
            SaveUnsafe(Array.Empty<RecentFileEntry>());
        }
    }

    private static List<RecentFileEntry> LoadUnsafe()
    {
        try
        {
            if (!File.Exists(StorePath))
                return new List<RecentFileEntry>();

            var json = File.ReadAllText(StorePath);
            var entries = JsonSerializer.Deserialize<List<RecentFileEntry>>(json) ?? new List<RecentFileEntry>();
            return entries
                .Where(entry => !string.IsNullOrWhiteSpace(entry.Path))
                .Take(MaxEntries)
                .ToList();
        }
        catch
        {
            return new List<RecentFileEntry>();
        }
    }

    private static void SaveUnsafe(IEnumerable<RecentFileEntry> entries)
    {
        try
        {
            var json = JsonSerializer.Serialize(entries.ToList(), new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(StorePath, json);
        }
        catch
        {
            // A broken recent files list must never stop the app.
        }
    }
}
