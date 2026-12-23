using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PromptOptimizer;

internal static class UpdateServiceTests
{
    internal static async Task RunAsync()
    {
        static void Require(bool ok) { if (!ok) throw new Exception("Update check failed."); }
        static void Reject(Action action)
        {
            try { action(); }
            catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException) { return; }
            throw new Exception("Unsafe release accepted.");
        }

        string name = UpdateService.PackageName("win-x64");
        string url = $"https://github.com/{UpdateService.Repository}/releases/download/v1.1.0/{name}";
        byte[] content = Encoding.UTF8.GetBytes("synthetic package");
        var expected = Convert.ToHexString(SHA256.HashData(content));
        string Sample(string tag = "v1.1.0", bool preview = false, bool draft = false) => JsonSerializer.Serialize(new
        {
            draft, prerelease = preview, tag_name = tag, body = "Release notes",
            assets = new[] { new { name, browser_download_url = url, state = "uploaded", size = content.Length, digest = "sha256:" + expected } }
        });
        UpdateRelease Parse(string value) => UpdateService.ReadRelease(value, new Version(1, 0, 0), "win-x64");
        var release = Parse(Sample());
        Require(release.Download!.AbsoluteUri == url && release.Notes == "Release notes");
        Require(Parse(Sample("v1.0.0")).Download == null && Parse(Sample("v0.9.9")).Download == null);
        Reject(() => Parse(Sample(preview: true)));
        Reject(() => Parse(Sample(draft: true)));
        Reject(() => Parse(Sample("v1.2.3-beta")));
        Reject(() => Parse(Sample().Replace(expected, "bad")));
        Reject(() => Parse(Sample().Replace("github.com", "other.invalid")));
        Reject(() => Parse(Sample().Replace(name, "unrelated.zip")));
        Require(!UpdateService.AllowedRedirect(new Uri("http://release-assets.githubusercontent.com/file")));
        Require(!UpdateService.AllowedRedirect(new Uri("https://release-assets.githubusercontent.com.example.org/file")));
        Require(UpdateService.AllowedRedirect(new Uri("https://release-assets.githubusercontent.com/file")));
        Require(UpdateService.PackageName("osx-arm64") == "PromptOptimizer-osx-arm64.update.zip");
        Require(UpdateService.PackageName("linux-x64") == "PromptOptimizer-linux-x64.update.zip");
        var pipeName = UpdateWorker.PipeName(Guid.NewGuid().ToString("N"));
        var examplePrefix = "/var/folders/xx/01234567890123456789012345678901/T/CoreFxPipe_";
        Require(Encoding.UTF8.GetByteCount(examplePrefix + pipeName) < 104);
        using (var pipe = new System.IO.Pipes.NamedPipeServerStream(pipeName, System.IO.Pipes.PipeDirection.InOut,
            1, System.IO.Pipes.PipeTransmissionMode.Byte,
            System.IO.Pipes.PipeOptions.Asynchronous | System.IO.Pipes.PipeOptions.CurrentUserOnly))
        using (var peer = new System.IO.Pipes.NamedPipeClientStream(".", pipeName, System.IO.Pipes.PipeDirection.InOut,
            System.IO.Pipes.PipeOptions.Asynchronous))
        using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
        {
            var ready = pipe.WaitForConnectionAsync(deadline.Token);
            await peer.ConnectAsync(deadline.Token);
            await ready;
            var signal = new byte[1];
            var read = pipe.ReadExactlyAsync(signal, deadline.Token);
            await peer.WriteAsync(new byte[] { 1 }, deadline.Token);
            await read;
            Require(signal[0] == 1);
        }
        using var copy = new MemoryStream();
        await UpdateService.VerifyAndCopyAsync(new MemoryStream(content), copy, release, CancellationToken.None);
        Require(copy.ToArray().SequenceEqual(content));
        foreach (var invalid in new[] { content[..^1], new byte[content.Length], new byte[content.Length + 1] })
        {
            try
            {
                await UpdateService.VerifyAndCopyAsync(new MemoryStream(invalid), Stream.Null, release, CancellationToken.None);
                throw new Exception("Invalid download accepted.");
            }
            catch (InvalidDataException) { }
        }

        var temp = Directory.CreateTempSubdirectory("prompt-archive-check-");
        try
        {
            var path = Path.Combine(temp.FullName, "fixture.zip");
            var dest = Path.Combine(temp.FullName, "payload");
            foreach (var file in new[] { "../outside", "dir/../../outside", "..\\outside", "C:/bad", "/absolute", "link" })
            {
                using (var zip = new ZipArchive(File.Create(path), ZipArchiveMode.Create))
                {
                    var entry = zip.CreateEntry(file);
                    if (file == "link") entry.ExternalAttributes = unchecked((int)0xA1FF0000);
                }
                Reject(() => UpdateService.Extract(path, dest));
            }
            Require(!File.Exists(Path.Combine(temp.FullName, "outside")));
            using (var zip = new ZipArchive(File.Create(path), ZipArchiveMode.Create))
            {
                zip.CreateEntry("nested/file.txt").ExternalAttributes = 0x180 << 16;
                zip.CreateEntry("library").ExternalAttributes = 0x1E4 << 16;
                zip.CreateEntry("PromptOptimizer").ExternalAttributes = 0xFFF << 16;
            }
            UpdateService.Extract(path, dest);
            Require(File.Exists(Path.Combine(dest, "nested/file.txt")));
            if (!OperatingSystem.IsWindows())
            {
                Require(File.GetUnixFileMode(Path.Combine(dest, "nested/file.txt")) == (UnixFileMode)0x180);
                Require(File.GetUnixFileMode(Path.Combine(dest, "library")) == (UnixFileMode)0x1E4);
                Require(File.GetUnixFileMode(Path.Combine(dest, "PromptOptimizer")) == (UnixFileMode)0x1ED);
            }

            var session = new AppSession(new AppStorage(temp.CreateSubdirectory("settings").FullName));
            try
            {
                await session.InvokeAsync("installUpdate", null);
                throw new Exception("An update without an offer was accepted.");
            }
            catch (UpdateException ex) { Require(ex.Code == "errUpdateCheck"); }
            Require(!session.Installing && !session.RestartPending);
            Require(UpdateWorker.HandleStartup(["--apply-update", "0", "../not-a-guid", "1.1.0"], out var exit) && exit != 0);
        }
        finally { temp.Delete(true); }
    }
}
