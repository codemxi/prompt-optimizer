using System.IO;
using System.Security.Cryptography;

namespace PromptOptimizer;

/// <summary>Applies an already verified build while the installed application is stopped.</summary>
public static class FileUpdate
{
    public static void Apply(string installRoot, string incomingRoot, string[] previousFiles, Action restart)
    {
        ArgumentNullException.ThrowIfNull(restart);
        var target = Root(installRoot);
        var source = Root(incomingRoot);
        if (Under(target, source) || Under(source, target))
            throw new IOException("The installation and update must be separate directories.");

        var previous = new HashSet<string>(StringComparer.Ordinal);
        foreach (var path in previousFiles)
        {
            var name = Relative(path);
            if (!previous.Add(name)) throw new InvalidDataException("Duplicate installed file.");
            CheckDestination(target, name);
        }

        // Check the entire package before touching the installation. Never adopt an
        // existing file that was not listed by the installed version.
        var incoming = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var changes = new List<(string Name, string? Source)>();
        foreach (var file in Files(new DirectoryInfo(source)))
        {
            var rawName = Path.GetRelativePath(source, file);
            var name = Relative(rawName);
            if (name != rawName) throw new InvalidDataException("Ambiguous update path.");
            if (!incoming.Add(name)) throw new InvalidDataException("Duplicate update file.");
            var installed = Path.Combine(target, name);
            var exists = CheckDestination(target, name);
            if (!previous.Contains(name) && exists) throw new IOException("Update conflicts with a local file.");
            if (!exists || !Identical(file, installed)) changes.Add((name, file));
        }
        if (incoming.Count == 0) throw new InvalidDataException("Empty update.");
        foreach (var obsolete in previous.Except(incoming, StringComparer.Ordinal))
        {
            if (CheckDestination(target, obsolete)) changes.Add((obsolete, null));
        }

        // Keep backups on the installation volume, but outside a signed macOS bundle.
        var parent = OperatingSystem.IsMacOS() ? Path.GetDirectoryName(target)! : target;
        var work = Path.Combine(parent, ".update-" + Guid.NewGuid().ToString("N"));
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(work);
        else Directory.CreateDirectory(work, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        var undo = new Stack<Action>();
        var keepBackup = false;
        try
        {
            // Staging first also catches incomplete reads and insufficient space before replacement.
            for (var i = 0; i < changes.Count; i++)
            {
                if (changes[i].Source is not { } input) continue;
                var staged = Path.Combine(work, $"{i}.new");
                File.Copy(input, staged);
                if (!OperatingSystem.IsWindows())
                    File.SetUnixFileMode(staged, File.GetUnixFileMode(input) & (UnixFileMode)0x1ff);
                if (!Identical(input, staged)) throw new IOException("Could not verify staged file.");
            }

            for (var i = 0; i < changes.Count; i++)
            {
                var (name, input) = changes[i];
                var installed = Path.Combine(target, name);
                if (CheckDestination(target, name))
                {
                    if (!previous.Contains(name)) throw new IOException("A local file appeared during the update.");
                    var backup = Path.Combine(work, $"{i}.old");
                    File.Move(installed, backup);
                    undo.Push(() => File.Move(backup, installed));
                }
                if (input == null) continue;
                CreateParents(target, Path.GetDirectoryName(installed)!, undo);
                File.Move(Path.Combine(work, $"{i}.new"), installed);
                undo.Push(() => File.Delete(installed));
            }
            restart();
        }
        catch (Exception failure)
        {
            var errors = new List<Exception> { failure };
            while (undo.TryPop(out var restore))
            {
                try { restore(); }
                catch (Exception error) { errors.Add(error); }
            }
            if (errors.Count == 1) throw;
            keepBackup = true;
            throw new AggregateException($"Update rollback incomplete. Backups retained in {work}.", errors);
        }
        finally
        {
            if (!keepBackup)
            {
                // Cleanup must never undo a successful restart or hide the original failure.
                try { Directory.Delete(work, recursive: true); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
    }

    private static string Root(string path)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (Path.GetDirectoryName(root) == null || !Directory.Exists(root))
            throw new IOException("A dedicated application directory is required.");
        RejectLink(File.GetAttributes(root));
        return root;
    }

    private static bool Under(string path, string parent) =>
        (path + Path.DirectorySeparatorChar).StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    private static string Relative(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path) || path.Contains(':'))
            throw new InvalidDataException("Invalid update path.");
        var parts = path.Split('/', '\\');
        foreach (var part in parts)
        {
            if (part.Length == 0 || part.EndsWith('.') || part.EndsWith(' ') ||
                part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new InvalidDataException("Invalid update path component.");
            if (OperatingSystem.IsWindows())
            {
                var stem = part.Split('.')[0].TrimEnd().ToUpperInvariant();
                if (stem is "CON" or "NUL" or "AUX" or "PRN" or "CONIN$" or "CONOUT$" ||
                    (stem.Length == 4 && stem[..3] is "COM" or "LPT" && "0123456789¹²³".Contains(stem[3])))
                    throw new InvalidDataException("Invalid Windows device name.");
            }
        }
        return Path.Combine(parts);
    }

    private static void RejectLink(FileAttributes attributes)
    {
        if (attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("Links are not supported in update paths.");
    }

    private static IEnumerable<string> Files(DirectoryInfo directory)
    {
        foreach (var entry in directory.EnumerateFileSystemInfos())
        {
            RejectLink(entry.Attributes);
            if (entry is DirectoryInfo subdirectory)
            {
                foreach (var file in Files(subdirectory)) yield return file;
            }
            else yield return entry.FullName;
        }
    }

    private static bool CheckDestination(string root, string name)
    {
        var path = root;
        foreach (var part in name.Split(Path.DirectorySeparatorChar))
        {
            path = Path.Combine(path, part);
            try { RejectLink(File.GetAttributes(path)); }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
            // A manifest entry must never take ownership of another file through an 8.3 alias.
            if (OperatingSystem.IsWindows() && part.Contains('~') &&
                !Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(path)!).Contains(path, StringComparer.Ordinal))
                throw new InvalidDataException("Short path aliases are not supported.");
        }
        if (Directory.Exists(path)) throw new IOException("Update conflicts with a directory.");
        return true;
    }

    private static void CreateParents(string root, string path, Stack<Action> undo)
    {
        if (path == root || Directory.Exists(path)) return;
        CreateParents(root, Path.GetDirectoryName(path)!, undo);
        Directory.CreateDirectory(path);
        undo.Push(() => Directory.Delete(path));
    }

    private static bool Identical(string source, string destination)
    {
        if (!OperatingSystem.IsWindows() && File.GetUnixFileMode(source) != File.GetUnixFileMode(destination)) return false;
        using var a = File.OpenRead(source);
        using var b = File.OpenRead(destination);
        return a.Length == b.Length && SHA256.HashData(a).AsSpan().SequenceEqual(SHA256.HashData(b));
    }
}
