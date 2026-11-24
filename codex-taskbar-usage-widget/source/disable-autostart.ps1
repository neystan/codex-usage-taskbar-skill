$ErrorActionPreference = 'Stop'
$task = Get-ScheduledTask -TaskName 'CodexUsageTaskbarLauncher' -ErrorAction SilentlyContinue
if ($task) {
    $task | Stop-ScheduledTask
    $task | Unregister-ScheduledTask -Confirm:$false
}
$shortcut = Join-Path ([Environment]::GetFolderPath('Startup')) 'Codex Usage Taskbar.lnk'
if (Test-Path -LiteralPath $shortcut) { Remove-Item -LiteralPath $shortcut }
Get-Process -Name 'CodexUsageTaskbar.Launcher','CodexUsageTaskbar' -ErrorAction SilentlyContinue | Stop-Process
Write-Output 'Autostart disabled; the program and source files are retained.'
