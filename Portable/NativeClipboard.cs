using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace PromptOptimizer;

internal static class NativeClipboard
{
    public static async Task<object> CopyAsync(string text)
    {
        if (string.IsNullOrEmpty(text)) throw new ArgumentException("Kein Text zum Kopieren vorhanden.");

        try
        {
            if (OperatingSystem.IsLinux())
            {
                // Use the clipboard of Photino's GTK display on the UI thread, on X11 or Wayland.
                var clipboard = gtk_clipboard_get(gdk_atom_intern("CLIPBOARD", 0));
                if (clipboard == IntPtr.Zero || text.Contains('\0')) throw new InvalidOperationException();
                gtk_clipboard_set_text(clipboard, text, -1);
                gtk_clipboard_store(clipboard);
            }
            else if (OperatingSystem.IsMacOS())
            {
                await CopyOnMacAsync(text);
            }
            else
            {
                throw new PlatformNotSupportedException();
            }
            return new { copied = true };
        }
        catch (Exception)
        {
            throw new InvalidOperationException("Kopieren fehlgeschlagen.");
        }
    }

    private static async Task CopyOnMacAsync(string text)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo("/usr/bin/pbcopy")
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                StandardInputEncoding = new UTF8Encoding(false),
                Environment = { ["LC_ALL"] = "en_US.UTF-8" }
            }
        };
        process.Start();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            await process.StandardInput.WriteAsync(text.AsMemory(), timeout.Token);
            process.StandardInput.Close();
            await process.WaitForExitAsync(timeout.Token);
            if (process.ExitCode != 0) throw new InvalidOperationException();
        }
        finally
        {
            if (!process.HasExited) process.Kill();
        }
    }

    [DllImport("libgdk-3.so.0")]
    private static extern IntPtr gdk_atom_intern([MarshalAs(UnmanagedType.LPUTF8Str)] string name, int onlyIfExists);

    [DllImport("libgtk-3.so.0")]
    private static extern IntPtr gtk_clipboard_get(IntPtr selection);

    [DllImport("libgtk-3.so.0")]
    private static extern void gtk_clipboard_set_text(IntPtr clipboard, [MarshalAs(UnmanagedType.LPUTF8Str)] string text, int length);

    [DllImport("libgtk-3.so.0")]
    private static extern void gtk_clipboard_store(IntPtr clipboard);
}
