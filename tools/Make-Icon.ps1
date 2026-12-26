# Regenerate the committed Windows icon from the simple storage-meter motif in assets/icon.svg.
# Windows PowerShell/PowerShell with System.Drawing. The ordinary app build does not require this step.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
function Fill-Rounded($graphics,$brush,[float]$x,[float]$y,[float]$w,[float]$h,[float]$r) {
    $path = [Drawing.Drawing2D.GraphicsPath]::new()
    try {
        $diam = [Math]::Min($r*2,[Math]::Min($w,$h))
        $path.AddArc($x,$y,$diam,$diam,180,90)
        $path.AddArc($x+$w-$diam,$y,$diam,$diam,270,90)
        $path.AddArc($x+$w-$diam,$y+$h-$diam,$diam,$diam,0,90)
        $path.AddArc($x,$y+$h-$diam,$diam,$diam,90,90)
        $path.CloseFigure()
        $graphics.FillPath($brush,$path)
    } finally { $path.Dispose() }
}
$sizes = @(16,24,32,48,64)
$payloads = [Collections.Generic.List[byte[]]]::new()
foreach ($size in $sizes) {
    $image=[Drawing.Bitmap]::new($size,$size,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g=[Drawing.Graphics]::FromImage($image)
    $bg=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(19,33,44))
    $track=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(51,72,88))
    $accents=@([Drawing.Color]::FromArgb(104,235,198),[Drawing.Color]::FromArgb(139,191,255),[Drawing.Color]::FromArgb(255,202,139))
    try {
        $g.Clear([Drawing.Color]::Transparent)
        $g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.ScaleTransform([single]($size/128.0),[single]($size/128.0))
        Fill-Rounded $g $track 2 2 124 124 28
        Fill-Rounded $g $bg 5 5 118 118 25
        $lengths=@(49,29,19)
        for($i=0;$i -lt 3;$i++) {
            $y=26+$i*33
            Fill-Rounded $g $track 35 $y 76 10 5
            $ink=[Drawing.SolidBrush]::new($accents[$i])
            try {
                Fill-Rounded $g $ink 35 $y $lengths[$i] 10 5
                Fill-Rounded $g $ink 17 ($y-1) 12 12 3
            } finally { $ink.Dispose() }
        }
        $stream=[IO.MemoryStream]::new();$writer=[IO.BinaryWriter]::new($stream)
        try {
            $maskStride=[int](4*[Math]::Ceiling($size/32.0))
            $writer.Write([int]40);$writer.Write([int]$size);$writer.Write([int]($size*2))
            $writer.Write([uint16]1);$writer.Write([uint16]32);$writer.Write([int]0)
            $writer.Write([int]($size*$size*4+$maskStride*$size))
            $writer.Write([int]0);$writer.Write([int]0);$writer.Write([int]0);$writer.Write([int]0)
            for($y=$size-1;$y -ge 0;$y--){for($x=0;$x -lt $size;$x++){$c=$image.GetPixel($x,$y);$writer.Write([byte]$c.B);$writer.Write([byte]$c.G);$writer.Write([byte]$c.R);$writer.Write([byte]$c.A)}}
            for($y=$size-1;$y -ge 0;$y--){$mask=[byte[]]::new($maskStride);for($x=0;$x -lt $size;$x++){if($image.GetPixel($x,$y).A -lt 64){$j=[int][Math]::Floor($x/8);$mask[$j]=$mask[$j] -bor (128 -shr ($x%8))}};$writer.Write($mask)}
            $writer.Flush();$payloads.Add($stream.ToArray())
        } finally {$writer.Dispose();$stream.Dispose()}
    } finally {$bg.Dispose();$track.Dispose();$g.Dispose();$image.Dispose()}
}
$out=Join-Path $root 'assets\DiskPulse.ico'
$fs=[IO.File]::Open($out,[IO.FileMode]::Create);$wr=[IO.BinaryWriter]::new($fs)
try {
    $wr.Write([uint16]0);$wr.Write([uint16]1);$wr.Write([uint16]$sizes.Count);$offset=6+16*$sizes.Count
    for($i=0;$i -lt $sizes.Count;$i++){
        $wr.Write([byte]$sizes[$i]);$wr.Write([byte]$sizes[$i]);$wr.Write([byte]0);$wr.Write([byte]0)
        $wr.Write([uint16]1);$wr.Write([uint16]32);$wr.Write([int]$payloads[$i].Length);$wr.Write([int]$offset)
        $offset+=$payloads[$i].Length
    }
    foreach($bytes in $payloads){$wr.Write($bytes)}
} finally {$wr.Dispose();$fs.Dispose()}
Write-Output "Created assets\DiskPulse.ico (16 / 24 / 32 / 48 / 64 px)."
