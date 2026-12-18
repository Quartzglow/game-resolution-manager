Add-Type -AssemblyName System.Drawing

function New-RoundedPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $rect = New-Object System.Drawing.Rectangle(0, 0, $size, $size)
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, [System.Drawing.Color]::FromArgb(124, 92, 255), [System.Drawing.Color]::FromArgb(66, 132, 255), 45)
    $bgPath = New-RoundedPath 0 0 $size $size ($size * 0.22)
    $g.FillPath($bg, $bgPath)

    $stroke = [Math]::Max(1.4, $size * 0.045)
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, $stroke)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round

    $mx = $size * 0.235
    $my = $size * 0.265
    $mw = $size * 0.53
    $mh = $size * 0.33
    $screen = New-RoundedPath $mx $my $mw $mh ($size * 0.045)
    $screenFill = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(38, 255, 255, 255))
    $g.FillPath($screenFill, $screen)
    $g.DrawPath($pen, $screen)

    $cx = $size * 0.5
    $standTop = $my + $mh
    $standBottom = $standTop + $size * 0.095
    $g.DrawLine($pen, $cx, $standTop, $cx, $standBottom)
    $g.DrawLine($pen, $cx - $size * 0.105, $standBottom, $cx + $size * 0.105, $standBottom)

    $arrowColor = [System.Drawing.Color]::FromArgb(245, 255, 255, 255)
    $arrowPen = New-Object System.Drawing.Pen($arrowColor, [Math]::Max(1.2, $size * 0.032))
    $arrowPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $arrowPen.EndCap = [System.Drawing.Drawing2D.LineCap]::ArrowAnchor
    $midY = $my + $mh * 0.55
    $g.DrawLine($arrowPen, $mx + $mw * 0.66, $midY, $mx + $mw * 0.34, $midY)

    $pen.Dispose()
    $arrowPen.Dispose()
    $screenFill.Dispose()
    $screen.Dispose()
    $bgPath.Dispose()
    $bg.Dispose()
    $g.Dispose()
    return $bmp
}

$out = Join-Path $PSScriptRoot 'app.ico'
$frames = New-Object System.Collections.ArrayList
foreach ($size in @(16, 24, 32, 48, 64, 128, 256)) {
    $bmp = New-IconBitmap $size
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    [void]$frames.Add(@($size, $ms.ToArray()))
    $ms.Dispose()
    $bmp.Dispose()
}

$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$frames.Count)
$offset = 6 + 16 * $frames.Count
foreach ($frame in $frames) {
    $size = [int]$frame[0]
    $data = [byte[]]$frame[1]
    if ($size -ge 256) { $dim = 0 } else { $dim = $size }
    $bw.Write([byte]$dim)
    $bw.Write([byte]$dim)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$data.Length)
    $bw.Write([UInt32]$offset)
    $offset += $data.Length
}
foreach ($frame in $frames) { $bw.Write([byte[]]$frame[1]) }
$bw.Flush()
$bw.Close()
$fs.Close()
Write-Host "Icon: $out ($((Get-Item $out).Length) bytes)"
