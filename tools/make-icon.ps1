# Redraws assets\Caffeinate.ico from src\CupIcon.cs. Only needed after changing the cup or its colors.
# Run with Windows PowerShell: powershell -File tools\make-icon.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent

Add-Type -AssemblyName PresentationCore, WindowsBase
Add-Type -Path "$root\src\CupIcon.cs" -ReferencedAssemblies PresentationCore, WindowsBase, System.Xaml

$tile = [Windows.Media.ColorConverter]::ConvertFromString('#CF8A2B')
$cup = [Windows.Media.ColorConverter]::ConvertFromString('#2F1B04')
$images = foreach ($size in 16, 20, 24, 32, 48, 64, 256) {
    $png = [Caffeinate.CupIcon]::ToPng([Caffeinate.CupIcon]::RenderTile($size, $tile, $cup, $true))
    [pscustomobject]@{ Size = $size; Png = $png }
}

New-Item -ItemType Directory -Force "$root\assets" | Out-Null
$writer = New-Object IO.BinaryWriter ([IO.File]::Create("$root\assets\Caffeinate.ico"))
try {
    # ICONDIR, then one ICONDIRENTRY per image, then the PNG data.
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$images.Count)
    $offset = 6 + 16 * $images.Count
    foreach ($image in $images) {
        $writer.Write([byte]($image.Size % 256)); $writer.Write([byte]($image.Size % 256))
        $writer.Write([byte]0); $writer.Write([byte]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$image.Png.Length); $writer.Write([uint32]$offset)
        $offset += $image.Png.Length
    }
    foreach ($image in $images) { $writer.Write([byte[]]$image.Png) }
}
finally { $writer.Close() }
"Wrote $root\assets\Caffeinate.ico"
