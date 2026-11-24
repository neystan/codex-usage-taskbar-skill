$ErrorActionPreference = 'Stop'
$launcher = Join-Path $env:LOCALAPPDATA 'CodexUsageTaskbar\app\CodexUsageTaskbar.Launcher.exe'
if (-not (Test-Path -LiteralPath $launcher)) { throw 'Run setup.ps1 first.' }
Start-Process -FilePath $launcher -WindowStyle Hidden
