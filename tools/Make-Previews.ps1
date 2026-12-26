# Publish ONLY synthetic preview files from a completed --self-test run.
param([Parameter(Mandatory=$true)][string]$SyntheticTestDirectory)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=Split-Path -Parent $PSScriptRoot
$dest=Join-Path $root 'docs\images'
$src=(Resolve-Path -LiteralPath $SyntheticTestDirectory).Path
$mapping=@{'DiskPulse-Sample.png'='dashboard.png';'Appearance-Sample.png'='appearance.png';'Preferences-Sample.png'='preferences.png';'Preferences-Narrow-Sample.png'='preferences-narrow.png';'Meter-1.png'='meter-1.png';'Meter-2.png'='meter-2.png';'Meter-3.png'='meter-3.png';'Meter-4.png'='meter-4.png'}
foreach($key in $mapping.Keys){Copy-Item -LiteralPath (Join-Path $src $key) -Destination (Join-Path $dest $mapping[$key]) -Force}
Copy-Item -LiteralPath (Join-Path $root 'assets\icon.svg') -Destination (Join-Path $dest 'icon.svg') -Force
# Render the meters at 2x using the same source renderer, not a stretched low-resolution image.
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpf=Join-Path (Split-Path -Parent $csc) 'WPF'
$helper=Join-Path $src 'Render-Meters.exe'
$sources=@('Core.cs','View.cs','NativeShell.cs','Chip.cs','Controls.cs','Appearance.cs','App.cs','Tests.cs')|ForEach-Object {Join-Path $root ('src\'+$_)}
& $csc /nologo /target:exe /platform:x64 /main:DiskPulse.PreviewRender ('/out:'+$helper) /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll ('/r:'+(Join-Path $wpf 'UIAutomationClient.dll')) ('/r:'+(Join-Path $wpf 'UIAutomationTypes.dll')) ('/r:'+(Join-Path $wpf 'WindowsBase.dll')) $sources (Join-Path $root 'tools\Render-Meters.cs')
if($LASTEXITCODE -ne 0){throw 'Preview renderer build failed'}
& $helper $dest
if($LASTEXITCODE -ne 0){throw 'Preview renderer failed'}
$canvas=[Drawing.Bitmap]::new(1280,340,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g=[Drawing.Graphics]::FromImage($canvas)
$bg=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(14,22,30))
$panel=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(26,39,50))
$ink=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(240,247,252))
$muted=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(167,185,204))
$mint=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(104,235,198))
$h1=[Drawing.Font]::new('Segoe UI',23,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
$sub=[Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
$label=[Drawing.Font]::new('Segoe UI',21,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
$fmt=[Drawing.StringFormat]::new();$fmt.Alignment=[Drawing.StringAlignment]::Center;$fmt.LineAlignment=[Drawing.StringAlignment]::Center
try{
 $g.Clear([Drawing.Color]::FromArgb(14,22,30));$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
 $g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
 $g.DrawString('DISKPULSE  /  TASKBAR LAYOUTS',$h1,$mint,32,22)
 $g.DrawString('Choose how many drives appear, with the rest available in the dashboard.',$sub,$muted,32,56)
 $names=@('1 drive','2 drives','3 drives','4 drives');$subs=@('Single row','Stacked rows','Two columns','2 × 2 stack')
 for($i=0;$i -lt 4;$i++){
  $x=24+$i*309;$r=[Drawing.Rectangle]::new($x,99,304,195)
  $g.FillRectangle($panel,$r);$g.DrawString($names[$i],$label,$ink,[Drawing.RectangleF]::new($x,111,304,32),$fmt)
  $img=[Drawing.Image]::FromFile((Join-Path $dest ('meter-'+($i+1)+'.png')))
  try{
   $factor=[Math]::Min(2.0,278.0/$img.Width);$iw=[int]($img.Width*$factor);$ih=[int]($img.Height*$factor)
   $g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
   $g.DrawImage($img,$x+[int]((304-$iw)/2),157+[int]((82-$ih)/2),$iw,$ih)
  }finally{$img.Dispose()}
  $g.DrawString($subs[$i],$sub,$muted,[Drawing.RectangleF]::new($x,244,304,28),$fmt)
 }
 $g.DrawString('ILLUSTRATIVE CAPACITIES ONLY  ·  NOT DEVICE READINGS',$sub,$muted,32,312)
 $canvas.Save((Join-Path $dest 'taskbar.png'),[Drawing.Imaging.ImageFormat]::Png)
}finally{foreach($v in @($fmt,$h1,$sub,$label,$bg,$panel,$ink,$muted,$mint,$g,$canvas)){$v.Dispose()}}
Write-Output 'Published synthetic preview assets in docs/images.'
