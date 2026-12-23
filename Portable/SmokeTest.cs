namespace PromptOptimizer;

// Exercise the real packaged window and both directions of the bridge without
// touching the user's settings, history, clipboard or installed CLI accounts.
internal sealed class SmokeTest : IDisposable
{
    private readonly DirectoryInfo _profile = Directory.CreateTempSubdirectory("PromptOptimizer-smoke-");
    private readonly Timer _timeout = new(_ =>
    {
        Console.Error.WriteLine("Desktop smoke test timed out.");
        Environment.Exit(1);
    }, null, TimeSpan.FromSeconds(45), Timeout.InfiniteTimeSpan);

    public string DirectoryPath => _profile.FullName;
    public AppStorage Storage { get; }
    public bool Passed { get; private set; }

    public SmokeTest()
    {
        Storage = new AppStorage(DirectoryPath);
        Storage.SaveSettings(new AppSettings
        {
            Language = "de",
            LastMode = PromptMode.Bild,
            LastProvider = CliProvider.Antigravity,
            CodexPath = Path.Combine(DirectoryPath, "missing-codex"),
            AntigravityPath = Path.Combine(DirectoryPath, "missing-agy")
        });
    }

    public string Script(string nonce, string key) => $$"""
        <script nonce="{{nonce}}">
        let unauthorizedReply = false;
        window.external.receiveMessage(message => {
          if (JSON.parse(message).id === "no-session") unauthorizedReply = true;
        });
        window.external.sendMessage(JSON.stringify({ id: "no-session", type: "init" }));
        const timer = setInterval(() => {
          const selected = Array.from(document.querySelectorAll('[role="tab"][aria-selected="true"]'));
          if (!document.querySelector("textarea:enabled") || document.querySelector(".window-button")) return;
          if (!["Bild", "Antigravity"].every(name => selected.some(tab => tab.textContent.trim() === name))) return;
          if (unauthorizedReply || document.querySelector("[data-session]")) return;
          if (window.dispatchEvent(new Event("drop", { cancelable: true }))) return;
          clearInterval(timer);
          window.external.sendMessage(JSON.stringify({ session: "{{key}}", type: "smokeReady" }));
        }, 100);
        </script>
        """;

    public void Pass()
    {
        // NSApplication can terminate the process directly when its last window closes.
        if (OperatingSystem.IsMacOS()) _profile.Delete(recursive: true);
        Passed = true;
        Console.WriteLine("Desktop smoke test passed.");
    }

    public void Dispose()
    {
        _timeout.Dispose();
        // On Windows, WebView2 briefly holds files open after the window closes.
        for (var attempt = 0; Directory.Exists(DirectoryPath); attempt++)
        {
            try { _profile.Delete(recursive: true); }
            catch (IOException) when (OperatingSystem.IsWindows() && attempt < 20) { Thread.Sleep(100); }
        }
    }
}
