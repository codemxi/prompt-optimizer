using System.Diagnostics;
using System.IO;
using System.Text;

namespace PromptOptimizer;

internal sealed class CliExitException(int exitCode, string message) : InvalidOperationException(message)
{
    public int ExitCode { get; } = exitCode;
}

public sealed record CliStatus(bool Found, string ResolvedPath, bool IsOverride);

public static class CliRunner
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static CliStatus ResolveBinary(CliProvider provider, AppSettings settings)
    {
        var overridePath = provider == CliProvider.Codex
            ? settings.CodexPath?.Trim()
            : settings.AntigravityPath?.Trim();

        if (!string.IsNullOrEmpty(overridePath))
        {
            return new CliStatus(IsExecutable(overridePath), overridePath, IsOverride: true);
        }

        var tool = provider == CliProvider.Codex ? "codex" : "agy";
        string[] names = OperatingSystem.IsWindows() ? [tool + ".exe", tool + ".cmd", tool] : [tool];

        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        var dirs = pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var dir in dirs.Concat(DesktopToolDirectories()))
        {
            foreach (var name in names)
            {
                var candidate = Path.Combine(dir, name);
                if (IsExecutable(candidate))
                {
                    return new CliStatus(true, candidate, IsOverride: false);
                }
            }
        }

        if (!OperatingSystem.IsWindows()) return new CliStatus(false, string.Empty, IsOverride: false);
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (provider == CliProvider.Codex)
        {
            var fallback = Path.Combine(localAppData, "Programs", "OpenAI", "Codex", "bin", "codex.exe");
            if (File.Exists(fallback))
            {
                return new CliStatus(true, fallback, IsOverride: false);
            }
        }
        else
        {
            var wingetDir = Path.Combine(localAppData, "Microsoft", "WinGet", "Packages");
            if (Directory.Exists(wingetDir))
            {
                foreach (var pkgDir in Directory.EnumerateDirectories(wingetDir, "Google.AntigravityCLI_*"))
                {
                    var fallback = Path.Combine(pkgDir, "agy.exe");
                    if (File.Exists(fallback))
                    {
                        return new CliStatus(true, fallback, IsOverride: false);
                    }
                }
            }
        }

        return new CliStatus(false, string.Empty, IsOverride: false);
    }

    private static IEnumerable<string> DesktopToolDirectories()
    {
        if (OperatingSystem.IsWindows()) yield break;
        // Apps launched via Finder or a desktop menu need not inherit a login shell's PATH.
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (home.Length > 0) yield return Path.Combine(home, ".local", "bin");
        if (OperatingSystem.IsMacOS()) yield return "/opt/homebrew/bin";
        yield return "/usr/local/bin";
    }

    private static bool IsExecutable(string path)
    {
        if (!Path.IsPathFullyQualified(path) || !File.Exists(path)) return false;
        if (OperatingSystem.IsWindows()) return true;
        try
        {
            const UnixFileMode executable = UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
            return (File.GetUnixFileMode(path) & executable) != 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static List<string> BuildCodexArguments(string schemaPath, string outputPath, string? model)
    {
        var args = new List<string>
        {
            "--search",
            "exec", "--json",
            "--skip-git-repo-check",
            "--ephemeral",
            "--sandbox", "read-only",
            "--color", "never",
            "--output-schema", schemaPath,
            "-o", outputPath
        };

        if (!string.IsNullOrWhiteSpace(model))
        {
            args.Add("-m");
            args.Add(model.Trim());
        }

        args.Add("-");
        return args;
    }

    public static List<string> BuildAntigravityArguments(string schemaPath, int timeoutSeconds, string? model)
    {
        var args = new List<string>
        {
            "--output-format", "stream-json",
            "--disable-slash-commands",
            "--sandbox",
            "--print-timeout", $"{timeoutSeconds}s",
            "--json-schema", schemaPath
        };

        if (!string.IsNullOrWhiteSpace(model))
        {
            args.Add("--model");
            args.Add(model.Trim());
        }

        // No --print: agy then reads the prompt from stdin, which keeps user text off the command line.
        return args;
    }

    public static async Task<CliRunResult> OptimizeAsync(
        CliProvider provider,
        string prompt,
        AppSettings settings,
        CancellationToken cancellationToken)
    {
        var status = ResolveBinary(provider, settings);
        if (!status.Found)
        {
            var label = provider.ToDisplay();
            var hint = status.IsOverride
                ? $"The configured path does not exist: {status.ResolvedPath}"
                : $"{label} CLI was not found. Check the installation or set the path in Settings.";
            throw new FileNotFoundException(hint);
        }

        var timeoutSeconds = Math.Clamp(settings.TimeoutSeconds, 15, 600);
        var tempDir = Directory.CreateTempSubdirectory("PromptOptimizer-");
        var schemaPath = Path.Combine(tempDir.FullName, "schema.json");
        var outputPath = Path.Combine(tempDir.FullName, "out.txt");

        try
        {
            await File.WriteAllTextAsync(schemaPath, ResponseParser.OutputSchemaJson, Utf8NoBom, cancellationToken);

            var sw = Stopwatch.StartNew();
            if (provider == CliProvider.Codex)
            {
                var args = BuildCodexArguments(schemaPath, outputPath, settings.CodexModel);
                var (exitCode, stdout, stderr) = await RunProcessAsync(
                    status.ResolvedPath, tempDir.FullName, args, stdinText: prompt, timeoutSeconds + 10, cancellationToken);
                sw.Stop();

                if (exitCode != 0)
                {
                    throw new CliExitException(exitCode, BuildFailureMessage("Codex CLI", exitCode, stderr));
                }

                var raw = File.Exists(outputPath)
                    ? await File.ReadAllTextAsync(outputPath, Utf8NoBom, cancellationToken)
                    : null;
                cancellationToken.ThrowIfCancellationRequested();
                return ResponseParser.ParseRun(provider, stdout, sw.Elapsed.TotalSeconds, raw);
            }
            else
            {
                var args = BuildAntigravityArguments(schemaPath, timeoutSeconds, settings.AntigravityModel);
                var (exitCode, stdout, stderr) = await RunProcessAsync(
                    status.ResolvedPath, tempDir.FullName, args, stdinText: prompt, timeoutSeconds + 15, cancellationToken);
                sw.Stop();

                if (exitCode != 0)
                {
                    throw new CliExitException(exitCode, BuildFailureMessage("Antigravity CLI", exitCode, stderr));
                }

                cancellationToken.ThrowIfCancellationRequested();
                return ResponseParser.ParseRun(provider, stdout, sw.Elapsed.TotalSeconds);
            }
        }
        finally
        {
            TryDeleteFile(schemaPath);
            TryDeleteFile(outputPath);
            try { tempDir.Delete(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private static async Task<(int ExitCode, string Stdout, string Stderr)> RunProcessAsync(
        string fileName,
        string workingDirectory,
        IReadOnlyList<string> arguments,
        string stdinText,
        int timeoutSeconds,
        CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Utf8NoBom,
            StandardErrorEncoding = Utf8NoBom,
            StandardInputEncoding = Utf8NoBom
        };

        foreach (var arg in arguments)
        {
            psi.ArgumentList.Add(arg);
        }

        using var process = new Process { StartInfo = psi };
        cancellationToken.ThrowIfCancellationRequested();
        if (!process.Start())
        {
            throw new InvalidOperationException($"Could not start process: {fileName}");
        }

        // Window shutdown may end the UI loop before an async continuation can run.
        using var onClose = cancellationToken.Register(() => TryKillTree(process));
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        try
        {
            try
            {
                await process.StandardInput.WriteAsync(stdinText.AsMemory(), timeoutCts.Token);
                await process.StandardInput.FlushAsync(timeoutCts.Token);
                process.StandardInput.Close();
            }
            catch (IOException)
            {
                // Process may exit early before reading stdin; exit code and stderr carry the real cause.
            }
            await process.WaitForExitAsync(timeoutCts.Token);
            // A helper process can keep the redirected streams open after its parent exits.
            await Task.WhenAll(stdoutTask, stderrTask).WaitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            TryKillTree(process);
            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            throw new TimeoutException($"Timed out after {timeoutSeconds} seconds.");
        }

        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        cancellationToken.ThrowIfCancellationRequested();
        return (process.ExitCode, stdout, stderr);
    }

    private static string BuildFailureMessage(string cliName, int exitCode, string stderr)
    {
        var detail = stderr.Trim();
        if (detail.Length > 1000)
        {
            detail = detail[^1000..];
        }
        return string.IsNullOrEmpty(detail)
            ? $"{cliName} exited with code {exitCode}."
            : $"{cliName} (exit code {exitCode}):\n{detail}";
    }

    private static void TryKillTree(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch
        {
            // Best-effort cleanup.
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignore temp cleanup errors.
        }
    }
}
