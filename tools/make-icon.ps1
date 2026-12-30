# Redraws the app icon from the bird in Assets/Bird.xaml. Run it after changing the bird.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
$assets = "$(Split-Path $PSScriptRoot)/src/CornerCourier/Assets"
$bird = [Windows.Markup.XamlReader]::Parse((Get-Content "$assets/Bird.xaml" -Raw))['Bird']
$images = foreach ($size in 16, 20, 24, 32, 48, 64, 128, 256) {
    $scale = $size / [math]::Max($bird.Width, $bird.Height)
    $w = $bird.Width * $scale; $h = $bird.Height * $scale
    $visual = [Windows.Media.DrawingVisual]::new(); $dc = $visual.RenderOpen()
    $dc.DrawImage($bird, [Windows.Rect]::new(($size - $w) / 2, ($size - $h) / 2, $w, $h)); $dc.Close()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($size, $size, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $png = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.MemoryStream]::new(); $png.Save($stream)
    @{ Size = $size; Bytes = $stream.ToArray() }
}
$out = [IO.BinaryWriter]::new([IO.File]::Create("$assets/app.ico"))
$out.Write([uint16]0); $out.Write([uint16]1); $out.Write([uint16]$images.Count)
$offset = 6 + 16 * $images.Count
foreach ($i in $images) {
    $side = [byte]($i.Size % 256) # 0 means 256
    $out.Write($side); $out.Write($side); $out.Write([uint16]0); $out.Write([uint16]1); $out.Write([uint16]32)
    $out.Write([uint32]$i.Bytes.Length); $out.Write([uint32]$offset); $offset += $i.Bytes.Length
}
foreach ($i in $images) { $out.Write([byte[]]$i.Bytes) }
$out.Close()
