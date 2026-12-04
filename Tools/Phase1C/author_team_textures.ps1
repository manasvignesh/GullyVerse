$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing.Common
$project = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$source = Join-Path $project 'Assets/GullyVerse/Experiments/Phase1A3'
$output = Join-Path $project 'Assets/GullyVerse/Resources/Cricket'
New-Item -Path $output -ItemType Directory -Force | Out-Null

$palettes = @(
    @{
        Name = 'LaneCricket'
        AtlasGuid = '25afb5f20e6b4095bb925cf1bcc77cbc'
        MaterialGuid = 'f54508f74c61443db49446855061647a'
        Base = @(57, 124, 137)
        Stripe = @(34, 85, 104)
        Edge = @(231, 184, 102)
    },
    @{
        Name = 'FieldingCricket'
        AtlasGuid = '7fd29d6efda9444bb96223590438301c'
        MaterialGuid = 'a2905f0220d74b9d961174312d758b3b'
        Base = @(210, 139, 57)
        Stripe = @(159, 84, 38)
        Edge = @(244, 205, 108)
    }
)

foreach ($palette in $palettes) {
    $bitmap = [Drawing.Bitmap]::new((Join-Path $source 'Aarav_Atlas.png'))
    try {
        for ($y = 0; $y -lt 512; $y++) {
            for ($x = 512; $x -lt 1024; $x++) {
                $pixel = $bitmap.GetPixel($x, $y)
                if ($pixel.B -gt $pixel.R) {
                    $colors = $palette.Stripe
                    $variation = $pixel.G - 162
                } elseif ($pixel.G -lt 150) {
                    $colors = $palette.Edge
                    $variation = $pixel.G - 107
                } else {
                    $colors = $palette.Base
                    $variation = $pixel.G - 220
                }
                $r = [Math]::Clamp($colors[0] + $variation, 0, 255)
                $g = [Math]::Clamp($colors[1] + $variation, 0, 255)
                $b = [Math]::Clamp($colors[2] + $variation, 0, 255)
                $bitmap.SetPixel($x, $y, [Drawing.Color]::FromArgb($pixel.A, $r, $g, $b))
            }
        }
        $filename = Join-Path $output ($palette.Name + '_Atlas.png')
        $bitmap.Save($filename, [Drawing.Imaging.ImageFormat]::Png)
    } finally {
        $bitmap.Dispose()
    }
    $atlasMeta = (Get-Content (Join-Path $source 'Aarav_Atlas.png.meta') -Raw).Replace(
        '5c0e4eae67f0bdf4b935363e92bbc154', $palette.AtlasGuid)
    Set-Content -LiteralPath ($filename + '.meta') -Value $atlasMeta.TrimEnd() -Encoding utf8
    $material = (Get-Content (Join-Path $source 'AaravSurface.mat') -Raw).Replace(
        '5c0e4eae67f0bdf4b935363e92bbc154', $palette.AtlasGuid).Replace('m_Name: AaravSurface', 'm_Name: ' + $palette.Name)
    $materialPath = Join-Path $output ($palette.Name + '.mat')
    Set-Content -LiteralPath $materialPath -Value $material.TrimEnd() -Encoding utf8
    @"
fileFormatVersion: 2
guid: $($palette.MaterialGuid)
NativeFormatImporter:
  externalObjects: {}
  mainObjectFileID: 2100000
  userData:
  assetBundleName:
  assetBundleVariant:
"@ | Set-Content -LiteralPath ($materialPath + '.meta') -Encoding utf8
}
