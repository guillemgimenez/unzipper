# Genera assets\unzipper.ico (icono de cremallera sobre fondo azul). Solo hace falta ejecutarlo si se quiere cambiar el diseño.
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'assets\unzipper.ico'
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null

function New-Frame([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)

    $m = [single]($s * 0.04); $w = $s - 2 * $m; $r = [single]($s * 0.2)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($m, $m, $r, $r, 180, 90); $path.AddArc($m + $w - $r, $m, $r, $r, 270, 90)
    $path.AddArc($m + $w - $r, $m + $w - $r, $r, $r, 0, 90); $path.AddArc($m, $m + $w - $r, $r, $r, 90, 90)
    $path.CloseFigure()
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.PointF]::new(0, 0)), ([System.Drawing.PointF]::new($s, $s)), ([System.Drawing.Color]::FromArgb(255, 56, 142, 245)), ([System.Drawing.Color]::FromArgb(255, 20, 78, 190))
    $g.FillPath($brush, $path)

    # dientes de la cremallera
    $white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
    $cx = $s / 2.0; $tw = $s * 0.13; $th = $s * 0.07
    $y = $s * 0.12; $i = 0
    while ($y -lt $s * 0.62) {
        $x = if ($i % 2 -eq 0) { $cx - $tw } else { $cx }
        $g.FillRectangle($white, [single]$x, [single]$y, [single]$tw, [single]$th)
        $y += $th * 1.35; $i++
    }
    # cursor (slider)
    $sw = $s * 0.30; $sh = $s * 0.36
    $sx = $cx - $sw / 2; $sy = $s * 0.58
    $sl = New-Object System.Drawing.Drawing2D.GraphicsPath
    $rr = [single]($s * 0.10)
    $sl.AddArc([single]$sx, [single]$sy, $rr, $rr, 180, 90); $sl.AddArc([single]($sx + $sw - $rr), [single]$sy, $rr, $rr, 270, 90)
    $sl.AddArc([single]($sx + $sw - $rr), [single]($sy + $sh - $rr), $rr, $rr, 0, 90); $sl.AddArc([single]$sx, [single]($sy + $sh - $rr), $rr, $rr, 90, 90)
    $sl.CloseFigure()
    $g.FillPath($white, $sl)
    $hole = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 30, 100, 215))
    $hw = $sw * 0.38; $hh = $sh * 0.42
    $g.FillEllipse($hole, [single]($cx - $hw / 2), [single]($sy + $sh * 0.30), [single]$hw, [single]$hh)
    $g.Dispose()
    return $bmp
}

$sizes = 16, 32, 48, 256
$pngs = foreach ($s in $sizes) {
    $b = New-Frame $s; $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
    , $ms.ToArray()
}

$fs = [System.IO.File]::Create($out); $bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $d = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$d); $bw.Write([byte]$d); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$pngs[$i].Length); $bw.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $bw.Write($p) }
$bw.Close(); $fs.Close()
Write-Host "Icono generado: $out"
