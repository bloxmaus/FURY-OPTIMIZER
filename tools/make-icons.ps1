Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

function New-IconBitmap([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap($s, $s, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    # rounded-square background
    $r = [single]($s * 0.22)
    $d = [single]($r * 2)
    $w = [single]($s - 1)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, $d, $d, 180, 90)
    $path.AddArc($w - $d, 0, $d, $d, 270, 90)
    $path.AddArc($w - $d, $w - $d, $d, $d, 0, 90)
    $path.AddArc(0, $w - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $rect = New-Object System.Drawing.RectangleF(0, 0, $s, $s)
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::FromArgb(255, 28, 33, 46), [System.Drawing.Color]::FromArgb(255, 7, 9, 13), 90.0)
    $g.FillPath($bg, $path)

    # subtle inner glow at top
    $gh = [single]($s * 0.5)
    $glowRect = [System.Drawing.RectangleF]::new(0, 0, [single]$s, $gh)
    $glow = [System.Drawing.Drawing2D.LinearGradientBrush]::new($glowRect, [System.Drawing.Color]::FromArgb(46, 255, 110, 30), [System.Drawing.Color]::FromArgb(0, 255, 110, 30), 90.0)
    $g.SetClip($path)
    $g.FillRectangle($glow, $glowRect)
    $g.ResetClip()

    # border
    $bw = [single]([Math]::Max(1.0, $s * 0.018))
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 62, 72, 94), $bw)
    $g.DrawPath($pen, $path)

    # lightning bolt
    $pts24 = @(@(15.2, 1.8), @(3.8, 13.4), @(10.9, 13.4), @(8.8, 22.2), @(20.2, 10.2), @(13.1, 10.2), @(16.4, 1.8))
    $scale = ($s * 0.76) / 20.4
    $offX = $s * 0.5 - 12.0 * $scale
    $offY = $s * 0.5 - 12.0 * $scale
    $pts = New-Object 'System.Drawing.PointF[]' $pts24.Count
    for ($i = 0; $i -lt $pts24.Count; $i++) {
        $pts[$i] = New-Object System.Drawing.PointF([single]($offX + $pts24[$i][0] * $scale), [single]($offY + $pts24[$i][1] * $scale))
    }
    $gradRect = New-Object System.Drawing.RectangleF(($s * 0.2), ($s * 0.08), ($s * 0.6), ($s * 0.84))
    $bolt = New-Object System.Drawing.Drawing2D.LinearGradientBrush($gradRect, [System.Drawing.Color]::FromArgb(255, 255, 205, 96), [System.Drawing.Color]::FromArgb(255, 255, 72, 18), 90.0)
    $g.FillPolygon($bolt, $pts)

    $g.Dispose()
    return $bmp
}

function Get-PngBytes([int]$s) {
    $bmp = New-IconBitmap $s
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return [byte[]]$ms.ToArray()
}

$root = Split-Path -Parent $PSScriptRoot
$winDir = Join-Path $root 'windows'
$resDir = Join-Path $root 'android\res'

# ---- ICO (256, 64, 48, 32, 24, 16) ----
$sizes = @(256, 64, 48, 32, 24, 16)
$imgs = @()
foreach ($sz in $sizes) { $imgs += ,(Get-PngBytes $sz) }
$icoPath = Join-Path $winDir 'app.ico'
$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]; $len = $imgs[$i].Length
    $dim = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
    $bw.Write($dim); $bw.Write($dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$len); $bw.Write([uint32]$offset)
    $offset += $len
}
foreach ($img in $imgs) { $bw.Write([byte[]]$img) }
$bw.Close()
Write-Output "ICO: $icoPath ($((Get-Item $icoPath).Length) bytes)"

# ---- Android mipmaps ----
$dens = @{ 'mdpi' = 48; 'hdpi' = 72; 'xhdpi' = 96; 'xxhdpi' = 144; 'xxxhdpi' = 192 }
foreach ($k in $dens.Keys) {
    $dir = Join-Path $resDir ("mipmap-" + $k)
    New-Item -ItemType Directory -Force $dir | Out-Null
    $bmp = New-IconBitmap $dens[$k]
    $out = Join-Path $dir 'ic_launcher.png'
    $bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Output "PNG: $out"
}
