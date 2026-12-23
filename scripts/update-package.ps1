[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Root,
    [Parameter(Mandatory)][ValidateSet('win-x64','linux-x64','linux-arm64','osx-x64','osx-arm64')][string]$Runtime,
    [switch]$ManifestOnly,
    [switch]$ArchiveOnly
)
$ErrorActionPreference = 'Stop'
if ($ManifestOnly -and $ArchiveOnly) { throw 'Conflicting package options.' }
$directory = (Resolve-Path -LiteralPath $Root).Path
$mac = $Runtime.StartsWith('osx-')
$prefix = if ($mac) { 'Contents/MacOS/' } else { '' }
$manifest = $prefix + 'update-files.json'
$binary = if ($Runtime -eq 'win-x64') { 'PromptOptimizer.exe' } else { $prefix + 'PromptOptimizer' }
if (!(Test-Path -LiteralPath (Join-Path $directory $binary) -PathType Leaf)) { throw 'Missing desktop executable.' }
$entries = @(Get-ChildItem -LiteralPath $directory -File -Recurse -Force | ForEach-Object {
    if ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Unexpected link in publish output.' }
    $name = [IO.Path]::GetRelativePath($directory,$_.FullName).Replace('\','/')
    if ($name -match '(^|/)(settings\.json|history\.json|\.env.*|\.git|.*\.(pem|pfx|key|log)|unins\d+\..*)$') {
        throw 'Unexpected private or installer file in publish output.'
    }
    $name
})
if (!$ArchiveOnly) {
    $paths = @($entries) + @($manifest)
    if ($mac) { $paths += 'Contents/_CodeSignature/CodeResources' }
    $paths = @($paths | Sort-Object -Unique -CaseSensitive)
    ConvertTo-Json -InputObject $paths -Compress | Set-Content -LiteralPath (Join-Path $directory $manifest) -Encoding utf8NoBOM
}
if ($ManifestOnly) { return }
$paths = Get-Content -LiteralPath (Join-Path $directory $manifest) -Raw | ConvertFrom-Json
$actual = @($entries + @($manifest) | Sort-Object -Unique -CaseSensitive)
if (Compare-Object $actual $paths -CaseSensitive) { throw 'Signed bundle no longer matches its file list.' }
# Both Linux packages must match the private modes used by install.sh (umask 077).
if ($IsLinux -and $Runtime.StartsWith('linux-')) {
    foreach ($path in $paths) {
        $file = Join-Path $directory $path
        $mode = [IO.File]::GetUnixFileMode($file)
        [IO.File]::SetUnixFileMode($file, [IO.UnixFileMode](([int]$mode -band 0x40) -bor 0x180))
    }
}
# The normal Windows ZIP also serves as its update package.
if ($Runtime -ne 'win-x64') {
    $output = Join-Path (Get-Location).Path "PromptOptimizer-$Runtime.update.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($directory, $output, [IO.Compression.CompressionLevel]::Optimal, $false)
}
