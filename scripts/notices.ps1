# Run after npm ci and self-contained dotnet publish. Use the restored packages offline.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Destination,
    [Parameter(Mandatory)][ValidateSet('win-x64','linux-x64','linux-arm64','osx-x64','osx-arm64')][string]$Runtime
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$frontend = Join-Path $root 'frontend'
$destinationPath = (Resolve-Path -LiteralPath $Destination).Path
$published = Get-Content -LiteralPath "$destinationPath/PromptOptimizer.deps.json" -Raw | ConvertFrom-Json -AsHashtable
if (!$published.runtimeTarget.name.EndsWith("/$Runtime") -or
    !$published.libraries.Keys.Where({ $_ -like "runtimepack.Microsoft.NETCore.App.Runtime.$Runtime/*" })) {
    throw "Expected a self-contained publish for $Runtime."
}

function Read-PackageNotices([string]$Directory, [string]$Package) {
    $files = Get-ChildItem -LiteralPath $Directory -File | Sort-Object Name
    $license = $files | Where-Object Name -Match '^(LICEN[CS]E|COPYING)(\.txt|\.md)?$'
    if (!$license) { throw "Missing license for $Package." }
    foreach ($file in $license) { Get-Content -LiteralPath $file.FullName -Raw }
    foreach ($file in $files) {
        if ($file.Name -match '^(NOTICE|CopyrightNotice|THIRD-PARTY-NOTICES)(\.txt|\.md)?$') {
            Get-Content -LiteralPath $file.FullName -Raw
        }
    }
}

$lock = Get-Content -LiteralPath "$frontend/package-lock.json" -Raw | ConvertFrom-Json -AsHashtable
$sections = foreach ($entry in $lock.packages.GetEnumerator()) {
    if (!$entry.Key -or $entry.Value.dev) { continue }
    $directory = Join-Path $frontend $entry.Key
    $manifest = Get-Content -LiteralPath "$directory/package.json" -Raw | ConvertFrom-Json
    if ($manifest.version -ne $entry.Value.version) { throw "Run npm ci for $($manifest.name)." }
    $package = "$($manifest.name)@$($manifest.version)"
    "===== $package ====="
    # React's MIT marker package ships an empty browser entry and no separate license.
    if ($package -eq 'client-only@0.0.1' -and $manifest.license -eq 'MIT' -and
        (Get-Item -LiteralPath "$directory/index.js").Length -eq 0) {
        Get-Content -LiteralPath "$frontend/node_modules/react/LICENSE" -Raw
    } else {
        Read-PackageNotices $directory $package
    }
}

$project = if ($Runtime -eq 'win-x64') { $root } else { Join-Path $root 'Portable' }
$assets = Get-Content -LiteralPath "$project/obj/project.assets.json" -Raw | ConvertFrom-Json -AsHashtable
$sections += foreach ($entry in $published.libraries.GetEnumerator()) {
    if ($entry.Value.type -notin 'package','runtimepack') { continue }
    $package = $entry.Key -replace '^runtimepack\.', ''
    $directory = $assets.packageFolders.Keys | ForEach-Object { Join-Path $_ $package.ToLowerInvariant() } |
        Where-Object { Test-Path -LiteralPath $_ -PathType Container } | Select-Object -First 1
    if (!$directory) { throw "Missing restored package for $package." }
    "===== $package ====="
    if ($package -match '^Photino\.(NET|Native)/') {
        # Both packages declare Apache-2.0 in their NuSpec without bundling its text.
        $spec = Get-ChildItem -LiteralPath $directory -Filter '*.nuspec' -File
        $metadata = ([xml](Get-Content -LiteralPath $spec.FullName -Raw)).package.metadata
        if ($metadata.license.InnerText -ne 'Apache-2.0') { throw "Review license for $package." }
        "$($metadata.authors) $($metadata.copyright)".Trim()
        $apache = Get-Content -LiteralPath "$frontend/node_modules/@heroui/react/LICENSE" -Raw
        $end = 'END OF TERMS AND CONDITIONS'
        if (!$apache.Contains($end)) { throw 'Incomplete Apache-2.0 license.' }
        $apache.Substring(0, $apache.IndexOf($end) + $end.Length)
    } else {
        Read-PackageNotices $directory $package
    }
}

$text = $sections -join "`n`n"
Set-Content -LiteralPath "$destinationPath/THIRD-PARTY-NOTICES.txt" -Value $text -Encoding utf8NoBOM

# The desktop workflow invokes this step immediately after publishing the app.
# macOS builds need their file list inside the bundle before signing.
if ($env:GITHUB_ACTIONS -eq 'true' -and $env:RID -eq $Runtime -and !$Runtime.StartsWith('osx-')) {
    & "$PSScriptRoot/update-package.ps1" -Root $destinationPath -Runtime $Runtime
    & "$PSScriptRoot/installer.ps1" -Destination $destinationPath -Runtime $Runtime
}
