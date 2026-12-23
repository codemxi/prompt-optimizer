<h1 align="center">Prompt Optimizer</h1>
<p align="center">
  <strong>A desktop prompt editor for writing, coding and image generation.</strong><br>
  Windows, macOS and Linux · 11 interface languages · Codex CLI and Antigravity CLI
</p>
<p align="center">
  <a href="https://github.com/codemxi/prompt-optimizer/releases/latest"><strong>Download the app</strong></a>
  &nbsp; · &nbsp; <a href="#quick-start">Quick start</a>
  &nbsp; · &nbsp; <a href="docs/prompt-design.md">Prompt guide</a>
  &nbsp; · &nbsp; <a href="CHANGELOG.md">Changelog</a>
  &nbsp; · &nbsp; <a href="SECURITY.md">Privacy &amp; security</a>
</p>
<p align="center">
  <a href="https://github.com/codemxi/prompt-optimizer/actions/workflows/desktop.yml"><img alt="Desktop builds and tests" src="https://github.com/codemxi/prompt-optimizer/actions/workflows/desktop.yml/badge.svg"></a>
</p>

<p align="center">
  <img src="docs/desktop.png" alt="The English desktop editor with General, Coding and Image examples, a prompt field and provider controls" width="740">
</p>

Start with a rough idea. Prompt Optimizer uses the CLI you choose to research the subject and refine your draft. Review the changes, ask for a revision and copy the finished prompt in one click. Source links and editing notes stay separate.

## Pick a mode

| General | Coding | Image |
| --- | --- | --- |
| Write to a customer about a delayed order. | Merge CSV files and remove duplicates. | Set a café scene on a rainy evening. |
| Keep the audience, tone and agreed facts intact. | Specify the data rules, edge cases and expected behavior. | Connect lighting, perspective and details to the right subjects. |

The editor produces instructions you can reuse. Run the code, create the image or complete the underlying task in your chosen tool. The [prompt guide](docs/prompt-design.md) shows how a single constraint can change the outcome.

## Download

Choose the package for your processor from the [latest release](https://github.com/codemxi/prompt-optimizer/releases/latest). Each download includes .NET. Verify your file against the release’s `SHA256SUMS`.

| System | Architecture | Launch |
| --- | --- | --- |
| **Windows** | [x64 installer](https://github.com/codemxi/prompt-optimizer/releases/latest/download/PromptOptimizer-win-x64.setup.exe) · [Portable ZIP](https://github.com/codemxi/prompt-optimizer/releases/latest/download/PromptOptimizer-win-x64.zip) | Run Setup and choose an empty folder. For the ZIP, extract everything and start `PromptOptimizer.exe`. Requires WebView2 Runtime. |
| **macOS 14+** | [Apple silicon](https://github.com/codemxi/prompt-optimizer/releases/latest/download/PromptOptimizer-osx-arm64.dmg) · [Intel](https://github.com/codemxi/prompt-optimizer/releases/latest/download/PromptOptimizer-osx-x64.dmg) | Open the disk image and drag the app to a folder you can write to, such as `~/Applications`. |
| **Linux** | [x64](https://github.com/codemxi/prompt-optimizer/releases/latest/download/PromptOptimizer-linux-x64.tar.gz) · [ARM64](https://github.com/codemxi/prompt-optimizer/releases/latest/download/PromptOptimizer-linux-arm64.tar.gz) | Extract the archive. Run `./install.sh` to choose a parent folder and create a launcher. For portable use run `./PromptOptimizer`. |

Windows builds are unsigned. macOS builds are ad hoc signed and lack Apple notarization. Your system may restrict downloaded applications. You can also [build from a trusted checkout](docs/development.md).

<details>
<summary>Desktop libraries for Ubuntu 24.04</summary>

```sh
sudo apt install libwebkit2gtk-4.1-0 libgtk-3-0t64 libnotify4
```

</details>

On Linux, the installer uses Zenity or KDialog when available. You can also enter an absolute parent directory in the terminal or run `./install.sh "$HOME/.local/opt"`. The installer creates a `PromptOptimizer` directory under the selected folder. Files ending in `.update.zip` are for the built-in updater.

## Updates and release notes

Open **Settings → App updates**. Expand **What’s new** for the installed version or select **Check for updates** to contact GitHub. Finish open work and review any new release notes. Choose **Download and restart** to install a newer version.

The app downloads the complete package for your platform and checks its SHA-256 digest. It replaces changed program files, adds new ones and removes obsolete files on the previous version’s file list. Unchanged files stay in place. Settings and history live separately. The app attempts to restore the previous files if the update fails. The installation folder must be writable. On macOS you also need write access to the folder containing the app.

[Full changelog](CHANGELOG.md) · [Update security](SECURITY.md#desktop-updates)

## Quick start

1. Install and sign in to [OpenAI Codex CLI](https://developers.openai.com/codex/cli/) or [Google Antigravity CLI](https://antigravity.google/docs/cli/). The selected tool must support web search.
2. Open **Settings** to choose your language. If the editor cannot find your CLI, select the trusted executable and save.
3. Pick a mode and provider. Enter a draft or select an example. Press **Enter** to submit or **Shift+Enter** for a new line.
4. Describe any changes in the same conversation. Choose **Copy optimized prompt** to copy just the prompt with its line breaks.

**History** keeps up to 100 results locally. Copy a previous result, reuse it as input or rerun it with its original context. Start a new conversation for an unrelated task.

## Languages

The app follows the system language on first launch, with English as the fallback. Change it in **Settings → Language**. Existing profiles keep their original German interface until you change it.

English · Simplified Chinese · Hindi · Spanish · Modern Standard Arabic · French · Bengali · Portuguese · Indonesian · Urdu · German

Arabic and Urdu use a right-to-left layout. The selected language controls the interface and editing notes. Drafts keep their language unless you request a translation. Quoted text, code and previous history entries remain in their original form.

## Privacy and web search

The app opens its own desktop window and runs a local CLI. Every optimization requires a web search. The provider receives your draft and any previous prompt used for a revision. Search terms may reach external search services. Avoid private information and credentials. History is unencrypted on your device.

The editor checks for evidence of a search and an HTTPS reference. Review the source yourself for accuracy and relevance. See [security and privacy](SECURITY.md) and [how the CLI connection works](docs/cli.md).

## Development

Use the .NET 11 SDK, Node.js 24 and PowerShell 7.3 or later. Run the offline checks from the repository root.

```powershell
pwsh -NoProfile -File ./scripts/check.ps1
```

The Windows host uses WPF and WebView2. Linux and macOS use Photino and the system WebKit engine. Both share the React interface and the .NET session, prompt builder, response validation and storage. The app requires no separate browser or local web server.

The benchmark includes 200 synthetic prompt tasks across all three modes. A live evaluation sends data to the selected provider and consumes quota. See [building and testing](docs/development.md) before running it.

[Contributing](CONTRIBUTING.md) · [Report a security issue privately](https://github.com/codemxi/prompt-optimizer/security/advisories/new) · [Releases](https://github.com/codemxi/prompt-optimizer/releases)
