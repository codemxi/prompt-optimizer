[CmdletBinding()]
param([Parameter(Mandatory)][string]$Setup)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'Windows installer tests require a disposable hosted runner.'
}

$test = Join-Path $env:RUNNER_TEMP ("setup-" + [guid]::NewGuid().ToString('N'))
$occupied = Join-Path $test 'Already used'
$chosen = Join-Path $test 'Chosen directory'
$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'Prompt Optimizer.lnk'
if (Test-Path -LiteralPath $shortcut) { throw 'Unexpected existing shortcut.' }
[void][IO.Directory]::CreateDirectory($occupied)
[IO.File]::WriteAllText("$occupied/PromptOptimizer.exe", 'untouched')

function Invoke-SetupCheck([string]$Program, [string]$Options) {
    $process = Start-Process -FilePath $Program -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART $Options" -WindowStyle Hidden -PassThru
    if (!$process.WaitForExit(90000)) { throw 'Setup test timed out.' }
    return $process.ExitCode
}

if ((Invoke-SetupCheck $Setup "/SP- /DIR=""$occupied""") -eq 0 -or
    [IO.File]::ReadAllText("$occupied/PromptOptimizer.exe") -ne 'untouched') { throw 'Unsafe destination accepted.' }
if ((Invoke-SetupCheck $Setup "/SP- /DIR=""$chosen""") -ne 0) { throw 'Installation failed.' }
foreach ($path in $shortcut, "$chosen/PromptOptimizer.exe", "$chosen/update-files.json", "$chosen/wwwroot/index.html") {
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing $path after installation." }
}
[IO.File]::WriteAllText("$chosen/preserve.txt", 'untouched')
if ((Invoke-SetupCheck "$chosen/unins000.exe" '') -ne 0 -or
    (Test-Path -LiteralPath $shortcut) -or (Test-Path -LiteralPath "$chosen/PromptOptimizer.exe") -or
    [IO.File]::ReadAllText("$chosen/preserve.txt") -ne 'untouched') { throw 'Uninstall check failed.' }
'Windows installer checks passed.'
