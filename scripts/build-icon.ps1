$ErrorActionPreference = "Stop"
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$root = Split-Path -Parent $PSScriptRoot
$assets = Join-Path $root 'assets'
$artifacts = [IO.Directory]::CreateDirectory((Join-Path $root 'artifacts')).FullName
[xml]$svg = Get-Content -Raw "$assets/FontViewMax.svg"
$extent = [double]$svg.svg.viewBox.Split(" ")[2]
$sizes = 16,20,24,32,40,48,64,96,128,256
$frames = @()
foreach ($n in ($sizes + [int]$svg.svg.width)) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $dc = $visual.RenderOpen()
    $dc.PushTransform([Windows.Media.ScaleTransform]::new($n/$extent,$n/$extent))
    foreach ($path in $svg.svg.path) {
        $brush = [Windows.Media.BrushConverter]::new().ConvertFromString($path.fill)
        $dc.DrawGeometry($brush,$null,[Windows.Media.Geometry]::Parse($path.d))
    }
    $dc.Pop()
    $dc.Close()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($n,$n,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.MemoryStream]::new()
    $encoder.Save($stream)
    if ($n -gt 256) {
        [IO.File]::WriteAllBytes("$artifacts/FontViewMax.png",$stream.ToArray())
    } else {
        $frames += ,$stream.ToArray()
    }
    $stream.Dispose()
}
# ICO directory followed by PNG frames. A zero dimension denotes 256 pixels.
$output = [IO.MemoryStream]::new()
$writer = [IO.BinaryWriter]::new($output)
$writer.Write([int16]0)
$writer.Write([int16]1)
$writer.Write([int16]$sizes.Count)
$offset = 6 + 16*$sizes.Count
for ($i=0; $i -lt $sizes.Count; $i++) {
    $writer.Write([byte]($sizes[$i]%256))
    $writer.Write([byte]($sizes[$i]%256))
    $writer.Write([int16]0)
    $writer.Write([int16]1)
    $writer.Write([int16]32)
    $writer.Write([int]$frames[$i].Length)
    $writer.Write([int]$offset)
    $offset += $frames[$i].Length
}
foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }
[IO.File]::WriteAllBytes("$assets/FontViewMax.ico",$output.ToArray())
$writer.Dispose()
