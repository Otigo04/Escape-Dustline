# Sets up the daily copy once. Run it again after changing sicherung-holen.ps1.
$folder = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Dustline-Sicherung'
New-Item -ItemType Directory -Force $folder | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'sicherung-holen.ps1') $folder -Force
$action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$folder\sicherung-holen.ps1`""
$trigger = New-ScheduledTaskTrigger -Daily -At '12:00'
# catches up when the PC was off at noon
$settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Minutes 15)
Register-ScheduledTask -TaskName 'Dustline Sicherung' -Action $action -Trigger $trigger -Settings $settings -Description 'Holt die neueste Sicherung des Dustline-Servers' -Force | Out-Null
Write-Output $folder
