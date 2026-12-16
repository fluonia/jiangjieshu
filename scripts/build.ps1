#Requires -Version 7.2
<#
.SYNOPSIS
Build the 57-frame Windows Codex pet, with optional layers for the showcase.
#>
[CmdletBinding()]
param([switch]$VideoLayers)
$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'This build uses System.Drawing on Windows.' }
$root = Split-Path -Parent $PSScriptRoot
$build = Join-Path $root 'build'
$pet = Join-Path $build 'xiaoya'
$layers = Join-Path $build 'layers'
$null = New-Item -ItemType Directory -Force -Path $pet
if ($VideoLayers) { $null = New-Item -ItemType Directory -Force -Path $layers }
Add-Type -AssemblyName System.Drawing
foreach ($name in 'Matte', 'Underlay') {
    if (-not ($name -as [type])) {
        Add-Type -Path (Join-Path $PSScriptRoot "$name.cs") -ReferencedAssemblies System.Drawing.Common,System.Drawing.Primitives,System.Collections
    }
}
# Original GIF indices. Mirrored sequences avoid a large jump at loop boundaries.
$rows = @(
    @(51,52,53,54,53,52),        # idle
    @(33,34,35,36,37,36,35,34),  # right
    @(90,91,92,93,94,93,92,91),  # left
    @(88,89,90,89),              # wave
    @(66,67,68,67,66),           # jump
    @(70,71,72,73,74,73,72,71),  # failed
    @(18,19,20,21,20,19),        # waiting
    @(23,24,25,26,25,24),        # working
    @(10,11,12,13,12,11)         # review
)
$source = [Drawing.Image]::FromFile((Join-Path $root 'assets/source.gif'))
$sheet = [Drawing.Bitmap]::new(1536,1872)
$canvas = [Drawing.Graphics]::FromImage($sheet)
$dimension = [Drawing.Imaging.FrameDimension]::Time
$cache = @{}
try {
    if ($source.Width -ne 300 -or $source.Height -ne 301 -or $source.GetFrameCount($dimension) -ne 107) {
        throw 'Expected the original 300 x 301 GIF with 107 frames.'
    }
    # Decode in order so each partial frame has its preceding GIF state.
    $needed = $rows | ForEach-Object { $_ } | Sort-Object -Unique
    for ($i=0; $i -lt $source.GetFrameCount($dimension); $i++) {
        $null = $source.SelectActiveFrame($dimension,$i)
        if ($i -notin $needed) { continue }
        $frame = [Drawing.Bitmap]::new(192,192)
        $cache[$i] = $frame
        $painter = [Drawing.Graphics]::FromImage($frame)
        try { $painter.DrawImage($source,0,0,192,192) }
        finally { $painter.Dispose() }
        [Matte]::Apply($frame)
    }
    for ($r=0; $r -lt $rows.Count; $r++) {
        for ($j=0; $j -lt $rows[$r].Count; $j++) {
            $f = $rows[$r][$j]
            $lift = if ($r -eq 4) { @(0,4,7,4,0)[$j] } else { 0 }
            $canvas.DrawImageUnscaled($cache[$f],192*$j,208*$r+16-$lift)
            if ($VideoLayers) {
                $null = $source.SelectActiveFrame($dimension,$f)
                $raw = [Drawing.Bitmap]::new($source)
                $layer = [Drawing.Bitmap]::new(192,208)
                try {
                    [Underlay]::Layer($sheet,$raw,$r,$j,$lift,$layer)
                    $layer.Save((Join-Path $layers "$r-$j.png"),[Drawing.Imaging.ImageFormat]::Png)
                } finally {
                    $layer.Dispose()
                    $raw.Dispose()
                }
            }
        }
    }
    $sheet.Save((Join-Path $pet 'spritesheet.png'),[Drawing.Imaging.ImageFormat]::Png)
} finally {
    $canvas.Dispose()
    $source.Dispose()
    $sheet.Dispose()
    foreach ($frame in $cache.Values) { $frame.Dispose() }
}
Copy-Item -LiteralPath (Join-Path $root 'pets/xiaoya/pet.json') -Destination $pet -Force
Compress-Archive -LiteralPath $pet -DestinationPath (Join-Path $build 'jiangjieshu.zip') -Force
Write-Host "Built $build/jiangjieshu.zip"
