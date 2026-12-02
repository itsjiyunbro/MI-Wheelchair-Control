param([string]$PythonExe = '')
$ErrorActionPreference = 'Stop'
$project = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
if ($PythonExe) {
    $candidates = @($PythonExe)
} else {
    $candidates = @(
        (Join-Path $PSScriptRoot '.venv/Scripts/python.exe'),
        (Join-Path $project '.venv/Scripts/python.exe')
    )
    $pythonCommand = Get-Command python -ErrorAction SilentlyContinue
    if ($pythonCommand) { $candidates += $pythonCommand.Source }
}
foreach ($candidate in $candidates) {
    if (-not (Test-Path -LiteralPath $candidate)) { continue }
    & $candidate -c 'import sys,tkinter; sys.exit(0 if sys.version_info >= (3,10) else 1)' 2>$null
    if ($LASTEXITCODE -ne 0) { continue }
    & $candidate (Join-Path $PSScriptRoot 'replay_launcher.py')
    exit $LASTEXITCODE
}
Write-Host 'Python 3.10+ with tkinter is required. Run with -PythonExe <path-to-python.exe>.'
exit 1
