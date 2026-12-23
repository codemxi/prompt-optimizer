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

    public Task<object> InvokeAsync(string type, JsonElement? payload, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            if (type == "optimize") return HandleOptimizeAsync(payload, cancellationToken);

            object data = type switch
            {
                "init" => BuildInitPayload(),
                "cancel" => HandleCancel(),
                "saveSettings" => HandleSaveSettings(payload),
                "resetPaths" => HandleResetPaths(),
                "deleteHistory" => HandleDeleteHistory(payload),
                "clearHistory" => HandleClearHistory(),
                _ => throw new InvalidOperationException($"Unbekannte Aktion: {type}")
            };
            return Task.FromResult(data);
        }
    }

    private object BuildInitPayload() => new
    {
        settings = _settings,
        history = _history,
        historyError = _historyError,
        cliStatus = BuildCliStatus()
    };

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
            throw new ArgumentException("Bitte gib zuerst einen Prompt-Entwurf ein.");
        }

        var fullPrompt = PromptBuilder.Build(rawPrompt, req.Mode, req.PreviousOptimizedPrompt);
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
                    historyError = $"Das Ergebnis konnte nicht im Verlauf gespeichert werden: {ex.Message}";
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
            throw new ArgumentException("Bitte ein Timeout zwischen 15 und 600 Sekunden angeben.");
        }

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
            throw new ArgumentException("Fehlende Nutzdaten für die Anfrage.");
        }
        return payload.Value.Deserialize<T>(JsonOptions)
            ?? throw new ArgumentException("Ungültige Nutzdaten für die Anfrage.");
    }

    private sealed record OptimizePayload(string Prompt, CliProvider Provider, PromptMode Mode, string? PreviousOptimizedPrompt);
    private sealed record DeleteHistoryPayload(string Id);
}
