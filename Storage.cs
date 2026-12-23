using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PromptOptimizer;

public sealed class AppStorage
{
    public const int MaxHistoryItems = 100;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _settingsPath;
    private readonly string _historyPath;

    public AppStorage(string? baseDirectory = null)
    {
        var dir = baseDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PromptOptimizer");
        if (OperatingSystem.IsWindows())
            Directory.CreateDirectory(dir);
        else
            Directory.CreateDirectory(dir, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        _settingsPath = Path.Combine(dir, "settings.json");
        _historyPath = Path.Combine(dir, "history.json");
    }

    public AppSettings LoadSettings()
    {
        var settings = ReadJson<AppSettings>(_settingsPath) ?? new AppSettings { Language = "" };
        if (UiLabels.LanguageName(settings.Language) is null) settings.Language = "";
        settings.TimeoutSeconds = Math.Clamp(settings.TimeoutSeconds <= 0 ? 120 : settings.TimeoutSeconds, 15, 600);
        settings.CodexPath ??= string.Empty;
        settings.AntigravityPath ??= string.Empty;
        settings.CodexModel ??= string.Empty;
        settings.AntigravityModel ??= string.Empty;
        return settings;
    }

    public void SaveSettings(AppSettings settings) => WriteJsonAtomic(_settingsPath, settings);

    /// <summary>Reads the history for display. An unreadable file yields an empty list but is never overwritten.</summary>
    public List<HistoryItem> LoadHistory() => LoadHistory(out _);

    public List<HistoryItem> LoadHistory(out string? error)
    {
        error = null;
        try
        {
            return WithHistoryLock(ReadHistory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            error = ex.Message;
            return [];
        }
    }

    public List<HistoryItem> AddHistory(HistoryItem item) =>
        UpdateHistory(items => items.Insert(0, item));

    public List<HistoryItem> DeleteHistory(string id) =>
        UpdateHistory(items => items.RemoveAll(x => x.Id == id));

    public List<HistoryItem> ClearHistory() =>
        UpdateHistory(items => items.Clear());

    // Always starts from the file, so a second window or a failed read cannot wipe existing entries.
    private List<HistoryItem> UpdateHistory(Action<List<HistoryItem>> change) => WithHistoryLock(() =>
    {
        var items = ReadHistory();
        change(items);
        var result = Normalize(items);
        WriteJsonAtomic(_historyPath, result);
        return result;
    });

    private List<HistoryItem> ReadHistory()
    {
        if (!File.Exists(_historyPath))
        {
            return [];
        }

        var json = File.ReadAllText(_historyPath);
        try
        {
            return Normalize(JsonSerializer.Deserialize<List<HistoryItem>>(json, JsonOptions) ?? []);
        }
        catch (JsonException)
        {
            // Keep the damaged file for manual recovery.
            File.Move(_historyPath, $"{_historyPath}.corrupt-{DateTime.Now:yyyyMMdd-HHmmssfff}");
            return [];
        }
    }

    private static List<HistoryItem> Normalize(IEnumerable<HistoryItem> items) => items
        .Where(x => x is not null && !string.IsNullOrWhiteSpace(x.OptimizedPrompt))
        .OrderByDescending(x => x.CreatedAt)
        .Take(MaxHistoryItems)
        .ToList();

    private static T WithHistoryLock<T>(Func<T> action)
    {
        var name = OperatingSystem.IsWindows() ? @"Local\PromptOptimizer.History" : "PromptOptimizer.History";
        using var mutex = new Mutex(false, name);
        bool acquired;
        try
        {
            acquired = mutex.WaitOne(TimeSpan.FromSeconds(3));
        }
        catch (AbandonedMutexException)
        {
            acquired = true;
        }

        if (!acquired)
        {
            throw new IOException("Another window is using the history file.");
        }

        try
        {
            return action();
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }

    private static T? ReadJson<T>(string path) where T : class
    {
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static void WriteJsonAtomic<T>(string path, T value)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        var json = JsonSerializer.Serialize(value, JsonOptions);
        try
        {
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            using (var stream = new FileStream(tempPath, options))
            using (var writer = new StreamWriter(stream))
                writer.Write(json);
            File.Move(tempPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(tempPath);
        }
    }
}
