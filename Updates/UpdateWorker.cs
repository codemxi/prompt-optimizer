using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text.Json;

namespace PromptOptimizer;

/// <summary>After the new copy is verified, run it from staging to replace the closed app.</summary>
internal static class UpdateWorker
{
    internal static bool Failed { get; private set; }
    private static string StageBase => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PromptOptimizer", "updates");
    private static string RelativeExe => OperatingSystem.IsMacOS() ? "Contents/MacOS/PromptOptimizer"
        : OperatingSystem.IsWindows() ? "PromptOptimizer.exe" : "PromptOptimizer";
    private static string Manifest => OperatingSystem.IsMacOS() ? "Contents/MacOS/update-files.json" : "update-files.json";
    private static StringComparison PathComparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    internal static string Incoming(string stage) => Path.Combine(stage, OperatingSystem.IsMacOS() ? "Prompt Optimizer.app" : "incoming");

    // On macOS .NET prefixes the socket name with a potentially long per-user temporary path.
    internal static string PipeName(string id) => "po-" + id;

    internal static string CreateStage()
    {
        var path = Path.Combine(StageBase, Guid.NewGuid().ToString("N"));
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(path);
        else Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        return path;
    }

    internal static void RemoveStage(string path)
    {
        try
        {
            if (Guid.TryParseExact(Path.GetFileName(path), "N", out _) &&
                string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)), StageBase, PathComparison) &&
                Directory.Exists(path) && !File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                Directory.Delete(path, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    internal static string InstallRoot(string executable)
    {
        var root = Path.GetDirectoryName(Path.GetFullPath(executable))!;
        if (OperatingSystem.IsMacOS())
            root = Path.GetFullPath(Path.Combine(root, "..", ".."));
        if (!string.Equals(Path.GetFullPath(executable), Path.GetFullPath(Path.Combine(root, RelativeExe)), PathComparison)
            || (OperatingSystem.IsMacOS() && !root.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
            || !File.Exists(Path.Combine(root, Manifest)))
            throw new UpdateException("errUpdatePermission");
        return root;
    }

    internal static void CheckWritable(string root)
    {
        try
        {
            var directories = OperatingSystem.IsMacOS() ? new[] { root, Path.GetDirectoryName(root)! } : new[] { root };
            foreach (var directory in directories)
            {
                using var probe = new FileStream(Path.Combine(directory, $".write-{Guid.NewGuid():N}"),
                    FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new UpdateException("errUpdatePermission");
        }
    }

    private static string[] ReadFiles(string root)
    {
        var files = JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(root, Manifest)));
        if (files is not { Length: > 0 and <= 6000 } || !files.Contains(Manifest) || !files.Contains(RelativeExe))
            throw new InvalidDataException("Incomplete update file list.");
        return files;
    }

    internal static void ValidateFiles(string root)
    {
        var expected = ReadFiles(root);
        var actual = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/')).ToHashSet(StringComparer.Ordinal);
        if (actual.Count != expected.Length || !actual.SetEquals(expected))
            throw new InvalidDataException("The update file list differs from the package.");
    }

    private static Process Launch(string root, params string[] args)
    {
        var info = new ProcessStartInfo(Path.Combine(root, RelativeExe))
        {
            WorkingDirectory = root,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        return Process.Start(info) ?? throw new IOException("Unable to start the desktop process.");
    }

    internal static async Task StartAsync(string stage, Version version)
    {
        var id = Path.GetFileName(stage);
        var pipe = PipeName(id);
        using var channel = new NamedPipeServerStream(pipe, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        using var child = Launch(Incoming(stage), "--apply-update", Environment.ProcessId.ToString(), id, version.ToString());
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(35));
        child.EnableRaisingEvents = true;
        child.Exited += (_, _) => { try { timeout.Cancel(); } catch (ObjectDisposedException) { } };
        await channel.WaitForConnectionAsync(timeout.Token).ConfigureAwait(false);
        var ready = new byte[1];
        await channel.ReadExactlyAsync(ready, timeout.Token).ConfigureAwait(false);
        if (ready[0] != 1 || child.HasExited) throw new IOException("Update worker did not start.");
        await channel.WriteAsync(new byte[] { 1 }, timeout.Token).ConfigureAwait(false);
        await channel.FlushAsync(timeout.Token).ConfigureAwait(false);
    }

    // Only the parent PID and a random identifier cross the process boundary. Never accept a destination path.
    internal static bool HandleStartup(string[] args, out int exitCode)
    {
        exitCode = 0;
        if (args is ["--update-complete" or "--update-failed", var cleanupId, var workerPid]
            && Guid.TryParseExact(cleanupId, "N", out _) && int.TryParse(workerPid, out var previousPid))
        {
            Failed = args[0] == "--update-failed";
            _ = Task.Run(() =>
            {
                try
                {
                    using var previous = Process.GetProcessById(previousPid);
                    if (!previous.WaitForExit(30000)) return;
                }
                catch (ArgumentException) { }
                RemoveStage(Path.Combine(StageBase, cleanupId));
            });
            return false;
        }
        if (args.Length == 0 || args[0] != "--apply-update") return false;
        exitCode = 1;
        if (args is not [_, var pid, var id, var requested] || !int.TryParse(pid, out var parentId)
            || !Guid.TryParseExact(id, "N", out _) || requested != UpdateService.Current.ToString()) return true;
        try
        {
            var source = Incoming(Path.Combine(StageBase, id));
            if (!string.Equals(InstallRoot(Environment.ProcessPath!), source, PathComparison)) return true;
            using var parent = Process.GetProcessById(parentId);
            var target = InstallRoot(parent.MainModule!.FileName!);
            // Hold one lock per installation until the restarted process is ready.
            var lockRoot = OperatingSystem.IsMacOS() ? Path.GetDirectoryName(target)! : target;
            using var updateLock = new FileStream(Path.Combine(lockRoot, ".prompt-optimizer-update.lock"),
                FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            var previous = ReadFiles(target);
            if (target.StartsWith(StageBase + Path.DirectorySeparatorChar, PathComparison)) return true;
            using var channel = new NamedPipeClientStream(".", PipeName(id), PipeDirection.InOut, PipeOptions.Asynchronous);
            channel.Connect(10000);
            channel.WriteByte(1);
            channel.Flush();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var confirm = new byte[1];
            channel.ReadExactlyAsync(confirm, timeout.Token).AsTask().GetAwaiter().GetResult();
            if (confirm[0] != 1 || !parent.WaitForExit(45000)) return true;
            void Restart(string status)
            {
                using var app = Launch(target, status, id, Environment.ProcessId.ToString());
                if (app.WaitForExit(1800) && app.ExitCode != 0)
                    throw new IOException("Restart failed.");
            }
            try
            {
                FileUpdate.Apply(target, source, previous, () => Restart("--update-complete"));
                exitCode = 0;
            }
            catch (AggregateException)
            {
                // Rollback itself failed. Preserve the backups and never start a mixed build.
                return true;
            }
            catch
            {
                Restart("--update-failed");
            }
        }
        catch (Exception) { exitCode = 1; }
        return true;
    }
}
