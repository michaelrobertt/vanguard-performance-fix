# Gera icone.ico com o mesmo desenho de logo.svg.
Add-Type -AssemblyName System.Drawing
$imagens = foreach ($t in 16, 32, 48, 256) {
    $b = New-Object Drawing.Bitmap $t, $t; $g = [Drawing.Graphics]::FromImage($b)
    $g.SmoothingMode = 'AntiAlias'; $g.ScaleTransform($t / 256, $t / 256)
    $vermelho = [Drawing.Color]::FromArgb(209, 54, 57)
    $pino = New-Object Drawing.Pen $vermelho, 12; $borda = New-Object Drawing.Pen $vermelho, 10
    foreach ($p in 88, 128, 168) { $g.DrawLine($pino, $p, 16, $p, 44); $g.DrawLine($pino, $p, 212, $p, 240); $g.DrawLine($pino, 16, $p, 44, $p); $g.DrawLine($pino, 212, $p, 240, $p) }
    $g.FillRectangle((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(18, 18, 18))), 44, 44, 168, 168); $g.DrawRectangle($borda, 44, 44, 168, 168)
    $cinza = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(92, 92, 92))
    $g.FillRectangle((New-Object Drawing.SolidBrush $vermelho), 74, 74, 48, 48)
    $g.FillRectangle($cinza, 134, 74, 48, 48); $g.FillRectangle($cinza, 74, 134, 48, 48); $g.FillRectangle($cinza, 134, 134, 48, 48)
    $m = New-Object IO.MemoryStream; $b.Save($m, 'Png'); $g.Dispose(); $b.Dispose(); , $m.ToArray()
}
$tamanhos = 16, 32, 48, 256
$w = New-Object IO.BinaryWriter ([IO.File]::Create((Join-Path $PSScriptRoot 'icone.ico')))
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]4); $pos = 6 + 16 * 4
for ($i = 0; $i -lt 4; $i++) { $d = $tamanhos[$i] % 256; $w.Write([byte]$d); $w.Write([byte]$d); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$imagens[$i].Length); $w.Write([uint32]$pos); $pos += $imagens[$i].Length }
foreach ($x in $imagens) { $w.Write([byte[]]$x) }
$w.Close()
