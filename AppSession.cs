using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PromptOptimizer;

/// <summary>One desktop window's commands and state, shared by the Windows and WebKit hosts.</summary>
public sealed class AppSession
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private readonly Lock _sync = new();
    private readonly AppStorage _storage;
    private AppSettings _settings;
    private List<HistoryItem> _history;
    private string? _historyError;
    private CancellationTokenSource? _runCts;
    private readonly UpdateService _updates = new();
    private bool _checking;
    public bool Installing { get; private set; }
    public bool RestartPending { get; private set; }

    public AppSession(AppStorage? storage = null)
    {
        _storage = storage ?? new AppStorage();
        _settings = _storage.LoadSettings();
        _history = _storage.LoadHistory(out _historyError);
    }

    public void Cancel()
    {
        lock (_sync) _runCts?.Cancel();
    }

    // The file picker and boot errors must work before the embedded UI can render.
    public string NativeText(string key)
    {
        var language = _settings.Language.Length == 0
            ? System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
            : _settings.Language;
        if (UiLabels.LanguageName(language) is null) language = "en";
        using var stream = typeof(AppSession).Assembly.GetManifestResourceStream($"ui.{language}.json")
            ?? throw new InvalidDataException("Missing language resources.");
        using var json = JsonDocument.Parse(stream);
        return json.RootElement.GetProperty(key).GetString()!;
    }

    public Task<object> InvokeAsync(string type, JsonElement? payload, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            if (Installing) throw new UpdateException("errUpdateBusy");
            if (type is "checkUpdate" or "installUpdate")
            {
                if (_checking || _runCts != null) throw new UpdateException("errUpdateBusy");
                return HandleUpdateAsync(type == "installUpdate");
            }
            if (type == "optimize") return HandleOptimizeAsync(payload, cancellationToken);

            object data = type switch
            {
                "init" => BuildInitPayload(),
                "cancel" => HandleCancel(),
                "saveSettings" => HandleSaveSettings(payload),
                "resetPaths" => HandleResetPaths(),
                "deleteHistory" => HandleDeleteHistory(payload),
                "clearHistory" => HandleClearHistory(),
                _ => throw new InvalidOperationException($"Unknown action: {type}")
            };
            return Task.FromResult(data);
        }
    }

    private object BuildInitPayload() => new
    {
        version = UpdateService.Current.ToString(),
        updateFailed = UpdateWorker.Failed,
        settings = _settings,
        history = _history,
        historyError = _historyError == null ? null : "errHistoryLoad",
        cliStatus = BuildCliStatus()
    };

    private async Task<object> HandleUpdateAsync(bool install)
    {
        _checking = true;
        Installing = install;
        try
        {
            if (!install) return await _updates.CheckAsync();
            await _updates.InstallAsync();
            lock (_sync) RestartPending = true;
            return new { restarting = true };
        }
        finally
        {
            lock (_sync)
            {
                _checking = false;
                if (!RestartPending) Installing = false;
            }
        }
    }

    private object BuildCliStatus() => new
    {
        codex = CliRunner.ResolveBinary(CliProvider.Codex, _settings),
        antigravity = CliRunner.ResolveBinary(CliProvider.Antigravity, _settings)
    };

    // Started inside _sync. Release the lock while the external CLI is running.
    private async Task<object> HandleOptimizeAsync(JsonElement? payload, CancellationToken cancellationToken)
    {
        var req = DeserializePayload<OptimizePayload>(payload);
        var rawPrompt = req.Prompt?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(rawPrompt))
        {
            throw new ArgumentException("Enter a prompt first.", nameof(req.Prompt));
        }

        var language = _settings.Language.Length > 0 ? _settings.Language : req.Language ?? "en";
        var fullPrompt = PromptBuilder.Build(rawPrompt, req.Mode, req.PreviousOptimizedPrompt, language);
        var isRefinement = !string.IsNullOrWhiteSpace(req.PreviousOptimizedPrompt);

        var settings = _settings with { LastProvider = req.Provider, LastMode = req.Mode };
        _storage.SaveSettings(settings);
        _settings = settings;

        _runCts?.Cancel();
        using var run = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _runCts = run;
        try
        {
            var runResult = await CliRunner.OptimizeAsync(req.Provider, fullPrompt, settings, run.Token);

            var item = new HistoryItem
            {
                Provider = runResult.Provider,
                Mode = req.Mode,
                OriginalPrompt = rawPrompt,
                OptimizedPrompt = runResult.Result.OptimizedPrompt,
                Improvements = runResult.Result.Improvements,
                Notes = runResult.Result.Notes,
                DurationSeconds = runResult.DurationSeconds,
                IsRefinement = isRefinement,
                PreviousPrompt = isRefinement ? req.PreviousOptimizedPrompt : null
            };

            lock (_sync)
            {
                run.Token.ThrowIfCancellationRequested();
                // A storage problem must not cost the user the finished result.
                string? historyError = null;
                try
                {
                    _history = _storage.AddHistory(item);
                    _historyError = null;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    historyError = "errHistorySave";
                }

                return new { item, history = _history, historyError };
            }
        }
        finally
        {
            lock (_sync)
            {
                if (_runCts == run) _runCts = null;
            }
        }
    }

    private object HandleCancel()
    {
        _runCts?.Cancel();
        return new { cancelled = true };
    }

    private object HandleSaveSettings(JsonElement? payload)
    {
        var incoming = DeserializePayload<AppSettings>(payload);
        if (incoming.TimeoutSeconds < 15 || incoming.TimeoutSeconds > 600)
        {
            throw new ArgumentException("Timeout must be between 15 and 600 seconds.", nameof(AppSettings.TimeoutSeconds));
        }
        if (incoming.Language != "" && UiLabels.LanguageName(incoming.Language) == null)
            throw new ArgumentException("Unsupported language.", nameof(AppSettings.Language));

        incoming.CodexPath = incoming.CodexPath?.Trim() ?? string.Empty;
        incoming.AntigravityPath = incoming.AntigravityPath?.Trim() ?? string.Empty;
        incoming.CodexModel = incoming.CodexModel?.Trim() ?? string.Empty;
        incoming.AntigravityModel = incoming.AntigravityModel?.Trim() ?? string.Empty;
        return Save(incoming);
    }

    private object HandleResetPaths() =>
        Save(_settings with { CodexPath = string.Empty, AntigravityPath = string.Empty });

    private object Save(AppSettings settings)
    {
        _storage.SaveSettings(settings);
        _settings = settings;
        return new { settings, cliStatus = BuildCliStatus() };
    }

    private object HandleDeleteHistory(JsonElement? payload)
    {
        var req = DeserializePayload<DeleteHistoryPayload>(payload);
        _history = _storage.DeleteHistory(req.Id);
        _historyError = null;
        return new { history = _history };
    }

    private object HandleClearHistory()
    {
        _history = _storage.ClearHistory();
        _historyError = null;
        return new { history = _history };
    }

    internal static T DeserializePayload<T>(JsonElement? payload)
    {
        if (payload is null || payload.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            throw new ArgumentException("Missing request payload.");
        }
        return payload.Value.Deserialize<T>(JsonOptions)
            ?? throw new ArgumentException("Invalid request payload.");
    }

    // Return stable translation keys. Provider stderr, paths and other private details stay off the bridge.
    public static string ErrorCode(string action, Exception error) => (action, error) switch
    {
        (_, UpdateException update) => update.Code,
        ("checkUpdate", _) => "errUpdateCheck",
        ("installUpdate", UnauthorizedAccessException) => "errUpdatePermission",
        ("installUpdate", _) => "errUpdateInstall",
        (_, OperationCanceledException) => "errCancelled",
        ("copyText", _) => "errClipboard",
        ("deleteHistory" or "clearHistory", _) => "errHistorySave",
        (_, ArgumentException { ParamName: nameof(AppSettings.TimeoutSeconds) }) => "errTimeoutSetting",
        ("saveSettings" or "resetPaths", _) => "errSettings",
        ("optimize", ArgumentException { ParamName: "Prompt" }) => "errEmpty",
        ("optimize", ArgumentException { ParamName: "userInput" }) => "errLength",
        ("optimize", FileNotFoundException) => "errMissingCli",
        ("optimize", TimeoutException) => "errTimeout",
        ("optimize", ProviderResponseException ex) => ex.Code,
        ("optimize", JsonException or ArgumentException) => "errInvalid",
        ("optimize", _) => "errCliFailed",
        _ => "errInvalid"
    };

    private sealed record OptimizePayload(string Prompt, CliProvider Provider, PromptMode Mode, string? PreviousOptimizedPrompt, string? Language = null);
    private sealed record DeleteHistoryPayload(string Id);
}
