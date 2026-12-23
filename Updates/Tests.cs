namespace PromptOptimizer;

internal static class FileUpdateTests
{
    public static void Run()
    {
        var fixture = Directory.CreateTempSubdirectory("prompt-update-test-");
        var installed = fixture.CreateSubdirectory("app").FullName;
        var incoming = fixture.CreateSubdirectory("incoming").FullName;
        string Old(string name) => Path.Combine(installed, name);
        string New(string name) => Path.Combine(incoming, name);
        string[] previous = ["program", "assets/unchanged", "retired"];
        try
        {
            Directory.CreateDirectory(Old("assets"));
            Directory.CreateDirectory(New("assets"));
            Directory.CreateDirectory(New("new/sub"));
            File.WriteAllText(Old("program"), "Version A");
            File.WriteAllText(New("program"), "Version B");
            File.WriteAllText(Old("assets/unchanged"), "same");
            File.WriteAllText(New("assets/unchanged"), "same");
            File.WriteAllText(Old("retired"), "retired");
            File.WriteAllText(New("new/sub/added"), "new");
            File.WriteAllText(Old("unins000.dat"), "installer data");
            File.SetLastWriteTimeUtc(Old("assets/unchanged"), new DateTime(2010, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            var originalTime = File.GetLastWriteTimeUtc(Old("assets/unchanged"));
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(New("program"), UnixFileMode.UserRead | UnixFileMode.UserExecute);

            void CheckInstalled()
            {
                Assert(File.ReadAllText(Old("program")) == "Version B");
                Assert(File.ReadAllText(Old("new/sub/added")) == "new");
                Assert(!File.Exists(Old("retired")));
                Assert(File.GetLastWriteTimeUtc(Old("assets/unchanged")) == originalTime);
                Assert(File.ReadAllText(Old("unins000.dat")) == "installer data");
                if (!OperatingSystem.IsWindows())
                    Assert(File.GetUnixFileMode(Old("program")).HasFlag(UnixFileMode.UserExecute));
            }

            var restarts = 0;
            try
            {
                FileUpdate.Apply(installed, incoming, previous, () =>
                {
                    CheckInstalled();
                    restarts++;
                    throw new InvalidOperationException("Synthetic restart failure");
                });
                throw new Exception("Restart failure was swallowed.");
            }
            catch (InvalidOperationException ex) when (ex.Message == "Synthetic restart failure") { }
            Assert(restarts == 1 && File.ReadAllText(Old("program")) == "Version A");
            Assert(File.ReadAllText(Old("retired")) == "retired" && !Directory.Exists(Old("new")));
            Assert(File.GetLastWriteTimeUtc(Old("assets/unchanged")) == originalTime);

            void Rejected(string[] paths)
            {
                try
                {
                    FileUpdate.Apply(installed, incoming, paths, () => throw new Exception("Unsafe restart."));
                    throw new Exception("Unsafe update was accepted.");
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException) { }
                Assert(File.ReadAllText(Old("program")) == "Version A");
            }

            foreach (var path in new[] { "../other", "assets/../../other", @"..\other", "C:other", "/other", "program:extra" })
                Rejected([.. previous, path]);
            File.WriteAllText(New("unins000.dat"), "should never replace this");
            Rejected(previous);
            Assert(File.ReadAllText(Old("unins000.dat")) == "installer data");
            File.Delete(New("unins000.dat"));

            if (OperatingSystem.IsWindows())
            {
                foreach (var name in new[] { "NUL.txt", "LPT4.exe", "CON", "com1" })
                    Rejected([.. previous, name]);
                // Held open without delete sharing. Existing edits must roll back if retiring it fails.
                using var locked = File.Open(Old("retired"), FileMode.Open, FileAccess.Read, FileShare.Read);
                Rejected(previous);
                Assert(!Directory.Exists(Old("new")));
            }
            else
            {
                var outside = fixture.CreateSubdirectory("elsewhere").FullName;
                Directory.CreateSymbolicLink(Old("new"), outside);
                Rejected(previous);
                Assert(!Directory.EnumerateFileSystemEntries(outside).Any());
                Directory.Delete(Old("new"));
                Directory.CreateSymbolicLink(New("assets/linked"), outside);
                Rejected(previous);
                Directory.Delete(New("assets/linked"));
            }

            FileUpdate.Apply(installed, incoming, previous, () => { CheckInstalled(); restarts++; });
            CheckInstalled();
            Assert(restarts == 2 && !Directory.EnumerateDirectories(installed, ".update-*").Any());
        }
        finally { fixture.Delete(recursive: true); }
    }

    private static void Assert(bool condition)
    {
        if (!condition) throw new Exception("Unexpected installation state.");
    }
}
