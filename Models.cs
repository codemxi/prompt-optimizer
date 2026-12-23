using System.Text.Json.Serialization;

namespace PromptOptimizer;

public enum CliProvider
{
    Codex,
    Antigravity
}

public enum PromptMode
{
    Allgemein,
    Coding,
    Bild
}

public sealed record OptimizationResult(
    [property: JsonPropertyName("optimized_prompt")] string OptimizedPrompt,
    [property: JsonPropertyName("improvements")] List<string> Improvements,
    [property: JsonPropertyName("notes")] string Notes);

public sealed record CliRunResult(
    OptimizationResult Result,
    double DurationSeconds,
    CliProvider Provider);

public sealed class HistoryItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
    public CliProvider Provider { get; set; }
    public PromptMode Mode { get; set; }
    public string OriginalPrompt { get; set; } = string.Empty;
    public string OptimizedPrompt { get; set; } = string.Empty;
    public List<string> Improvements { get; set; } = [];
    public string Notes { get; set; } = string.Empty;
    public double DurationSeconds { get; set; }
    public bool IsRefinement { get; set; }

    /// <summary>Base prompt of a refinement, needed to run it again. Null for drafts and older entries.</summary>
    public string? PreviousPrompt { get; set; }
}

public sealed record AppSettings
{
    // Older profiles used the German UI. New profiles follow the system by default.
    public string Language { get; set; } = "de";
    public CliProvider LastProvider { get; set; } = CliProvider.Codex;
    public PromptMode LastMode { get; set; } = PromptMode.Allgemein;
    public string CodexPath { get; set; } = string.Empty;
    public string AntigravityPath { get; set; } = string.Empty;
    public string CodexModel { get; set; } = string.Empty;
    public string AntigravityModel { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 120;
}

public static class UiLabels
{
    public static string? LanguageName(string? code) => code switch
    {
        "de" => "Deutsch",
        "en" => "Englisch",
        "zh" => "vereinfachtem Chinesisch",
        "hi" => "Hindi",
        "es" => "Spanisch",
        "ar" => "modernem Hocharabisch",
        "fr" => "Französisch",
        "bn" => "Bengalisch",
        "pt" => "Portugiesisch",
        "id" => "Indonesisch",
        "ur" => "Urdu",
        _ => null
    };

    public static string ToDisplay(this CliProvider provider) => provider switch
    {
        CliProvider.Codex => "Codex",
        CliProvider.Antigravity => "Antigravity",
        _ => provider.ToString()
    };

    public static string ToDisplay(this PromptMode mode) => mode switch
    {
        PromptMode.Allgemein => "Allgemein",
        PromptMode.Coding => "Coding",
        PromptMode.Bild => "Bild",
        _ => mode.ToString()
    };
}
