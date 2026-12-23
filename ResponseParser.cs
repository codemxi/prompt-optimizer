using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace PromptOptimizer;

internal sealed class ProviderResponseException(string code, string message, Exception? inner = null)
    : InvalidOperationException(message, inner)
{
    public string Code { get; } = code;
}

public static partial class ResponseParser
{
    public const string OutputSchemaJson = """
        {
          "type": "object",
          "additionalProperties": false,
          "properties": {
            "optimized_prompt": { "type": "string" },
            "improvements": {
              "type": "array",
              "items": { "type": "string" }
            },
            "notes": { "type": "string" }
          },
          "required": ["optimized_prompt", "improvements", "notes"]
        }
        """;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static CliRunResult ParseRun(CliProvider provider, string events, double seconds, string? codexOutput = null)
    {
        var pages = new HashSet<string>(StringComparer.Ordinal);
        var searched = false;
        string? final = null;
        using var lines = new StringReader(events);
        while (lines.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            using var doc = JsonDocument.Parse(line, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var root = doc.RootElement;
            if (provider == CliProvider.Codex)
            {
                if (Field(root, "type") != "item.completed" || !root.TryGetProperty("item", out var item)) continue;
                var type = Field(item, "type");
                if (type == "agent_message" && Field(item, "phase") == "final_answer")
                {
                    final = Field(item, "text");
                    break;
                }
                if (type != "web_search" || !item.TryGetProperty("results", out var results)
                    || results.ValueKind != JsonValueKind.Array || !item.TryGetProperty("action", out var action)) continue;

                foreach (var hit in results.EnumerateArray())
                {
                    if (Page(Field(hit, "url")) is not { } url) continue;
                    pages.Add(url);
                    searched |= Field(action, "type") == "search";
                }
            }
            else if (Field(root, "event") == "step_update" && root.TryGetProperty("step_update", out var step))
            {
                // Antigravity reports completion but does not expose its list of search hits.
                searched |= Field(step, "step_type") == "tool" && Field(step, "tool_name") == "search_web"
                    && Field(step, "state") == "DONE" && !step.TryGetProperty("error", out _);
            }
            else if (Field(root, "event") == "result")
            {
                final = root.GetProperty("result").GetRawText();
                break;
            }
        }

        if (!string.IsNullOrWhiteSpace(codexOutput) && provider == CliProvider.Codex) final = codexOutput;
        if (string.IsNullOrWhiteSpace(final)) throw InvalidResult();
        var run = provider == CliProvider.Antigravity
            ? ParseAntigravityEnvelope(final, seconds)
            : new CliRunResult(ParseOptimizationPayload(final), seconds, provider);

        if (!searched)
        {
            throw new ProviderResponseException("errSearch", "The CLI did not complete a web search.");
        }
        var sources = SourceUrlRegex().Matches(run.Result.Notes)
            .Select(m => Page(m.Value.TrimEnd('.', ',', ')', ']', ';'))).ToList();
        if (sources.Count == 0 || sources.Any(url => url is null || (provider == CliProvider.Codex && !pages.Contains(url))))
        {
            throw new ProviderResponseException("errSource", "The source is missing or does not match the web search.");
        }
        return run;
    }

    private static string? Field(JsonElement element, string key) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(key, out var value)
            && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? Page(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            && uri.UserInfo.Length == 0 && !uri.IsLoopback
                ? uri.GetLeftPart(UriPartial.Query) : null;

    [GeneratedRegex(@"https://[^\s<>]+", RegexOptions.IgnoreCase)]
    private static partial Regex SourceUrlRegex();

    public static CliRunResult ParseAntigravityEnvelope(string rawStdout, double fallbackDurationSeconds)
    {
        if (string.IsNullOrWhiteSpace(rawStdout))
        {
            throw new ProviderResponseException("errResponse", "Antigravity CLI returned no response.");
        }

        var trimmed = rawStdout.Trim();
        using var doc = JsonDocument.Parse(trimmed, new JsonDocumentOptions { AllowDuplicateProperties = false });
        var root = doc.RootElement;

        if (root.TryGetProperty("status", out var statusEl))
        {
            var status = statusEl.GetString();
            if (!string.Equals(status, "SUCCESS", StringComparison.OrdinalIgnoreCase))
            {
                var detail = root.TryGetProperty("error", out var errEl) ? errEl.GetString()
                    : root.TryGetProperty("response", out var respEl) ? respEl.GetString()
                    : status;
                throw new InvalidOperationException($"Antigravity-Status: {status}. {detail}".Trim());
            }
        }

        var duration = fallbackDurationSeconds;
        if (root.TryGetProperty("duration_seconds", out var durEl) && durEl.ValueKind == JsonValueKind.Number
            && durEl.TryGetDouble(out var seconds) && double.IsFinite(seconds) && seconds > 0)
        {
            duration = seconds;
        }

        // Current agy versions also emit the schema result separately from the display text.
        var payload = trimmed;
        if (root.TryGetProperty("structured_output", out var output) && output.ValueKind == JsonValueKind.Object)
        {
            payload = output.GetRawText();
        }
        else if (root.TryGetProperty("response", out var response))
        {
            payload = response.ValueKind == JsonValueKind.Object ? response.GetRawText() : response.GetString() ?? "";
        }

        var result = ParseOptimizationPayload(payload);
        return new CliRunResult(result, duration, CliProvider.Antigravity);
    }

    public static OptimizationResult ParseOptimizationPayload(string rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText))
        {
            throw new ProviderResponseException("errResponse", "The CLI returned an empty prompt.");
        }

        var text = rawText.Trim();
        var candidate = StripCodeFence(text);
        var start = JsonStartRegex().Match(candidate);
        if (start.Success)
        {
            // Keep the entire object, including nested braces in prompt text. Never unwrap an array.
            var end = candidate.LastIndexOf('}');
            if (candidate[start.Index] != '{' || end <= start.Index)
            {
                throw InvalidResult();
            }

            try
            {
                var json = candidate.AsSpan(start.Index, end - start.Index + 1);
                var parsed = JsonSerializer.Deserialize<OptimizationResult>(json, JsonOptions);
                if (parsed is null || string.IsNullOrWhiteSpace(parsed.OptimizedPrompt)
                    || parsed.Improvements.Any(item => item is null))
                {
                    throw InvalidResult();
                }

                return new OptimizationResult(
                    parsed.OptimizedPrompt.Trim(),
                    parsed.Improvements.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList(),
                    parsed.Notes.Trim());
            }
            catch (JsonException ex)
            {
                throw InvalidResult(ex);
            }
        }

        if (candidate is "" or "null" or "true" or "false" || text.StartsWith("```json", StringComparison.OrdinalIgnoreCase)
            || (candidate.StartsWith('[') && candidate.EndsWith(']') && IsArray(candidate)))
        {
            throw InvalidResult();
        }

        return new OptimizationResult(
            OptimizedPrompt: candidate,
            Improvements: [],
            Notes: "Hinweis: Die Antwort kam nicht im erwarteten JSON-Format und wurde direkt übernommen.");
    }

    private static ProviderResponseException InvalidResult(Exception? inner = null) =>
        new("errResponse", "The CLI returned an invalid response.", inner);

    private static bool IsArray(string candidate)
    {
        try
        {
            using var json = JsonDocument.Parse(candidate);
            return json.RootElement.ValueKind == JsonValueKind.Array;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    // Distinguish structured responses (also with a preamble) from [Platzhalter] and {{variable}}.
    [GeneratedRegex("""^\{\s*(?:"|\}|$)|\[\s*\{|\{\s*"(?:optimized_prompt|improvements|notes|error|status)"\s*:""", RegexOptions.IgnoreCase)]
    private static partial Regex JsonStartRegex();

    private static string StripCodeFence(string text)
    {
        var match = CodeFenceRegex().Match(text);
        return match.Success ? match.Groups[1].Value.Trim() : text;
    }

    [GeneratedRegex(@"^```(?:json)?\s*([\s\S]*?)\s*```$", RegexOptions.IgnoreCase)]
    private static partial Regex CodeFenceRegex();
}
