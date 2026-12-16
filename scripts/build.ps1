#Requires -Version 7.2
<#
.SYNOPSIS
Build the 57-frame Windows Codex pet from the three source clips.
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'This build uses System.Drawing on Windows.' }
$root = Split-Path -Parent $PSScriptRoot
$build = Join-Path $root 'build'
$pet = Join-Path $build 'xiaoya'
$null = New-Item -ItemType Directory -Force -Path $pet
Add-Type -AssemblyName System.Drawing
foreach ($name in 'Matte','Underlay') {
    if (-not ($name -as [type])) {
        Add-Type -Path (Join-Path $PSScriptRoot "$name.cs") -ReferencedAssemblies System.Drawing.Common,System.Drawing.Primitives,System.Collections
    }
}

# Frame numbers are zero-based. Each row keeps its own scale and registration.
$clips = @('', 'clap', 'talk', 'dance')
$sourceId = @(3,3,3,3,3,1,2,1,2)
$rows = @(
    @(0,2,3,5,6,7),                   # grin and swish tail
    @(28,29,30,31,32,31,30,29),       # cross step
    @(28,29,30,31,32,31,30,29),       # mirrored cross step
    @(55,56,57,56),                   # wave
    @(18,19,19,19,18),                # knee lift
    @(107,108,109,110,111,110,109,108), # facepalm
    @(99,100,101,102,103,101),        # open paws
    @(12,13,14,15,16,17),             # clap
    @(132,133,134,135,136,134)        # point
)
$width = @(320,240,240,320)
$height = @(424,320,240,424)
$length = @(0,167,226,120)
$cache = @{}
$sheet = [Drawing.Bitmap]::new(1536,1872)
$canvas = [Drawing.Graphics]::FromImage($sheet)

function New-PoseCell([Drawing.Bitmap]$Image, [double]$Scale, [int]$Center, [int]$BaseY, [int]$Height) {
    $cell = [Drawing.Bitmap]::new(192,208)
    $paint = [Drawing.Graphics]::FromImage($cell)
    try {
        $paint.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $paint.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $x = [int](96-$Center*$Scale)
        $y = [int]($BaseY-$Height*$Scale)
        $paint.DrawImage($Image,$x,$y,[int]($Image.Width*$Scale),[int]($Image.Height*$Scale))
    } finally { $paint.Dispose() }
    return $cell
}

try {
    $dimension = [Drawing.Imaging.FrameDimension]::Time
    foreach ($k in 1..3) {
        $clip = $clips[$k]
        $source = [Drawing.Image]::FromFile((Join-Path $root "assets/$clip.gif"))
        try {
            if ($source.Width -ne $width[$k] -or $source.Height -ne $height[$k] -or $source.GetFrameCount($dimension) -ne $length[$k]) {
                throw "Unexpected size or frame count for $clip.gif"
            }
            $needed = @(for ($r=0; $r -lt 9; $r++) { if ($sourceId[$r] -eq $k) { $rows[$r] } })
            if ($k -eq 3) { $needed += 16 }
            foreach ($f in ($needed | Sort-Object -Unique)) {
                $null = $source.SelectActiveFrame($dimension,[int]$f)
                $raw = [Drawing.Bitmap]::new($source)
                $cut = [Drawing.Bitmap]::new($source.Width,$source.Height)
                try { [Matte]::Extract($raw,$cut,$k,$f) }
                finally { $raw.Dispose() }
                $cache["$k-$f"] = $cut
            }
        } finally { $source.Dispose() }
    }
    $stance = New-PoseCell $cache['3-16'] 0.473 175 202 424
    for ($r=0; $r -lt $rows.Count; $r++) {
        for ($j=0; $j -lt $rows[$r].Count; $j++) {
            $k = $sourceId[$r]
            $f = $rows[$r][$j]
            $source = $cache["$k-$f"]
            if ($k -eq 3) {
                $scale = @(0.477,0.457,0.457,0.47,0.427)[$r]
                $center = @(161,166,166,153,173)[$r]
                $lift = if ($r -eq 4) { @(0,12,25,12,0)[$j] } else { 0 }
                $cell = New-PoseCell $source $scale $center (202-$lift) 424
                if ($r -eq 2) { $cell.RotateFlip([Drawing.RotateFlipType]::RotateNoneFlipX) }
            } else {
                if ($k -eq 2) {
                    $cell = New-PoseCell $source 0.457 126 19 10
                } elseif ($r -eq 5) {
                    $cell = New-PoseCell $source 0.463 119 14 25
                } else {
                    $cell = New-PoseCell $source 0.465 130 18 42
                }
                [Underlay]::Join($cell,$stance)
            }
            $canvas.DrawImageUnscaled($cell,192*$j,208*$r)
            $cell.Dispose()
        }
    }
    $stance.Dispose()
    $sheet.Save((Join-Path $pet 'spritesheet.png'),[Drawing.Imaging.ImageFormat]::Png)
} finally {
    $canvas.Dispose()
    $sheet.Dispose()
    foreach ($frame in $cache.Values) { $frame.Dispose() }
}
Copy-Item -LiteralPath (Join-Path $root 'pets/xiaoya/pet.json') -Destination $pet -Force
Compress-Archive -LiteralPath $pet -DestinationPath (Join-Path $build 'jiangjieshu.zip') -Force
Write-Host "Built $build/jiangjieshu.zip"
