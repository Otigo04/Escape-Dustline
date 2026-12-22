# Cuts a raw Unity Recorder clip into a ready-to-post vertical Short (1080x1920, 30 fps, H.264 + AAC).
# Adds a big hook text for the first seconds, an optional call-to-action at the end, fade in/out
# and an optional music bed mixed under the game audio.
#
# Example:
#   ./Tools/Shorts/cut-short.ps1 -In Recordings/Shorts/night_showcase_x.mp4 -Hook "Nachts wird's gefährlich" -Cta "Wishlist: Escape Dustline"
param(
    [Parameter(Mandatory)] [string] $In,
    [string] $Out,
    [string] $Hook = "",
    [string] $Cta = "",
    [double] $Start = 0,
    [double] $Duration = 0,          # 0 = until end of clip
    [double] $HookSeconds = 2.5,
    [double] $CtaSeconds = 2.5,
    [string] $Music = "",            # optional mp3/wav, mixed at -14 dB under the game audio
    [string] $Font = "C:/Windows/Fonts/impact.ttf",
    [switch] $Boost                  # brighter, punchier colours for dark night clips on phone screens
)

$ErrorActionPreference = "Stop"
# ffmpeg wants '.' as decimal separator, a German locale would write '6,5'
[Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]::InvariantCulture

$ffmpeg = (Get-Command ffmpeg -ErrorAction SilentlyContinue).Source
if (-not $ffmpeg) {
    $ffmpeg = Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages" -Recurse -Filter ffmpeg.exe -ErrorAction SilentlyContinue |
        Select-Object -First 1 -ExpandProperty FullName
}
if (-not $ffmpeg) { throw "ffmpeg not found (winget install Gyan.FFmpeg)" }
$ffprobe = Join-Path (Split-Path $ffmpeg) "ffprobe.exe"

$In = (Resolve-Path $In).Path
if (-not $Out) {
    $dir = Join-Path (Split-Path $In) "final"
    New-Item -ItemType Directory -Force $dir | Out-Null
    $Out = Join-Path $dir ([IO.Path]::GetFileNameWithoutExtension($In) + "_short.mp4")
}

$clipLen = [double](& $ffprobe -v error -show_entries format=duration -of csv=p=0 $In)
$len = if ($Duration -gt 0) { [Math]::Min($Duration, $clipLen - $Start) } else { $clipLen - $Start }
$len = [Math]::Round($len, 3)
$fadeOut = [Math]::Max(0, $len - 0.5)

# drawtext needs ':' and '\' escaped and the text in a file avoids quoting trouble
$tmp = Join-Path $env:TEMP "shorts_$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory $tmp | Out-Null
$fontEsc = $Font -replace ':', '\:'

$v = "scale=1080:1920:force_original_aspect_ratio=increase,crop=1080:1920,fps=30,format=yuv420p"
if ($Boost) { $v += ",eq=gamma=1.35:contrast=1.12:saturation=1.35" }
$v += ",fade=t=in:st=0:d=0.3,fade=t=out:st=${fadeOut}:d=0.5"

# Splits text over up to two lines and picks a font size that keeps the widest line inside the 1080 px frame.
function Format-Caption([string] $text, [int] $maxSize) {
    $lines = @($text)
    if ($text.Length -gt 16 -and $text.Contains(' ')) {
        $mid = [int]($text.Length / 2); $best = -1
        for ($i = 0; $i -lt $text.Length; $i++) {
            if ($text[$i] -eq ' ' -and ($best -lt 0 -or [Math]::Abs($i - $mid) -lt [Math]::Abs($best - $mid))) { $best = $i }
        }
        $lines = @($text.Substring(0, $best), $text.Substring($best + 1))
    }
    $longest = ($lines | Measure-Object -Property Length -Maximum).Maximum
    # Impact is narrow: about 0.5 em per character; keep 60 px margin each side
    $size = [Math]::Min($maxSize, [int](960 / ([Math]::Max(1, $longest) * 0.5)))
    return @{ Text = ($lines -join "`n"); Size = $size }
}

$box =  "fontcolor=white:borderw=6:bordercolor=black@0.9:shadowx=0:shadowy=6:shadowcolor=black@0.5"
if ($Hook) {
    $f = Join-Path $tmp "hook.txt"; $cap = Format-Caption $Hook 96; [IO.File]::WriteAllText($f, $cap.Text, (New-Object Text.UTF8Encoding $false))
    $fe = ($f -replace '\\', '/') -replace ':', '\:'
    $v += ",drawtext=fontfile='$fontEsc':textfile='$fe':fontsize=$($cap.Size):text_align=center:line_spacing=12:${box}:x=(w-text_w)/2:y=h*0.18:enable='lt(t,$HookSeconds)'"
}
if ($Cta) {
    $f = Join-Path $tmp "cta.txt"; $cap = Format-Caption $Cta 78; [IO.File]::WriteAllText($f, $cap.Text, (New-Object Text.UTF8Encoding $false))
    $fe = ($f -replace '\\', '/') -replace ':', '\:'
    $ctaStart = [Math]::Max(0, $len - $CtaSeconds)
    $v += ",drawtext=fontfile='$fontEsc':textfile='$fe':fontsize=$($cap.Size):text_align=center:line_spacing=12:${box}:x=(w-text_w)/2:y=h*0.72:enable='gte(t,$ctaStart)'"
}

$hasAudio = [bool](& $ffprobe -v error -select_streams a -show_entries stream=index -of csv=p=0 $In)

$ffArgs = @("-y", "-ss", "$Start", "-t", "$len", "-i", $In)
if ($Music) { $ffArgs += @("-stream_loop", "-1", "-i", (Resolve-Path $Music).Path) }

$a = $null
if ($Music -and $hasAudio) {
    $a = "[0:a]volume=1.0[g];[1:a]volume=-14dB[m];[g][m]amix=inputs=2:duration=first:dropout_transition=0,afade=t=out:st=${fadeOut}:d=0.5[a]"
} elseif ($Music) {
    $a = "[1:a]volume=-6dB,atrim=0:$len,afade=t=out:st=${fadeOut}:d=0.5[a]"
} elseif ($hasAudio) {
    $a = "[0:a]afade=t=out:st=${fadeOut}:d=0.5[a]"
}

$filter = "[0:v]$v[v]"
if ($a) { $filter += ";$a" }
$ffArgs += @("-filter_complex", $filter, "-map", "[v]")
if ($a) { $ffArgs += @("-map", "[a]", "-c:a", "aac", "-b:a", "192k") }
$ffArgs += @("-t", "$len", "-c:v", "libx264", "-preset", "slow", "-crf", "18", "-profile:v", "high", "-movflags", "+faststart", $Out)

& $ffmpeg -hide_banner -loglevel error @ffArgs
$code = $LASTEXITCODE
Remove-Item -Recurse -Force $tmp
if ($code -ne 0) { throw "ffmpeg failed ($code)" }
Write-Output "Short written: $Out"
