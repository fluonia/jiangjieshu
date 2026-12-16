#Requires -Version 7.2
[CmdletBinding()]
param([string]$Python = 'python', [string]$FFmpeg = 'ffmpeg')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$pythonBin = (Get-Command $Python -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
$ffmpegBin = (Get-Command $FFmpeg -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
Push-Location $root
try {
    & ./scripts/build.ps1 -VideoLayers
    & $pythonBin scripts/score.py
    if ($LASTEXITCODE) { throw 'Score generation failed.' }
    & $pythonBin scripts/show.py movie $ffmpegBin
    if ($LASTEXITCODE) { throw 'Video encoding failed.' }
    & $ffmpegBin -v error -y -i build/motion.mp4 -i build/score.wav -f ffmetadata -i scripts/chapters.txt `
        -map 0:v:0 -map 1:a:0 -map_metadata 2 -map_chapters 2 -c:v copy -af volume=-1.5dB `
        -c:a aac -b:a 192k -movflags +faststart build/showcase.mp4
    if ($LASTEXITCODE) { throw 'Audio/video mux failed.' }
    Write-Host "Built $root/build/showcase.mp4"
} finally { Pop-Location }
