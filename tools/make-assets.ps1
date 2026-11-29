# Vẽ icon ClipDeck và xuất: Assets\ClipDeck.ico + các logo PNG cho gói MSIX / Microsoft Store.
# Dùng: powershell -ExecutionPolicy Bypass -File tools\make-assets.ps1
Add-Type -AssemblyName System.Drawing
$assets = Join-Path (Split-Path $PSScriptRoot) 'Assets'
New-Item -ItemType Directory -Force $assets | Out-Null

function New-RoundRect([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

# Vẽ icon kích thước $s tại ($ox,$oy) lên Graphics $g
function Draw-Icon($g, [float]$ox, [float]$oy, [float]$s) {
    $k = $s / 256.0
    $bg = New-RoundRect ($ox + 8*$k) ($oy + 8*$k) (240*$k) (240*$k) (56*$k)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.PointF $ox, $oy), (New-Object System.Drawing.PointF ($ox + $s), ($oy + $s)),
        [System.Drawing.Color]::FromArgb(255, 124, 92, 255), [System.Drawing.Color]::FromArgb(255, 40, 160, 255))
    $g.FillPath($brush, $bg)
    $white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(245, 255, 255, 255))
    $g.FillPath($white, (New-RoundRect ($ox + 64*$k) ($oy + 60*$k) (128*$k) (152*$k) (20*$k)))
    $clip = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 70, 50, 190))
    $g.FillPath($clip, (New-RoundRect ($ox + 98*$k) ($oy + 44*$k) (60*$k) (34*$k) (12*$k)))
    if ($s -ge 32) {
        $line = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 150, 140, 230))
        foreach ($i in 0..2) {
            $w = @(88, 72, 56)[$i]
            $g.FillPath($line, (New-RoundRect ($ox + 84*$k) ($oy + (104 + $i*30)*$k) ($w*$k) (12*$k) (6*$k)))
        }
    }
}

# Ảnh $w x $h, icon cỡ $iconSize đặt giữa, nền trong suốt
function New-Png([int]$w, [int]$h, [float]$iconSize) {
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    Draw-Icon $g (($w - $iconSize) / 2) (($h - $iconSize) / 2) $iconSize
    $g.Dispose()
    return $bmp
}

function Save-Png([int]$w, [int]$h, [float]$iconSize, [string]$name) {
    $b = New-Png $w $h $iconSize
    $ms = New-Object System.IO.MemoryStream   # GDI+ Save(path) lỗi với một số tên file → ghi qua stream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    [System.IO.File]::WriteAllBytes((Join-Path $assets $name), $ms.ToArray())
    $b.Dispose()
}

# ---------- .ico (nhiều kích thước, nén PNG) ----------
$sizes = 16, 24, 32, 48, 64, 256
$pngs = foreach ($s in $sizes) {
    $b = New-Png $s $s $s; $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $b.Dispose(); , $ms.ToArray()
}
$fs = [System.IO.File]::Create((Join-Path $assets 'ClipDeck.ico'))
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $d = $pngs[$i]; $dim = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$dim); $bw.Write([byte]$dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$d.Length); $bw.Write([uint32]$offset)
    $offset += $d.Length
}
foreach ($d in $pngs) { $bw.Write([byte[]]$d) }
$bw.Close()

# ---------- logo MSIX ----------
foreach ($scale in 100, 200) {
    $f = $scale / 100
    Save-Png (44*$f)  (44*$f)  (44*$f)  "Square44x44Logo.scale-$scale.png"
    Save-Png (150*$f) (150*$f) (96*$f)  "Square150x150Logo.scale-$scale.png"
    Save-Png (310*$f) (150*$f) (96*$f)  "Wide310x150Logo.scale-$scale.png"
    Save-Png (50*$f)  (50*$f)  (50*$f)  "StoreLogo.scale-$scale.png"
}
foreach ($t in 16, 24, 32, 48, 256) {
    Save-Png $t $t $t "Square44x44Logo.targetsize-$t.png"
    Save-Png $t $t $t "Square44x44Logo.targetsize-${t}_altform-unplated.png"
}
Write-Output "Đã tạo icon và logo trong $assets"
