# Optional local media converter (GIF -> compact looping MP4 & WebM)
# Requires ffmpeg (e.g. `winget install Gyan.FFmpeg`).
$ErrorActionPreference = "Stop"
if (-not (Get-Command ffmpeg -ErrorAction SilentlyContinue)) {
    Write-Host "ffmpeg not found. Install it with: winget install Gyan.FFmpeg" -ForegroundColor Yellow
    exit 1
}
$dir = Join-Path $PSScriptRoot "..\docs\screenshots"
$gifs = @("hero-banner.gif", "effects-live.gif", "dock-live-preview.gif", "wallpapers-live.gif", "quick-settings-live.gif")
foreach ($g in $gifs) {
    $src = Join-Path $dir $g
    $base = [IO.Path]::GetFileNameWithoutExtension($g)
    $mp4 = Join-Path $dir "$base.mp4"
    $webm = Join-Path $dir "$base.webm"
    ffmpeg -y -i $src -movflags faststart -pix_fmt yuv420p -vf "scale=trunc(iw/2)*2:trunc(ih/2)*2" -an -crf 24 $mp4
    ffmpeg -y -i $src -c:v libvpx-vp9 -b:v 0 -crf 32 -pix_fmt yuv420p -an $webm
    Write-Host ("Optimized $g -> MP4 ({0:N0} KB) / WebM ({1:N0} KB)" -f ((Get-Item $mp4).Length / 1KB), ((Get-Item $webm).Length / 1KB))
}
