# Run from any directory. The checks use synthetic data and never invoke a live provider.
[CmdletBinding()]
param([ValidateSet("win-x64","linux-x64","linux-arm64","osx-x64","osx-arm64")][string]$Runtime)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    if (!$Runtime) {
        $Runtime = [System.Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier
        if ($IsWindows) { $Runtime = 'win-x64' }
    }

    $npm = if ($IsWindows) { 'npm.cmd' } else { 'npm' }
    & $npm --prefix frontend ci --ignore-scripts
    node --test frontend/tests/languages.test.mjs frontend/tests/updates.test.mjs
    & $npm --prefix frontend run typecheck
    & $npm --prefix frontend run build
    dotnet run --project PromptOptimizer.Tests -c Release
    $project = if ($Runtime -eq 'win-x64') { 'PromptOptimizer.csproj' } else { 'Portable/Portable.csproj' }
    dotnet build $project -c Release -r $Runtime
    git diff --check
    git diff --cached --check
} finally {
    Pop-Location
}
