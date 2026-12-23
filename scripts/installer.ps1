# Run after publishing the application, notices and update manifest.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Destination,
    [Parameter(Mandatory)][ValidateSet('win-x64','linux-x64','linux-arm64','osx-x64','osx-arm64')][string]$Runtime
)
$ErrorActionPreference = 'Stop'
$root = Join-Path (Split-Path $PSScriptRoot -Parent) 'installer'
$payload = (Resolve-Path -LiteralPath $Destination).Path
if ($Runtime.StartsWith('osx-')) { return } # The disk image is assembled by package-macos.sh.

foreach ($name in 'PromptOptimizer.dll','update-files.json','THIRD-PARTY-NOTICES.txt','wwwroot/index.html') {
    if (!(Test-Path -LiteralPath "$payload/$name" -PathType Leaf)) { throw "Missing $name in publish directory." }
}
if ($Runtime.StartsWith('linux-')) {
    if (!(Test-Path -LiteralPath "$payload/PromptOptimizer" -PathType Leaf)) { throw 'Linux executable missing.' }
    $files = Get-ChildItem -LiteralPath $payload -Recurse -File -Force | ForEach-Object {
        $path = [IO.Path]::GetRelativePath($payload, $_.FullName).Replace('\','/')
        if ($path -notmatch '^[a-zA-Z0-9_][a-zA-Z0-9_.+/-]*$' -or $path -eq 'PUBLISHED_FILES' -or $_.LinkType) {
            throw "Unsupported package path $path."
        }
        if ($path -ne 'install.sh') { $path }
    } | Sort-Object
    $template = Get-Content -LiteralPath "$root/install.sh" -Raw
    $script = $template.Replace("@FILES@", ($files -join [char]10)).Replace([string][char]13, '')
    [IO.File]::WriteAllText("$payload/install.sh", $script)
    if ($IsLinux) {
        & chmod 755 -- "$payload/install.sh"
        if ($LASTEXITCODE) { throw 'Cannot set installer permissions.' }
        & bash "$root/test-linux.sh" "$payload"
        if ($LASTEXITCODE) { throw 'Linux installer checks failed.' }
    }
    return
}

if (!$IsWindows) { throw 'The Windows installer requires Windows and Inno Setup 6.' }
if (!(Test-Path -LiteralPath "$payload/PromptOptimizer.exe" -PathType Leaf)) { throw 'Windows executable missing.' }
$compiler = (Get-Command ISCC.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
if (!$compiler) { $compiler = Join-Path (Get-Item Env:'ProgramFiles(x86)').Value 'Inno Setup 6/ISCC.exe' }
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) { throw 'Inno Setup 6 compiler not found.' }
$version = [Diagnostics.FileVersionInfo]::GetVersionInfo("$payload/PromptOptimizer.dll").ProductVersion.Split('+')[0]
if ($version -notmatch '^\d+\.\d+\.\d+([.-][\w.-]+)?$') { throw 'Missing release version.' }
& $compiler /Q "/DReleaseVersion=$version" "/DPublishDir=$payload" "/O$($PWD.Path)" "$root/windows.iss"
if ($LASTEXITCODE) { throw 'Windows installer compilation failed.' }

# Only hosted CI has a disposable user profile for testing registration and shortcuts.
if ($env:GITHUB_ACTIONS -eq 'true' -and $env:RUNNER_ENVIRONMENT -eq 'github-hosted') {
    & "$root/test-windows.ps1" -Setup "$PWD/PromptOptimizer-win-x64.setup.exe"
}
