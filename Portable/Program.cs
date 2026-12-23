using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Photino.NET;

namespace PromptOptimizer;

internal sealed class Program
{
    private readonly PhotinoWindow _window = new PhotinoWindow { LogVerbosity = 0 }
        .SetTitle("Prompt Optimizer")
        .SetUseOsDefaultSize(false).SetSize(640, 800).SetMinSize(380, 520).Center()
        .SetDevToolsEnabled(false).SetContextMenuEnabled(false)
        .SetGrantBrowserPermissions(false).SetMediaStreamEnabled(false)
        .SetFileSystemAccessEnabled(false).SetJavascriptClipboardAccessEnabled(false);

    private readonly string _documentKey = RandomNumberGenerator.GetHexString(64);
    private readonly AppSession _session;
    private readonly SmokeTest? _test;
    private volatile bool _closed;

    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            if (UpdateWorker.HandleStartup(args, out var exitCode)) return exitCode;
            using var test = args is ["--smoke-test"] ? new SmokeTest() : null;
            new Program(test).Run();
            return test is { Passed: false } ? 1 : 0;
        }
        catch (Exception)
        {
            Console.Error.WriteLine("The desktop app could not start.");
            return 1;
        }
    }

    private Program(SmokeTest? test)
    {
        _test = test;
        _session = new AppSession(test?.Storage);
        if (OperatingSystem.IsWindows())
        {
            _window.SetNotificationsEnabled(false);
            if (test != null) _window.SetTemporaryFilesPath(test.DirectoryPath);
        }
    }

    private void Run()
    {
        _window.RegisterWebMessageReceivedHandler(OnMessage);
        _window.RegisterWindowClosingHandler((_, _) =>
        {
            if (_session.Installing && !_session.RestartPending) return true;
            Detach();
            return false;
        });
        _window.LoadRawString(LoadDocument()).WaitForClose();
        Detach();
    }

    private void Detach()
    {
        _closed = true;
        _session.Cancel();
    }

    // Load the same Vite entry point as WPF, without a server or file:// access.
    // Photino does not report the calling origin. Only this in-memory document
    // receives the key required for every native request.
    private string LoadDocument()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        var html = File.ReadAllText(Path.Combine(root, "index.html"));
        var script = Regex.Match(html, """<script type="module" crossorigin src="\./assets/(index-[\w-]+\.js)"></script>""");
        var style = Regex.Match(html, """<link rel="stylesheet" crossorigin href="\./assets/(index-[\w-]+\.css)">""");
        if (!html.Contains("<head>") || !script.Success || !style.Success) throw new InvalidDataException();

        var js = File.ReadAllText(Path.Combine(root, "assets", script.Groups[1].Value));
        var css = File.ReadAllText(Path.Combine(root, "assets", style.Groups[1].Value));
        var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var csp = $"default-src 'none'; script-src 'nonce-{nonce}'; style-src 'unsafe-inline'; img-src data:; base-uri 'none'; form-action 'none'";
        var probe = _test?.Script(nonce, _documentKey);
        return html.Replace("<head>", $"""<head><meta http-equiv="Content-Security-Policy" content="{csp}">""")
            .Replace(style.Value, $"<style>{css}</style>")
            .Replace(script.Value, $"""
                {probe}
                <script type="module" nonce="{nonce}" data-session="{_documentKey}">
                {js.Replace("</script", "<\\/script", StringComparison.OrdinalIgnoreCase)}
                </script>
                """);
    }

    private async void OnMessage(object? sender, string message)
    {
        if (_closed || string.IsNullOrEmpty(message)) return;
        Request? request;
        try
        {
            request = JsonSerializer.Deserialize<Request>(message, AppSession.JsonOptions);
        }
        catch (JsonException)
        {
            return;
        }

        if (request?.Session != _documentKey) return;
        if (request.Type == "detach")
        {
            Detach();
            return;
        }
        if (_test != null && request.Type == "smokeReady")
        {
            _test.Pass();
            _window.Close();
            return;
        }
        if (string.IsNullOrEmpty(request.Id)) return;

        object? data = null;
        string? error = null;
        int? detail = null;
        try
        {
            data = request.Type switch
            {
                "browseBinary" => BrowseBinary(request.Payload),
                "copyText" => await NativeClipboard.CopyAsync(AppSession.DeserializePayload<CopyPayload>(request.Payload).Text),
                _ => await _session.InvokeAsync(request.Type, request.Payload)
            };
        }
        catch (Exception ex)
        {
            error = AppSession.ErrorCode(request.Type, ex);
            detail = (ex as CliExitException)?.ExitCode;
        }

        if (_closed) return;
        var response = JsonSerializer.Serialize(new { request.Id, ok = error == null, data, error, detail }, AppSession.JsonOptions);
        _window.Invoke(() =>
        {
            if (!_closed) _window.SendWebMessage(response);
            if (!_closed && request.Type == "installUpdate" && error == null && _session.RestartPending) _window.Close();
        });
    }

    private object BrowseBinary(JsonElement? payload)
    {
        var provider = AppSession.DeserializePayload<BrowsePayload>(payload).Provider;
        var title = _session.NativeText("chooseCli").Replace("{provider}", provider.ToDisplay());
        return new { path = _window.ShowOpenFile(title).FirstOrDefault() };
    }

    private sealed record Request(string Session, string Id, string Type, JsonElement? Payload);
    private sealed record BrowsePayload(CliProvider Provider);
    private sealed record CopyPayload(string Text);
}
