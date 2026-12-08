$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$outputRoot = $PSScriptRoot
$buildingList = Get-Content -LiteralPath (Join-Path $outputRoot 'building-list.json') -Raw | ConvertFrom-Json
$png = [System.Drawing.Imaging.ImageFormat]::Png
$rgba = [System.Drawing.Imaging.PixelFormat]::Format32bppArgb
$fontUnit = [System.Drawing.GraphicsUnit]::Pixel

function New-ArtGraphics($bitmap) {
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    return $graphics
}

$preview = [System.Drawing.Bitmap]::new(1440, 1280)
$previewGraphics = New-ArtGraphics $preview
$previewGraphics.Clear([System.Drawing.ColorTranslator]::FromHtml('#E8D8BA'))
$ink = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#35281F'))
$mutedInk = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#695744'))
$tile = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#F4E7CE'))
$rule = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#CBB48B'))
$titleFont = [System.Drawing.Font]::new('Georgia', 34, [System.Drawing.FontStyle]::Bold, $fontUnit)
$subtitleFont = [System.Drawing.Font]::new('Segoe UI', 17, [System.Drawing.FontStyle]::Regular, $fontUnit)
$nameFont = [System.Drawing.Font]::new('Georgia', 22, [System.Drawing.FontStyle]::Bold, $fontUnit)
$slotFont = [System.Drawing.Font]::new('Segoe UI', 15, [System.Drawing.FontStyle]::Bold, $fontUnit)
$labelFormat = [System.Drawing.StringFormat]::new()
$labelFormat.Alignment = [System.Drawing.StringAlignment]::Center

$previewGraphics.DrawString('STARTER BUILDINGS', $titleFont, $ink, 40, 25)
$previewGraphics.DrawString('TOWN PANEL  /  16 BUILDING ICONS', $subtitleFont, $mutedInk, 43, 72)

try {
    foreach ($building in $buildingList) {
        $sourcePath = Join-Path $outputRoot ('native\' + $building.id + '.png')
        $iconPath = Join-Path $outputRoot ('icons-512\' + $building.id + '.png')
        $source = [System.Drawing.Bitmap]::new($sourcePath)
        $icon = [System.Drawing.Bitmap]::new(512, 512, $rgba)
        $iconGraphics = New-ArtGraphics $icon
        try {
            if ($source.Width -lt 512 -or $source.Height -lt 512 -or $source.Width -ne $source.Height) {
                throw "Unexpected native resolution for $($building.name)"
            }
            $iconGraphics.Clear([System.Drawing.Color]::Transparent)
            $iconGraphics.DrawImage($source, [System.Drawing.Rectangle]::new(0, 0, 512, 512), 0, 0, $source.Width, $source.Height, $fontUnit)
            $icon.Save($iconPath, $png)

            $index = [int]$building.id.Substring(0, 2) - 1
            $column = $index % 4
            $row = [int][Math]::Floor($index / 4)
            $tileX = 40 + $column * 344
            $tileY = 112 + $row * 284
            $previewGraphics.FillRectangle($tile, $tileX, $tileY, 328, 270)
            $previewGraphics.DrawRectangle($rule, $tileX, $tileY, 328, 270)
            $previewGraphics.DrawString(('{0:00}' -f ($index + 1)), $slotFont, $mutedInk, $tileX + 14, $tileY + 11)
            $previewGraphics.DrawImage($icon, [System.Drawing.Rectangle]::new(($tileX + 55), ($tileY + 3), 218, 218), 0, 0, 512, 512, $fontUnit)
            $nameRect = [System.Drawing.RectangleF]::new($tileX, ($tileY + 217), 328, 29)
            $roleRect = [System.Drawing.RectangleF]::new($tileX, ($tileY + 245), 328, 24)
            if ($previewGraphics.MeasureString($building.name, $nameFont).Width -gt 316) {
                throw "Preview title overflow for $($building.name)"
            }
            $previewGraphics.DrawString($building.name, $nameFont, $ink, $nameRect, $labelFormat)
            $previewGraphics.DrawString($building.role, $subtitleFont, $mutedInk, $roleRect, $labelFormat)
        }
        finally {
            $source.Dispose()
            $iconGraphics.Dispose()
            $icon.Dispose()
        }
    }
    $preview.Save((Join-Path $outputRoot 'building-icons-preview.png'), $png)
}
finally {
    $previewGraphics.Dispose()
    $preview.Dispose()
    $ink.Dispose()
    $mutedInk.Dispose()
    $tile.Dispose()
    $rule.Dispose()
    $titleFont.Dispose()
    $subtitleFont.Dispose()
    $nameFont.Dispose()
    $slotFont.Dispose()
    $labelFormat.Dispose()
}
