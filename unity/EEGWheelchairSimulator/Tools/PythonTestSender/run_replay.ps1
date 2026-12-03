param([string]$PythonExe = '')
$ErrorActionPreference = 'Stop'
$project = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$repoRoot = [IO.Path]::GetFullPath((Join-Path $project '../..'))
if ($PythonExe) {
    $candidates = @(@{ Exe = $PythonExe; Prefix = @() })
} else {
    $candidates = @(
        @{ Exe = (Join-Path $PSScriptRoot '.venv/Scripts/python.exe'); Prefix = @() },
        @{ Exe = (Join-Path $project '.venv/Scripts/python.exe'); Prefix = @() },
        @{ Exe = (Join-Path $repoRoot '.venv/Scripts/python.exe'); Prefix = @() }
    )
    $pythonCommand = Get-Command python -ErrorAction SilentlyContinue
    if ($pythonCommand) { $candidates += @{ Exe = $pythonCommand.Source; Prefix = @() } }
    $pyCommand = Get-Command py -ErrorAction SilentlyContinue
    if ($pyCommand) { $candidates += @{ Exe = $pyCommand.Source; Prefix = @('-3') } }
}
foreach ($candidate in $candidates) {
    if (-not (Test-Path -LiteralPath $candidate.Exe)) { continue }
    $prefix = @($candidate.Prefix)
    & $candidate.Exe @prefix -c 'import sys,tkinter; sys.exit(0 if sys.version_info >= (3,10) else 1)' 2>$null
    if ($LASTEXITCODE -ne 0) { continue }
    & $candidate.Exe @prefix (Join-Path $PSScriptRoot 'replay_launcher.py')
    exit $LASTEXITCODE
}
Write-Host 'Python 3.10+ with tkinter is required. Run with -PythonExe <path-to-python.exe>.'
exit 1
