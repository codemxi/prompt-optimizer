# Build and test Prompt Optimizer

Use the .NET 11 SDK, Node.js 24 with npm, Git and PowerShell 7.3 or later. Run commands from the repository root in a clean checkout.

## Run the local checks

```powershell
pwsh -NoProfile -File ./scripts/check.ps1
```

The [check script](../scripts/check.ps1) installs locked frontend dependencies, tests translations and update messages, checks TypeScript, builds the interface and desktop host, runs the .NET tests and checks both Git diffs for whitespace errors. The update tests use synthetic releases and temporary files to exercise checksum validation, extraction, file replacement and rollback. No live model or release requests are needed. Dependency installation may need network access.

For a focused check, run the relevant steps individually. Build the interface before starting either host from a fresh checkout.

```sh
npm --prefix frontend ci --ignore-scripts
node --test frontend/tests/languages.test.mjs frontend/tests/updates.test.mjs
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

Build on the target OS. Use `win-x64`, `linux-x64`, `linux-arm64`, `osx-arm64` or `osx-x64`. Start with fresh output directories for each target so old files, including content-hashed frontend assets, stay out of the new release. For Windows setup, install Inno Setup 6.

```powershell
$rid = 'linux-x64'
$project = if ($rid -eq 'win-x64') { 'PromptOptimizer.csproj' } else { 'Portable/Portable.csproj' }
dotnet publish $project -c Release -r $rid --self-contained true -p:DebugType=None -p:DebugSymbols=false -o publish
pwsh -NoProfile -File ./scripts/notices.ps1 -Destination ./publish -Runtime $rid
```

For a local Windows or Linux build, run these steps next in the same PowerShell session. The [desktop workflow](../.github/workflows/desktop.yml) already invokes them through [notices.ps1](../scripts/notices.ps1) on those platforms.

```powershell
./scripts/update-package.ps1 -Root ./publish -Runtime $rid
./scripts/installer.ps1 -Destination ./publish -Runtime $rid
```

Keep that order. [update-package.ps1](../scripts/update-package.ps1) records the app’s relative file paths in `update-files.json`. On Linux it creates the update ZIP before the installer script adds `install.sh` to the distribution. On Windows, the ordinary portable ZIP doubles as the update archive.

On Windows, start `publish/PromptOptimizer.exe` and verify that the interface loads. On Linux and macOS, run `./publish/PromptOptimizer --smoke-test` in a graphical session. The test uses an isolated profile. Look for both exit code 0 and `Desktop smoke test passed.` On Linux without a display, use `xvfb-run -a ./publish/PromptOptimizer --smoke-test`.

After testing, close the app. On Windows, run `Compress-Archive -Path publish/* -DestinationPath "PromptOptimizer-$rid.zip"`. On Linux, run `tar -czf "PromptOptimizer-$rid.tar.gz" -C publish .` in the same PowerShell session.

On macOS, run `bash scripts/package-macos.sh osx-arm64` after publishing and collecting notices. Use `osx-x64` for Intel. The script writes `Contents/MacOS/update-files.json` before ad hoc signing, checks the signed bundle against the manifest and creates the update ZIP and disk image. See [signing limitations](../SECURITY.md).

## Test installation and updates

Use an isolated account and a dedicated writable folder. Test a path containing spaces.

| Platform | Install | Update asset |
| --- | --- | --- |
| Windows | Run `PromptOptimizer-win-x64.setup.exe` and choose a new or empty folder, or extract the portable ZIP. | `PromptOptimizer-win-x64.zip` |
| Linux | Extract the TAR.GZ and run `./install.sh`. Choose a parent folder for the new `PromptOptimizer` directory and check the desktop launcher. | `PromptOptimizer-<rid>.update.zip` |
| macOS | Drag the app from the DMG into a writable folder. The updater also needs write access to the folder containing the app. | `PromptOptimizer-<rid>.update.zip` |

Open **Settings > App updates** and check the installed version and **What’s new**. **Check for updates** fetches the latest stable release from GitHub. Review the notes and let any optimization finish. If a draft is pending, finish it or copy and clear it before choosing **Download and restart**. If settings have changed, the app offers to save them first.

The [updater](../Updates/UpdateService.cs) downloads the entire ZIP and verifies its size and SHA-256. A staged worker waits for the app to close, then [applies file changes](../Updates/FileUpdate.cs) and restarts it. Unchanged files stay in place. The previous manifest identifies obsolete app files, including retired frontend assets. A collision with an unrelated local file stops the update. A failed replacement or detected restart failure triggers a rollback attempt.

After restart, verify the version, settings, synthetic history and an unrelated test file. If the install lacks a manifest or write access, install a verified release manually in a writable location.

## Prepare a stable release

1. Set `Version` in [Directory.Build.props](../Directory.Build.props) to a higher `X.Y.Z`. Match the macOS short version in `Portable/Info.plist` and increment its build number. Keep the frontend package and lockfile versions in sync. Update the [changelog](../CHANGELOG.md) and the localized release highlights in [Updates.tsx](../frontend/src/components/Updates.tsx) and the language files.
2. Verify all five desktop jobs for the same commit. Download the build artifacts within their seven-day retention period. Keep the final packages intact and generate `SHA256SUMS` from those exact files. CI builds artifacts only. Publishing requires explicit owner authorization.
3. Use a stable tag `vX.Y.Z` with three numeric components. The updater excludes drafts and prereleases. Attach the installers, portable archives, update ZIPs and checksums to the same release. Put the key changes first. Settings previews up to 1,000 characters of the GitHub release notes.
4. Verify the release metadata for each update ZIP. The app requires one exact filename per runtime, state `uploaded`, a tag-specific GitHub download URL, a size of 1 byte to 350 MiB and a GitHub `digest` of `sha256:` followed by 64 hexadecimal digits matching the file. A checksum list alone cannot supply this metadata. Temporary download redirects can expire. Keep the tag and assets fixed and use a new version for corrections.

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

For the last three options, pass a case ID or mode after the provider. Use `General`, `Coding` or `Image`. The original names `Allgemein` and `Bild` remain valid aliases for General and Image. Omitting the filter runs the entire selected set.

Only the input and optional base prompt from each case reach the optimizer. Successful runs print JSON with the response, missing literal strings (`missing`) and the separate review criterion (`rubric`). An empty `missing` list still requires [checking the outcome](prompt-design.md).

The local test summary appears before any live calls. For live evaluation, exit code 1 indicates a failure or missing required text, 2 indicates invalid arguments and 130 indicates cancellation with Ctrl+C.
