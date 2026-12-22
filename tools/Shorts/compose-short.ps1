# Builds a vertical Short (1080x1920, 30 fps) from an edit list: several segments of one clip, each with its own
# speed, joined in order. A crop of the source (e.g. a landscape game view) sits zoomed in the middle over a blurred,
# darkened copy of itself; captions go into the free space above and below.
#
#   ./Tools/Shorts/compose-short.ps1 -Edl Tools/Shorts/edits/crate.json
#
# Edit list (JSON):
# {
#   "input": "Recordings/Shorts/gameplay_x.mp4",
#   "out": "Recordings/Shorts/final/crate_short.mp4",        optional
#   "crop": "1080:600:0:0",                                   w:h:x:y of the useful picture in the source
#   "zoom": 1.3,                                              >1 crops the sides and enlarges the middle
#   "boost": false,                                           brighter, punchier colours
#   "segments": [ { "start": 31.3, "end": 45.8, "speed": 1 } ],
#   "captions": [ { "text": "...", "from": 0, "to": 3, "pos": "top" | "bottom", "size": 92 } ]
# }
param([Parameter(Mandatory)] [string] $Edl)

$ErrorActionPreference = "Stop"
[Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]::InvariantCulture

$ffmpeg = (Get-Command ffmpeg -ErrorAction SilentlyContinue).Source
if (-not $ffmpeg) {
    $ffmpeg = Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages" -Recurse -Filter ffmpeg.exe -ErrorAction SilentlyContinue |
        Select-Object -First 1 -ExpandProperty FullName
}
if (-not $ffmpeg) { throw "ffmpeg not found (winget install Gyan.FFmpeg)" }
$ffprobe = Join-Path (Split-Path $ffmpeg) "ffprobe.exe"

$e = Get-Content $Edl -Raw -Encoding utf8 | ConvertFrom-Json
$in = (Resolve-Path $e.input).Path
$out = if ($e.out) { $e.out } else {
    Join-Path (Join-Path (Split-Path $in) "final") ([IO.Path]::GetFileNameWithoutExtension($Edl) + "_short.mp4")
}
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null

$crop = if ($e.crop) { $e.crop } else { "iw:ih:0:0" }
$zoom = if ($e.zoom) { [double]$e.zoom } else { 1.0 }
$font = "C\:/Windows/Fonts/impact.ttf"

$tmp = Join-Path $env:TEMP "compose_$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory $tmp | Out-Null

# 1) trim and retime every segment, then join them
$parts = @()
$total = 0.0
$i = 0
foreach ($s in $e.segments) {
    $speed = if ($s.speed) { [double]$s.speed } else { 1.0 }
    $parts += "[0:v]trim=start=$($s.start):end=$($s.end),setpts=(PTS-STARTPTS)/$speed,fps=30,crop=$crop,setsar=1[s$i]"
    $total += ([double]$s.end - [double]$s.start) / $speed
    $i++
}
$joinIn = (0..($i - 1) | ForEach-Object { "[s$_]" }) -join ""
$graph = ($parts -join ";") + ";${joinIn}concat=n=${i}:v=1:a=0[cat]"

# 2) layout: blurred full-height background + zoomed centre picture
$graph += ";[cat]split[bgsrc][fgsrc]"
$graph += ";[bgsrc]scale=-2:1920,crop=1080:1920,boxblur=24:2,eq=brightness=-0.18:saturation=1.2[bg]"
$fgCrop = "crop=iw/${zoom}:ih:(iw-iw/${zoom})/2:0"
$graph += ";[fgsrc]$fgCrop,scale=1080:-2[fg]"
$graph += ";[bg][fg]overlay=0:(H-h)/2"
if ($e.boost) { $graph += ",eq=gamma=1.3:contrast=1.1:saturation=1.3" }

# 3) captions: wrapped to two lines when long, size fitted to the frame width
$box = "fontcolor=white:borderw=7:bordercolor=black@0.95:shadowx=0:shadowy=6:shadowcolor=black@0.5"
$c = 0
foreach ($cap in $e.captions) {
    $text = [string]$cap.text
    $lines = @($text)
    if ($text.Length -gt 16 -and $text.Contains(' ')) {
        $mid = [int]($text.Length / 2); $best = -1
        for ($k = 0; $k -lt $text.Length; $k++) {
            if ($text[$k] -eq ' ' -and ($best -lt 0 -or [Math]::Abs($k - $mid) -lt [Math]::Abs($best - $mid))) { $best = $k }
        }
        $lines = @($text.Substring(0, $best), $text.Substring($best + 1))
    }
    $longest = ($lines | Measure-Object -Property Length -Maximum).Maximum
    $max = if ($cap.size) { [int]$cap.size } else { 96 }
    $size = [Math]::Min($max, [int](960 / ([Math]::Max(1, $longest) * 0.5)))
    $f = Join-Path $tmp "cap$c.txt"
    [IO.File]::WriteAllText($f, ($lines -join "`n"), (New-Object Text.UTF8Encoding $false))
    $fe = ($f -replace '\\', '/') -replace ':', '\:'
    $y = if ($cap.pos -eq "bottom") { "h*0.80-text_h/2" } else { "h*0.17-text_h/2" }
    # a short pop-in: the caption slides 30 px up during its first 0.15 s
    $yAnim = "'$y+30*max(0,1-(t-$($cap.from))/0.15)'"
    $graph += ",drawtext=fontfile='$font':textfile='$fe':fontsize=${size}:text_align=center:line_spacing=14:${box}:x=(w-text_w)/2:y=${yAnim}:enable='between(t,$($cap.from),$($cap.to))'"
    $c++
}
$fadeOut = [Math]::Max(0, $total - 0.4)
$graph += ",fade=t=in:st=0:d=0.2,fade=t=out:st=${fadeOut}:d=0.4,format=yuv420p[v]"

# silent stereo track: platforms handle clips with an audio stream better, and the creator adds a sound in the app
$total = [Math]::Round($total, 3)
if ($env:COMPOSE_DEBUG) { Set-Content $env:COMPOSE_DEBUG $graph -Encoding utf8 }
& $ffmpeg -hide_banner -loglevel error -y -i $in -f lavfi -t $total -i "anullsrc=r=48000:cl=stereo" `
    -filter_complex $graph -map "[v]" -map 1:a -c:v libx264 -preset slow -crf 18 -profile:v high `
    -c:a aac -b:a 128k -t $total -movflags +faststart $out
$code = $LASTEXITCODE
if (-not $env:COMPOSE_DEBUG) { Remove-Item -Recurse -Force $tmp }
if ($code -ne 0) { throw "ffmpeg failed ($code)" }
Write-Output "Short written: $out ($total s)"
