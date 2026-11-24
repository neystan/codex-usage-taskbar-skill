$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$sdk = Join-Path $env:LOCALAPPDATA 'CodexUsageTaskbar\sdk\dotnet.exe'
$output = Join-Path $env:LOCALAPPDATA 'CodexUsageTaskbar\app'
if (-not (Test-Path -LiteralPath $sdk)) { throw 'Install the .NET 9 SDK in %LOCALAPPDATA%\CodexUsageTaskbar\sdk first.' }
# Stop only this component when rebuilding its files.
Get-ScheduledTask -TaskName 'CodexUsageTaskbarLauncher' -ErrorAction SilentlyContinue | Stop-ScheduledTask
Get-Process -Name 'CodexUsageTaskbar.Launcher','CodexUsageTaskbar' -ErrorAction SilentlyContinue | Stop-Process
foreach ($project in @('CodexUsageTaskbar', 'CodexUsageTaskbar.Launcher')) {
    & $sdk publish (Join-Path $PSScriptRoot "src\$project\$project.csproj") -c Release --self-contained false '-p:AppHostRelativeDotNet=../sdk' -o $output
    if ($LASTEXITCODE -ne 0) { throw "Publish failed: $project" }
}
& (Join-Path $PSScriptRoot 'install-autostart.ps1') -LauncherPath (Join-Path $output 'CodexUsageTaskbar.Launcher.exe')
