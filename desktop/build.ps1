#Requires -Version 7.2
[CmdletBinding()]
param([switch]$Test)
$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'Build on Windows with .NET Framework 4.8.' }
$repo = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $repo 'build/windows'
$null = New-Item -ItemType Directory -Path $outDir -Force
$net = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
if (!(Test-Path "$net/csc.exe")) { $net = Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319' }
$sheetPath = Join-Path $repo 'pets/xiaoya/spritesheet.png'
$dancePath = Join-Path $outDir 'dance.png'
$icoPath = Join-Path $outDir 'pet.ico'
$exe = Join-Path $outDir 'Jiangjieshu.exe'

Add-Type -AssemblyName System.Drawing
if (-not ('Matte' -as [type])) {
    Add-Type -Path "$repo/scripts/Matte.cs" -ReferencedAssemblies System.Drawing.Common,System.Drawing.Primitives,System.Collections
}
# Keep the longer choreography independent of the 9-row Codex format.
$source = [Drawing.Image]::FromFile((Join-Path $repo 'assets/dance.gif'))
$dance = [Drawing.Bitmap]::new(1920,2496)
$canvas = [Drawing.Graphics]::FromImage($dance)
$canvas.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$canvas.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
try {
    $dim = [Drawing.Imaging.FrameDimension]::Time
    if ($source.GetFrameCount($dim) -ne 120) { throw 'Unexpected dance clip' }
    for ($i=0; $i -lt 120; $i++) {
        $null = $source.SelectActiveFrame($dim,$i)
        $raw = [Drawing.Bitmap]::new($source)
        $cut = [Drawing.Bitmap]::new(320,424)
        try {
            [Matte]::Extract($raw,$cut,3,$i)
            $canvas.DrawImage($cut,[int](192*($i%10)+24),[int](208*[Math]::Floor($i/10)+11),144,191)
        } finally {
            $raw.Dispose()
            $cut.Dispose()
        }
    }
    $dance.Save($dancePath,[Drawing.Imaging.ImageFormat]::Png)
} finally {
    $canvas.Dispose()
    $dance.Dispose()
    $source.Dispose()
}

# Encode a multi-resolution application icon using the original idle pose.
$sheet = [Drawing.Bitmap]::new($sheetPath)
$icons = @()
$sizes = @(16,24,32,48,64)
foreach ($size in $sizes) {
    $icon = [Drawing.Bitmap]::new($size,$size)
    $painter = [Drawing.Graphics]::FromImage($icon)
    $painter.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $painter.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $dest = [Drawing.Rectangle]::new(0,0,$size,$size)
    $painter.DrawImage($sheet,$dest,68,19,51,51,[Drawing.GraphicsUnit]::Pixel)
    $stream = [IO.MemoryStream]::new()
    $icon.Save($stream,[Drawing.Imaging.ImageFormat]::Png)
    $icons += ,$stream.ToArray()
    $stream.Dispose(); $painter.Dispose(); $icon.Dispose()
}
$sheet.Dispose()
$writer = [IO.BinaryWriter]::new([IO.File]::Create($icoPath))
try {
    $writer.Write([int16]0); $writer.Write([int16]1); $writer.Write([int16]$icons.Count)
    $offset = 6 + 16*$icons.Count
    for ($i=0; $i -lt $icons.Count; $i++) {
        $writer.Write([byte]$sizes[$i]); $writer.Write([byte]$sizes[$i])
        $writer.Write([int16]0); $writer.Write([int16]1); $writer.Write([int16]32)
        $writer.Write([int]$icons[$i].Length); $writer.Write([int]$offset)
        $offset += $icons[$i].Length
    }
    foreach ($entry in $icons) { $writer.Write([byte[]]$entry) }
} finally { $writer.Dispose() }

$compilerArgs = @('/nologo','/target:winexe','/platform:anycpu','/optimize+','/codepage:65001',
    "/out:$exe","/win32icon:$icoPath","/win32manifest:$PSScriptRoot\app.manifest",
    "/resource:$sheetPath,poses.png","/resource:$dancePath,dance.png","/resource:$icoPath,pet.ico",
    "/reference:$net\WPF\WindowsBase.dll","/reference:$net\WPF\PresentationCore.dll",
    "/reference:$net\WPF\PresentationFramework.dll","/reference:$net\System.Xaml.dll",
    '/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll',
    "$PSScriptRoot\Program.cs","$PSScriptRoot\Motion.cs","$PSScriptRoot\Panel.cs","$PSScriptRoot\Tests.cs")
& "$net/csc.exe" @compilerArgs
if ($LASTEXITCODE) { throw 'Compilation failed.' }
if ($Test) {
    $testRun = Start-Process -FilePath $exe -ArgumentList '--self-test' -WorkingDirectory $outDir -PassThru -Wait -WindowStyle Hidden
    Get-Content (Join-Path $outDir 'test-results.txt') -Encoding utf8
    if ($testRun.ExitCode) { throw 'Desktop checks failed.' }
}
Compress-Archive -LiteralPath $exe,"$PSScriptRoot\使用说明.txt","$repo/LICENSE","$repo/NOTICE.md" -DestinationPath "$outDir/Jiangjieshu-Windows.zip" -Force
Write-Host "Ready: $outDir/Jiangjieshu-Windows.zip"
