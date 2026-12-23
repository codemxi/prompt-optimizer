using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace PromptOptimizer;

internal sealed record UpdateRelease(Version Version, string Notes, Uri? Download, long Size, string Digest);
internal sealed class UpdateException(string code) : InvalidOperationException(code)
{
    public string Code { get; } = code;
}

/// <summary>Manual, stable-channel updates. Neither the UI nor a release body can supply a download URL.</summary>
internal sealed class UpdateService
{
    internal const string Repository = "codemxi/prompt-optimizer";
    private const long MaxArchive = 350L * 1024 * 1024;
    private static readonly HttpClient Client = new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false
    }) { Timeout = TimeSpan.FromMinutes(6), MaxResponseContentBufferSize = 1024 * 1024 };
    internal static readonly Version Current = new(typeof(UpdateService).Assembly.GetName().Version!.ToString(3));
    internal static readonly string Runtime = RuntimeInformation.RuntimeIdentifier;
    private UpdateRelease? _offer;

    internal static string PackageName(string runtime) => runtime switch
    {
        "win-x64" => "PromptOptimizer-win-x64.zip",
        "linux-x64" or "linux-arm64" or "osx-x64" or "osx-arm64" => $"PromptOptimizer-{runtime}.update.zip",
        _ => throw new PlatformNotSupportedException()
    };

    internal static UpdateRelease ReadRelease(string json, Version installed, string runtime)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var tag = root.GetProperty("tag_name").GetString();
        if (root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean() ||
            tag is not { Length: > 1 and < 40 } || tag[0] != 'v' || !Version.TryParse(tag[1..], out var version) ||
            version.Build < 0 || version.Revision >= 0 || $"v{version}" != tag)
            throw new InvalidDataException("Invalid release metadata.");
        var notes = root.GetProperty("body").GetString() ?? "";
        if (notes.Length > 8000) notes = notes[..8000];
        if (version <= installed) return new UpdateRelease(installed, "", null, 0, "");
        var name = PackageName(runtime);
        var asset = root.GetProperty("assets").EnumerateArray().Single(a => a.GetProperty("name").GetString() == name);
        var expected = new Uri($"https://github.com/{Repository}/releases/download/{tag}/{name}");
        var size = asset.GetProperty("size").GetInt64();
        var digest = asset.GetProperty("digest").GetString();
        if (asset.GetProperty("browser_download_url").GetString() != expected.AbsoluteUri ||
            asset.GetProperty("state").GetString() != "uploaded" || size is < 1 or > MaxArchive ||
            digest is not { Length: 71 } || !digest.StartsWith("sha256:", StringComparison.Ordinal) ||
            !digest.Skip(7).All(Uri.IsHexDigit))
            throw new InvalidDataException("Unverified release asset.");
        return new UpdateRelease(version, notes, expected, size, digest[7..]);
    }

    private static HttpRequestMessage Request(Uri url)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd($"PromptOptimizer/{Current}");
        return request;
    }

    internal async Task<object> CheckAsync()
    {
        _offer = null;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        using var request = Request(new Uri($"https://api.github.com/repos/{Repository}/releases/latest"));
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await Client.SendAsync(request, timeout.Token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var release = ReadRelease(await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false), Current, Runtime);
        if (release.Download != null) _offer = release;
        return new { available = release.Download != null, version = release.Version.ToString(), notes = release.Notes };
    }

    internal static bool AllowedRedirect(Uri uri) =>
        uri.IsAbsoluteUri && uri.Scheme == "https" && uri.IsDefaultPort && uri.UserInfo.Length == 0 &&
        uri.IdnHost is "release-assets.githubusercontent.com" or "objects.githubusercontent.com" or "github-releases.githubusercontent.com";

    private static async Task DownloadAsync(UpdateRelease release, string destination, CancellationToken token)
    {
        var url = release.Download!;
        for (var hop = 0; hop < 4; hop++)
        {
            using var request = Request(url);
            using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            if ((int)response.StatusCode is >= 300 and < 400 &&
                response.Headers.Location is { } location && AllowedRedirect(location))
            {
                url = location;
                continue;
            }
            if (response.StatusCode != HttpStatusCode.OK ||
                (response.Content.Headers.ContentLength is long length && length != release.Size))
                throw new InvalidDataException("Unexpected release response.");
            await using var input = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            await using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await VerifyAndCopyAsync(input, output, release, token).ConfigureAwait(false);
            return;
        }
        throw new InvalidDataException("Too many redirects.");
    }

    internal static async Task VerifyAndCopyAsync(Stream input, Stream output, UpdateRelease release, CancellationToken token)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        long received = 0;
        int n;
        while ((n = await input.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
        {
            received += n;
            if (received > release.Size) throw new InvalidDataException("Excess data.");
            hash.AppendData(buffer, 0, n);
            await output.WriteAsync(buffer.AsMemory(0, n), token).ConfigureAwait(false);
        }
        if (received != release.Size || !CryptographicOperations.FixedTimeEquals(hash.GetHashAndReset(), Convert.FromHexString(release.Digest)))
            throw new InvalidDataException("Release checksum mismatch.");
    }

    internal static void Extract(string package, string destination)
    {
        using var archive = ZipFile.OpenRead(package);
        if (archive.Entries.Count is < 1 or > 6000) throw new InvalidDataException("Invalid entry count.");
        long total = 0;
        foreach (var entry in archive.Entries)
        {
            var name = entry.FullName.Replace('\\', '/');
            var type = (entry.ExternalAttributes >> 16) & 0xF000;
            if (type is not (0 or 0x8000 or 0x4000) || name.StartsWith('/') || name.Contains(':') ||
                name.TrimEnd('/').Split('/').Any(s => s is "" or "." or ".." || s.EndsWith(' ') || s.EndsWith('.')) ||
                entry.Length > 512L * 1024 * 1024 || (total += entry.Length) > 1024L * 1024 * 1024)
                throw new InvalidDataException("Unsafe update archive.");
            if (name.EndsWith('/')) continue;
            var target = Path.Combine(destination, name);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            entry.ExtractToFile(target, overwrite: false);
            if (!OperatingSystem.IsWindows())
            {
                // Preserve published modes without granting special bits or group/other write access.
                var mode = (UnixFileMode)((entry.ExternalAttributes >> 16) & 0x1ED) | UnixFileMode.UserRead;
                if (name is "PromptOptimizer" or "Contents/MacOS/PromptOptimizer") mode |= UnixFileMode.UserExecute;
                File.SetUnixFileMode(target, mode);
            }
        }
    }

    internal async Task InstallAsync()
    {
        var release = _offer ?? throw new UpdateException("errUpdateCheck");
        var root = UpdateWorker.InstallRoot(Environment.ProcessPath!);
        var stage = UpdateWorker.CreateStage();
        try
        {
            UpdateWorker.CheckWritable(root);
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(8));
            var zip = Path.Combine(stage, "release.zip");
            var incoming = UpdateWorker.Incoming(stage);
            await DownloadAsync(release, zip, timeout.Token).ConfigureAwait(false);
            await Task.Run(() =>
            {
                Extract(zip, incoming);
                UpdateWorker.ValidateFiles(incoming);
            }, timeout.Token).ConfigureAwait(false);
            File.Delete(zip);
            await UpdateWorker.StartAsync(stage, release.Version).ConfigureAwait(false);
        }
        catch
        {
            UpdateWorker.RemoveStage(stage);
            throw;
        }
    }
}
