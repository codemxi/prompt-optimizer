# Prompt Optimizer

[![Desktop builds and tests](https://github.com/codemxi/prompt-optimizer/actions/workflows/desktop.yml/badge.svg)](https://github.com/codemxi/prompt-optimizer/actions/workflows/desktop.yml)
[Downloads](https://github.com/codemxi/prompt-optimizer/releases/latest) · [Deutsch](doku/start.md) · [Prompt examples](doku/prompt-design.md) · [Security](SECURITY.md) · [Contributing](CONTRIBUTING.md)

A desktop prompt editor for **Windows, macOS and Linux**. Turn a rough request into a reusable prompt for writing, coding or image generation. Choose **OpenAI Codex CLI** or **Google Antigravity CLI**, review what changed and copy the finished prompt.

The interface is in German. Your prompt can be in another language. The editor keeps the input language unless you ask for a different one.

![Prompt Optimizer desktop interface showing the three modes and the Codex and Antigravity provider selectors](doku/desktop.png)

## Choose a mode

| Mode | A useful starting point | What the editor checks |
| --- | --- | --- |
| **Allgemein** · General | Draft an email about a delayed order | Audience, tone, facts, missing context and the requested output |
| **Coding** | Merge CSV files and remove duplicates | Data rules, edge cases, expected behavior and tests |
| **Bild** · Image | Set a café scene on a rainy evening | Composition, lighting, text, placement and details to preserve |

The editor improves the instructions. Running code, generating images and completing the task are separate steps. Each optimization uses the provider’s web search. Source links and improvement notes stay separate from the prompt.

## Get started

1. Install and sign in to [Codex CLI](https://developers.openai.com/codex/cli/) or [Antigravity CLI](https://antigravity.google/docs/cli/). The selected CLI must support web search. No API key belongs in this project.
2. Choose a [release](https://github.com/codemxi/prompt-optimizer/releases/latest) for your system or [build from source](#build-from-source).
3. Open **Einstellungen** if your provider is missing. Select the trusted CLI executable, save and return to **Optimieren**.
4. Type a draft and press **Enter**. Use **Shift+Enter** for a new line. Select **Optimierten Prompt kopieren** to copy just the prompt, including its line breaks.

To refine a result, describe the change in the same conversation. Start a new conversation for an unrelated task. **Verlauf** stores up to 100 results and lets you copy an earlier prompt directly.

| System | Package | How to start |
| --- | --- | --- |
| Windows x64 | `win-x64.zip` | Extract the whole directory and run `PromptOptimizer.exe`. Requires WebView2 Runtime. |
| macOS 14+ | `osx-arm64.dmg` or `osx-x64.dmg` | Choose Apple silicon or Intel. Open the disk image and drag the app to Applications. |
| Linux desktop | `linux-x64.tar.gz` or `linux-arm64.tar.gz` | Install the desktop libraries below. Extract into a new directory and run `./PromptOptimizer` there. |

Packages include .NET. Windows builds are unsigned. The macOS app is ad hoc signed, without Apple notarization. Operating system policies may restrict downloaded apps. Build from a trusted checkout if your policy requires it.

On Ubuntu 24.04 with a graphical session, install the WebKitGTK, GTK and notification libraries.

```sh
sudo apt install libwebkit2gtk-4.1-0 libgtk-3-0t64 libnotify4
```

## Privacy and web search

The app starts a local executable. The selected provider receives your draft and any previous prompt used for a refinement. Search terms may reach external search services. Avoid private information and credentials. History is stored locally as unencrypted JSON. Read [Security and privacy](SECURITY.md) before using sensitive material.

A result requires evidence of a search and an HTTPS reference. If that check fails, the editor reports an error. Relevance and factual accuracy still need your review.

## Build from source

Use the .NET 11 SDK and Node.js 24. Run these commands in the repository root.

```sh
npm --prefix frontend ci --ignore-scripts
npm --prefix frontend run typecheck
npm --prefix frontend run build
dotnet run --project PromptOptimizer.Tests -c Release
```

On Windows use `dotnet run --project PromptOptimizer.csproj`. On macOS or Linux use `dotnet run --project Portable/Portable.csproj`. Both desktop hosts share the React interface and the .NET session, prompt builder, response validation and storage. No separate browser or local web server is required.

## Test the prompts

The offline tests check the editor with synthetic fixtures. For manual evaluation, `--benchmark` selects from 200 additional cases across the three modes. The example runs **one** live optimization. Removing the ID runs all 200 and consumes provider quota.

```sh
dotnet run --project PromptOptimizer.Tests -- --benchmark Codex A101
```

See the [build and test guide](doku/build-und-tests.md), [prompt design notes](doku/promptqualitaet.md) and [CLI integration](doku/cli-anbindung.md) for details in German.
