# Build and test Prompt Optimizer

Use the .NET 11 SDK, Node.js 24 with npm, Git and PowerShell 7.3 or later. Run commands from the repository root in a clean checkout.

## Run the local checks

```powershell
pwsh -NoProfile -File ./scripts/check.ps1
```

The [check script](../scripts/check.ps1) reinstalls frontend dependencies from the lockfile, tests the language files, checks TypeScript, builds the interface, runs the .NET tests, builds the desktop host and checks staged and unstaged diffs for whitespace errors. It uses synthetic data and makes no live model calls. Dependency installation may need network access.

For a focused check, run the relevant steps individually. Build the interface before starting either host from a fresh checkout.

```sh
npm --prefix frontend ci --ignore-scripts
node --test frontend/tests/languages.test.mjs
npm --prefix frontend run typecheck
npm --prefix frontend run build
dotnet run --project PromptOptimizer.Tests -c Release
```

## Start the desktop app

| Platform | Requirements | Command |
| --- | --- | --- |
| Windows x64 | WebView2 Runtime | `dotnet run --project PromptOptimizer.csproj` |
| Ubuntu 24.04 | Graphical session, `libwebkit2gtk-4.1-0`, `libgtk-3-0t64` and `libnotify4` | `dotnet run --project Portable/Portable.csproj` |
| macOS 14 or later | Apple silicon or Intel | `dotnet run --project Portable/Portable.csproj` |

For a UI change, use an isolated test profile. Check keyboard navigation, narrow and wide layouts, cancellation and recovery from an error. Copy a multiline result from the conversation and from **History**. Compare the clipboard with the optimized prompt, including line breaks.

Under **Settings > Language**, test a saved language and **System language**. Include a right-to-left layout such as Arabic or Urdu. The automated checks cover message keys and placeholders in all 11 languages, preference order, fallback to English and text direction. Check translations and layout separately.

## Build a package

Choose the runtime identifier for the target computer. Windows uses `win-x64`, Linux uses `linux-x64` or `linux-arm64`, and macOS uses `osx-arm64` or `osx-x64`. Start with a fresh `publish` directory for each target. This PowerShell example builds for Linux x64 and collects the licenses for the published dependencies.

```powershell
$rid = 'linux-x64'
$project = if ($rid -eq 'win-x64') { 'PromptOptimizer.csproj' } else { 'Portable/Portable.csproj' }
dotnet publish $project -c Release -r $rid --self-contained true -o publish
pwsh -NoProfile -File ./scripts/notices.ps1 -Destination ./publish -Runtime $rid
```

On Windows, start `publish/PromptOptimizer.exe` and verify that the interface loads. On Linux and macOS, run `./publish/PromptOptimizer --smoke-test` in a graphical session. The test uses an isolated profile. Look for both exit code 0 and `Desktop smoke test passed.` On Linux without a display, use `xvfb-run -a ./publish/PromptOptimizer --smoke-test`.

On macOS, run `bash scripts/package-macos.sh osx-arm64` after publishing for Apple silicon. Use `osx-x64` for Intel. The script creates an ad hoc signed app and a disk image. See the [desktop workflow](../.github/workflows/desktop.yml) for platform checks and [security notes](../SECURITY.md) for signing limitations.

## Run an optional live evaluation

**Each selected case starts a real optimization with web search and can consume provider quota.** The harness uses the automatically detected [CLI](cli.md) and its default model. It leaves local app settings and history alone. Keep live runs out of CI.

Start with one case. Replace `Codex` with `Antigravity` to use the other provider.

```sh
dotnet run --project PromptOptimizer.Tests -- --benchmark Codex A101
```

| Option | Cases without a filter | Selection |
| --- | ---: | --- |
| `--live` | 6 | First six cases in the original suite, no filter |
| `--suite` | 60 | [Original suite](../PromptOptimizer.Tests/PromptCases.json) |
| `--fresh` | 100 | [Second set](../PromptOptimizer.Tests/FreshCases.json) |
| `--benchmark` | 200 | [Benchmark](../PromptOptimizer.Tests/BenchmarkCases.json) |

For the last three options, pass a case ID or mode after the provider. The filters use the same identifiers as saved profiles. General maps to `Allgemein`, Coding to `Coding` and Image to `Bild`. Omitting the filter runs the entire selected set.

Only the input and optional base prompt from each case reach the optimizer. Successful runs print JSON with the response, missing literal strings (`missing`) and the separate review criterion (`rubric`). An empty `missing` list still requires [checking the outcome](prompt-design.md).

The local test summary appears before any live calls. For live evaluation, exit code 1 indicates a failure or missing required text, 2 indicates invalid arguments and 130 indicates cancellation with Ctrl+C.
