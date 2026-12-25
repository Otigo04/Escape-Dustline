# Runs every day on Orhan's PC (task "Dustline Sicherung"): fetches the newest backup of the server and deletes the older copy,
# but only after the new one has arrived complete. Needs the SSH target "dustline".
$ErrorActionPreference = 'Stop'
$folder = $PSScriptRoot
$log = Join-Path $folder 'protokoll.txt'
function Write-Line($text) { Add-Content -Path $log -Encoding UTF8 -Value ("{0:yyyy-MM-dd HH:mm}  {1}" -f (Get-Date), $text) }
try {
    $remote = '/opt/dustline/dev/backups'
    $answer = ssh -o BatchMode=yes -o ConnectTimeout=20 dustline "cd $remote && f=`$(ls *.dump | tail -1) && sha256sum `$f"
    if ($LASTEXITCODE -ne 0 -or "$answer" -notmatch '^([0-9a-f]{64})\s+([0-9T-]+\.dump)$') { throw "Server nicht erreichbar oder keine Sicherung da: $answer" }
    $hash = $Matches[1]; $name = $Matches[2]
    $file = Join-Path $folder $name
    if (-not (Test-Path $file)) {
        scp -q -o BatchMode=yes "dustline:$remote/$name" "$file.part"
        if ($LASTEXITCODE -ne 0) { throw 'Kopieren abgebrochen' }
        if ((Get-FileHash "$file.part" -Algorithm SHA256).Hash -ne $hash) { throw 'Kopie ist beschaedigt' }
        Move-Item "$file.part" $file
    }
    Get-ChildItem $folder -Filter '*.dump' | Where-Object { $_.Name -ne $name } | Remove-Item
    Write-Line "OK $name ($([math]::Round((Get-Item $file).Length / 1KB)) KB)"
} catch {
    Remove-Item (Join-Path $folder '*.part') -ErrorAction SilentlyContinue
    Write-Line "FEHLER, die alte Kopie bleibt: $_"
    exit 1
}
