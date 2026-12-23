using System.Text.Json;
using System.Text.Json.Serialization;
using PromptOptimizer;

internal sealed record PromptCase(string Id, PromptMode Mode, string Input, string? Basis, string Rubric, string[] Literals)
{
    public string Build() => PromptBuilder.Build(Input, Mode, Basis);

    public string[] MissingLiterals(string output) =>
        Literals.Where(value => !output.Contains(value, StringComparison.Ordinal)).ToArray();
}

internal static class PromptExamples
{
    // Only the input and optional base reach the model. Never load app settings or history.
    public static readonly PromptCase[] Cases = Load("PromptCases.json");
    public static readonly PromptCase[] Fresh = Load("FreshCases.json");
    public static readonly PromptCase[] Benchmark = Load("BenchmarkCases.json");

    private static PromptCase[] Load(string file)
    {
        using var stream = typeof(PromptExamples).Assembly.GetManifestResourceStream($"PromptOptimizer.Tests.{file}")
            ?? throw new InvalidDataException($"Missing {file}");
        return JsonSerializer.Deserialize<PromptCase[]>(stream, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter<PromptMode>(allowIntegerValues: false) }
        }) ?? throw new InvalidDataException("Missing examples");
    }

    public static PromptCase[] Select(string filter, PromptCase[]? suite = null)
    {
        var key = filter switch { "General" => "Allgemein", "Image" => "Bild", _ => filter };
        return (suite ?? Cases).Where(c => c.Id == key || c.Mode.ToDisplay() == key).ToArray();
    }

    public static async Task<bool> RunAsync(CliProvider provider, PromptCase[] cases)
    {
        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
        var settings = new AppSettings();
        Console.WriteLine($"Live examples for manual review ({provider}, {cases.Length} calls)");
        var passed = true;
        foreach (var example in cases)
        {
            try
            {
                var run = await CliRunner.OptimizeAsync(provider, example.Build(), settings, cts.Token);
                var missing = example.MissingLiterals(run.Result.OptimizedPrompt);
                passed &= missing.Length == 0;
                Console.WriteLine(JsonSerializer.Serialize(new
                {
                    id = example.Id, mode = example.Mode.ToDisplay(), input = example.Input, basis = example.Basis,
                    run.Result, missing, rubric = example.Rubric
                }));
            }
            catch (Exception ex) when (ex is InvalidOperationException or TimeoutException)
            {
                Console.Error.WriteLine($"{example.Id}: {ex.Message}");
                passed = false;
            }
        }
        return passed;
    }
}
