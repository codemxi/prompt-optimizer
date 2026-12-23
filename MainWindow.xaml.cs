using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Shell;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace PromptOptimizer;

public partial class MainWindow : Window
{
    private const int DwmUseImmersiveDarkMode = 20;
    private const int DwmUseImmersiveDarkModeLegacy = 19;
    private const string VirtualHost = "promptoptimizer.local";

    private readonly AppSession _session = new();

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public MainWindow()
    {
        InitializeComponent();

        SourceInitialized += (_, _) => ApplyDarkTitleBar();
        Loaded += MainWindow_Loaded;
        StateChanged += (_, _) => OnWindowStateChanged();
        Closing += (_, e) =>
        {
            if (_session.Installing && !_session.RestartPending) e.Cancel = true;
            else _session.Cancel();
        };
    }

    private void ApplyDarkTitleBar()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        var useDark = 1;
        if (DwmSetWindowAttribute(hwnd, DwmUseImmersiveDarkMode, ref useDark, sizeof(int)) != 0)
        {
            _ = DwmSetWindowAttribute(hwnd, DwmUseImmersiveDarkModeLegacy, ref useDark, sizeof(int));
        }
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var userDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PromptOptimizer",
                "WebView2");
            Directory.CreateDirectory(userDataDir);

            var environment = await CoreWebView2Environment.CreateAsync(null, userDataDir);
            await WebView.EnsureCoreWebView2Async(environment);

            var core = WebView.CoreWebView2;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.IsBuiltInErrorPageEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsNonClientRegionSupportEnabled = true; // CSS app-region: drag

            core.NavigationStarting += (_, args) =>
            {
                if (!args.Uri.StartsWith($"https://{VirtualHost}/", StringComparison.OrdinalIgnoreCase))
                {
                    args.Cancel = true;
                }
            };

            core.NewWindowRequested += (_, args) => args.Handled = true;
            core.WebMessageReceived += Core_WebMessageReceived;

            var webRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
            if (!Directory.Exists(webRoot) || !File.Exists(Path.Combine(webRoot, "index.html")))
            {
                ShowInitError($"{_session.NativeText("initError")}\n{webRoot}\n\nnpm --prefix frontend run build");
                return;
            }

            core.SetVirtualHostNameToFolderMapping(
                VirtualHost,
                webRoot,
                CoreWebView2HostResourceAccessKind.Deny);

            core.Navigate($"https://{VirtualHost}/index.html");
        }
        catch (Exception ex)
        {
            ShowInitError($"{_session.NativeText("initError")}\nWebView2\n{ex.Message}");
        }
    }

    private void OnWindowStateChanged()
    {
        // A maximized window with custom chrome extends about 8 px past the screen on every side.
        var maximized = WindowState == WindowState.Maximized;
        RootGrid.Margin = new Thickness(maximized ? 8 : 4);
        WebView.CoreWebView2?.PostWebMessageAsJson(
            JsonSerializer.Serialize(new { @event = "windowState", maximized }, AppSession.JsonOptions));
    }

    private object HandleWindowAction(JsonElement? payload)
    {
        var action = AppSession.DeserializePayload<WindowPayload>(payload).Action;
        switch (action)
        {
            case "minimize":
                WindowState = WindowState.Minimized;
                break;
            case "toggleMaximize":
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                break;
            case "close":
                // After the response is posted, otherwise WebView2 is already gone.
                Dispatcher.BeginInvoke(Close);
                break;
            default:
                throw new ArgumentException($"Unknown window action: {action}");
        }
        return new { done = true };
    }

    private void ShowInitError(string message)
    {
        // Without the web navbar the window needs its native title bar back.
        WindowChrome.SetWindowChrome(this, null);
        WebView.Visibility = Visibility.Collapsed;
        InitErrorText.Text = message;
        InitErrorText.Visibility = Visibility.Visible;
    }

    private async void Core_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!string.Equals(e.Source, $"https://{VirtualHost}/index.html", StringComparison.OrdinalIgnoreCase)) return;

        BridgeRequest? request;
        try
        {
            request = JsonSerializer.Deserialize<BridgeRequest>(e.WebMessageAsJson, AppSession.JsonOptions);
        }
        catch (JsonException)
        {
            return;
        }

        if (request is null || string.IsNullOrWhiteSpace(request.Id))
        {
            return;
        }

        try
        {
            object? data = request.Type switch
            {
                "browseBinary" => HandleBrowseBinary(request.Payload),
                "copyText" => HandleCopyText(request.Payload),
                "window" => HandleWindowAction(request.Payload),
                _ => await _session.InvokeAsync(request.Type, request.Payload)
            };

            PostResponse(new BridgeResponse(request.Id, true, data, null));
            if (request.Type == "installUpdate" && _session.RestartPending) _ = Dispatcher.BeginInvoke(Close);
        }
        catch (Exception ex)
        {
            PostResponse(new BridgeResponse(request.Id, false, null, AppSession.ErrorCode(request.Type, ex),
                (ex as CliExitException)?.ExitCode));
        }
    }

    private object HandleBrowseBinary(JsonElement? payload)
    {
        var req = AppSession.DeserializePayload<BrowsePayload>(payload);
        var title = _session.NativeText("chooseCli").Replace("{provider}", req.Provider.ToDisplay());

        var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = "*.exe, *.cmd|*.exe;*.cmd|*.*|*.*"
        };

        var selected = dialog.ShowDialog(this) == true ? dialog.FileName : null;
        return new { path = selected };
    }

    private object HandleCopyText(JsonElement? payload)
    {
        var req = AppSession.DeserializePayload<CopyPayload>(payload);
        if (string.IsNullOrEmpty(req.Text))
        {
            throw new ArgumentException("No text to copy.");
        }

        try
        {
            Clipboard.SetText(req.Text);
            return new { copied = true };
        }
        catch (COMException)
        {
            throw new InvalidOperationException("The clipboard is busy. Try again.");
        }
    }

    private void PostResponse(BridgeResponse response)
    {
        if (WebView.CoreWebView2 is null) return;
        var json = JsonSerializer.Serialize(response, AppSession.JsonOptions);
        Dispatcher.Invoke(() => WebView.CoreWebView2.PostWebMessageAsJson(json));
    }

    private sealed record BridgeRequest(string Id, string Type, JsonElement? Payload);
    private sealed record BridgeResponse(string Id, bool Ok, object? Data, string? Error, int? Detail = null);
    private sealed record BrowsePayload(CliProvider Provider);
    private sealed record CopyPayload(string Text);
    private sealed record WindowPayload(string Action);
}
