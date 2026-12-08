$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = $PSScriptRoot
$png = [Drawing.Imaging.ImageFormat]::Png
$px = [Drawing.GraphicsUnit]::Pixel
$rgba = [Drawing.Imaging.PixelFormat]::Format32bppArgb
$meta = Get-Content (Join-Path $root 'native-metadata.json') -Raw | ConvertFrom-Json
$spec = Get-Content (Join-Path $root 'ui-layout.json') -Raw | ConvertFrom-Json
foreach ($folder in @('characters','panels','screens','backgrounds','overlays','goods-256','combined-blank')) {
    New-Item -ItemType Directory (Join-Path $root $folder) -Force | Out-Null
}
function C($hex) { return [Drawing.ColorTranslator]::FromHtml($hex) }
function G($b) {
    $g=[Drawing.Graphics]::FromImage($b)
    $g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.CompositingQuality=[Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    return $g
}
function Canvas([int]$w=1920,[int]$h=1080) {
    $bitmap=[Drawing.Bitmap]::new($w,$h,$rgba)
    $canvasGraphics=[Drawing.Graphics]::FromImage($bitmap)
    $canvasGraphics.Clear([Drawing.Color]::Black)
    $canvasGraphics.Dispose()
    return $bitmap
}
function Fill($g,$color,$x,$y,$w,$h) {
    $b=[Drawing.SolidBrush]::new($color); $g.FillRectangle($b,[single]$x,[single]$y,[single]$w,[single]$h); $b.Dispose()
}
function Rule($g,$color,$x,$y,$w,$h,$thickness=2) {
    $p=[Drawing.Pen]::new((C $color),$thickness);$g.DrawRectangle($p,[single]$x,[single]$y,[single]$w,[single]$h);$p.Dispose()
}
function Text($g,$value,$x,$y,$w,$h,$size=28,$color='#30251E',$family='Segoe UI',$bold=$false,$align='Near') {
    $style=if($bold){[Drawing.FontStyle]::Bold}else{[Drawing.FontStyle]::Regular}
    $font=[Drawing.Font]::new($family,[single]$size,$style,$px)
    $brush=[Drawing.SolidBrush]::new((C $color))
    $sf=[Drawing.StringFormat]::new();$sf.Alignment=[Drawing.StringAlignment]::$align
    $sf.LineAlignment=[Drawing.StringAlignment]::Near
    $sf.Trimming=[Drawing.StringTrimming]::None
    $sf.FormatFlags=[Drawing.StringFormatFlags]::LineLimit
    $rect=[Drawing.RectangleF]::new($x,$y,$w,$h)
    $measured=$g.MeasureString($value,$font,[Drawing.SizeF]::new($w,10000),$sf)
    if($measured.Height -gt $h+3) { throw "Text exceeds area: $value ($($measured.Height) > $h)" }
    $g.DrawString($value,$font,$brush,$rect,$sf)
    $font.Dispose();$brush.Dispose();$sf.Dispose()
}
function Pic($g,$path,$x,$y,$w,$h) {
    $im=[Drawing.Bitmap]::new($path)
    $g.DrawImage($im,[Drawing.Rectangle]::new($x,$y,$w,$h),0,0,$im.Width,$im.Height,$px)
    $im.Dispose()
}
function Fit($g,$path,$x,$y,$w,$h) {
    $im=[Drawing.Bitmap]::new($path);$s=[Math]::Min($w/$im.Width,$h/$im.Height)
    $dw=[int]($im.Width*$s);$dh=[int]($im.Height*$s)
    $g.DrawImage($im,[Drawing.Rectangle]::new(($x+($w-$dw)/2),($y+($h-$dh)/2),$dw,$dh),0,0,$im.Width,$im.Height,$px)
    $im.Dispose()
}
function Save($b,$path) { $b.Save((Join-Path $root $path),$png) }
function Frame($g,$x,$y,$w,$h) {
    # Mechanical nine-slice of generated board; retains corner shape and title band.
    $im=[Drawing.Bitmap]::new((Join-Path $root 'native/dialog-board.png'))
    $sx=@(14,74,1988,2048);$sy=@(23,173,691,735)
    $dx=@($x,($x+28),($x+$w-28),($x+$w));$dy=@($y,($y+104),($y+$h-24),($y+$h))
    for($row=0;$row -lt 3;$row++) {for($col=0;$col -lt 3;$col++) {
        $g.DrawImage($im,[Drawing.Rectangle]::new($dx[$col],$dy[$row],($dx[$col+1]-$dx[$col]),($dy[$row+1]-$dy[$row])),[single]$sx[$col],[single]$sy[$row],[single]($sx[$col+1]-$sx[$col]),[single]($sy[$row+1]-$sy[$row]),$px)
    }}
    $im.Dispose()
}
function Button($g,$label,$x,$y,$w,$h,$primary=$false) {
    $base=if($primary){'#29483F'}else{'#563A28'}
    Fill $g (C '#271D16') ($x+3) ($y+4) $w $h
    Fill $g (C $base) $x $y $w $h
    Rule $g '#BD9655' $x $y $w $h 2
    Rule $g '#83613C' ($x+5) ($y+5) ($w-10) ($h-10) 1
    Text $g $label ($x+12) ($y+($h-36)/2) ($w-24) 40 27 '#F6E9CB' 'Georgia' $false 'Center'
}

# Export subject-only transparent character canvases; alpha bounds come from read-only QA.
foreach($id in $spec.characterIds) {
    $im=[Drawing.Bitmap]::new((Join-Path $root "native/$id.png"));$bb=$meta.$id.alpha_bbox
    $b=Canvas 768 1024;$g=G $b;$g.Clear([Drawing.Color]::Transparent)
    $sw=$bb[2]-$bb[0];$sh=$bb[3]-$bb[1];$s=[Math]::Min(736/$sw,992/$sh)
    $dw=[int]($sw*$s);$dh=[int]($sh*$s)
    $g.DrawImage($im,[Drawing.Rectangle]::new(((768-$dw)/2),(1024-16-$dh),$dw,$dh),[single]$bb[0],[single]$bb[1],[single]$sw,[single]$sh,$px)
    Save $b "characters/$id.png";$im.Dispose();$g.Dispose();$b.Dispose()
}
foreach($id in @('europe-harbor-background','departure-splash-background','frontier-background')) {
    $b=Canvas;$g=G $b;Pic $g (Join-Path $root "native/$id.png") 0 0 1920 1080
    Save $b "backgrounds/$id.png";$g.Dispose();$b.Dispose()
}
$goodsSource='C:\Users\ADMIN\.codex\visualizations\2026\10\24\01a16d97-2b22-7011-91cc-5a0ce79c9a63\resource-icons\256'
Get-ChildItem $goodsSource -Filter '*.png' | Copy-Item -Destination (Join-Path $root 'goods-256') -Force
$b=Canvas 1390 560;$g=G $b;$g.Clear([Drawing.Color]::Transparent);Frame $g 0 0 1390 560
Save $b 'panels/dialog-board-blank.png';$g.Dispose();$b.Dispose()
$b=Canvas 650 820;$g=G $b;$g.Clear([Drawing.Color]::Transparent);Frame $g 0 0 650 820
Save $b 'panels/menu-board-blank.png';$g.Dispose();$b.Dispose()
foreach($primary in @($false,$true)) {
    $b=Canvas 450 80;$g=G $b;$g.Clear([Drawing.Color]::Transparent);Button $g '' 3 2 442 72 $primary
    $state=if($primary){'primary'}else{'secondary'};Save $b "panels/button-$state.png";$g.Dispose();$b.Dispose()
}

# 01: Europe port. Interface chrome and literal original resource images form a separate layer.
$layer=Canvas;$g=G $layer;$g.Clear([Drawing.Color]::Transparent)
Fill $g ([Drawing.Color]::FromArgb(242,43,32,24)) 0 0 1920 104
Rule $g '#B28B4E' 16 14 1888 76 2
Text $g 'EUROPEAN HARBOR' 52 28 710 60 39 '#F8EACC' 'Georgia' $true
Text $g 'SPRING 1644     |     GOLD 1,000' 1030 38 710 43 26 '#EFDBAD' 'Segoe UI' $false 'Far'
Button $g 'Close' 1770 28 105 50
foreach($z in $spec.harbor.zones) {
    Fill $g ([Drawing.Color]::FromArgb(180,23,49,51)) $z.x 430 $z.w 432
    Rule $g '#B28B4E' $z.x 430 $z.w 432 2
    Fill $g ([Drawing.Color]::FromArgb(220,42,32,25)) $z.x 430 $z.w 72
    Text $g $z.title ($z.x+18) 451 ($z.w-36) 42 27 '#F4E2BA' 'Georgia' $false 'Center'
}
Text $g 'No arrivals reported' 64 635 440 45 25 '#F4E6C9' 'Segoe UI' $false 'Center'
Text $g 'No ships at sea' 534 635 440 45 25 '#F4E6C9' 'Segoe UI' $false 'Center'
$ship='D:\For studdies\bu_colonization_demo\Assets\Textures\AssignmentArtwork\NavalUnits\Caravel.png'
Fit $g $ship 1122 508 230 212
Text $g 'Caravel' 1090 705 290 40 24 '#F3E4BF' 'Georgia' $false 'Center'
Text $g 'CARGO HOLD' 1034 748 510 30 17 '#DFC69A' 'Segoe UI' $true
for($i=0;$i -lt 6;$i++) {
    $cx=1036+$i*82;Fill $g ([Drawing.Color]::FromArgb(214,36,33,27)) $cx 786 72 58
    Rule $g '#A68652' $cx 786 72 58 2
    if($i -eq 0) {Fit $g (Join-Path $root 'goods-256/15-tools.png') ($cx+7) 789 58 52}
}
Fill $g ([Drawing.Color]::FromArgb(225,43,32,24)) 1580 430 304 432
Rule $g '#B28B4E' 1580 430 304 432 2
Text $g 'PORT SERVICES' 1598 451 268 37 24 '#F4E2BA' 'Georgia' $false 'Center'
Button $g 'Recruit' 1603 518 258 76 $true
Button $g 'Purchase' 1603 616 258 76
Button $g 'Train' 1603 714 258 76
Fill $g ([Drawing.Color]::FromArgb(249,43,32,24)) 0 886 1920 194
Text $g 'EUROPEAN MARKET' 36 899 1300 30 17 '#DFC69A' 'Segoe UI' $true
for($i=0;$i -lt 16;$i++) {
    $item=$spec.goods[$i];$x=24+$i*117
    Fill $g (C '#E9D6AE') $x 938 112 122;Rule $g '#947245' $x 938 112 122 1
    Fit $g (Join-Path $root ('goods-256/'+$item.id+'.png')) ($x+16) 941 80 78
    Text $g $item.name ($x+3) 1023 106 30 14 '#382A20' 'Segoe UI' $true 'Center'
}
Save $layer 'overlays/01-europe-harbor-ui.png'
$b=Canvas;$bg=G $b;Pic $bg (Join-Path $root 'backgrounds/europe-harbor-background.png') 0 0 1920 1080
$bg.DrawImage($layer,[Drawing.Rectangle]::new(0,0,1920,1080),0,0,1920,1080,$px)
Save $b 'screens/01-europe-harbor.png';$g.Dispose();$layer.Dispose();$bg.Dispose();$b.Dispose()

# 02: Departure splash. Lettering stays native and can be omitted at runtime.
$layer=Canvas;$g=G $layer;$g.Clear([Drawing.Color]::Transparent)
Fill $g ([Drawing.Color]::FromArgb(174,26,34,31)) 1020 80 800 204
Text $g 'A NEW VOYAGE' 1055 109 730 70 51 '#F5E4B9' 'Georgia' $true
Text $g 'The expedition sets sail for distant shores.' 1058 202 720 51 26 '#F4EAD1' 'Segoe UI'
Fill $g ([Drawing.Color]::FromArgb(206,29,36,30)) 0 987 1920 93
Text $g 'CHARTERED HORIZONS' 60 1015 1100 45 27 '#F7E7C0' 'Georgia'
Text $g 'Continue' 1540 1016 320 42 27 '#F7E7C0' 'Segoe UI' $false 'Far'
Save $layer 'overlays/02-departure-splash-ui.png'
$b=Canvas;$bg=G $b;Pic $bg (Join-Path $root 'backgrounds/departure-splash-background.png') 0 0 1920 1080
$bg.DrawImage($layer,[Drawing.Rectangle]::new(0,0,1920,1080),0,0,1920,1080,$px)
Save $b 'screens/02-departure-splash.png';$g.Dispose();$layer.Dispose();$bg.Dispose();$b.Dispose()

# 03-09: Production-ready transparent art composites + populated presentation screens.
foreach($d in $spec.dialogs) {
    $layer=Canvas;$g=G $layer;$g.Clear([Drawing.Color]::Transparent)
    Frame $g 470 420 1390 560
    Pic $g (Join-Path $root ('characters/'+$d.character+'.png')) 38 48 720 960
    Save $layer ('combined-blank/'+$d.id+'.png')
    # Literal titles and sample copy are separate from the reusable character/blank board.
    Text $g $d.title 800 451 1010 52 36 '#F7E6C1' 'Georgia' $true
    Text $g $d.subtitle 802 500 995 25 17 '#DCC297' 'Segoe UI' $false
    Text $g $d.body 800 577 980 158 31 '#35291F' 'Georgia'
    Fill $g (C $d.accent) 800 756 5 40
    Text $g $d.note 820 762 970 41 22 '#6D5038' 'Segoe UI'
    Button $g $d.primary 800 851 450 80 $true
    Button $g $d.secondary 1280 851 450 80
    Save $layer ('overlays/'+$d.id+'-ui.png')
    $b=Canvas;$bg=G $b;Pic $bg (Join-Path $root ('backgrounds/'+$d.background+'.png')) 0 0 1920 1080
    Fill $bg ([Drawing.Color]::FromArgb(152,15,25,23)) 0 0 1920 1080
    Text $bg 'CHARTERED HORIZONS' 54 26 1250 40 24 '#E8D6AC' 'Georgia'
    Text $bg 'SPRING 1644' 1550 28 310 35 19 '#D8C29C' 'Segoe UI' $false 'Far'
    $bg.DrawImage($layer,[Drawing.Rectangle]::new(0,0,1920,1080),0,0,1920,1080,$px)
    Save $b ('screens/'+$d.id+'.png')
    $g.Dispose();$layer.Dispose();$bg.Dispose();$b.Dispose()
}

# An optional source-faithful royal variant uses the actual contemporary portrait, without redrawing it.
$b=Canvas;$g=G $b;Pic $g (Join-Path $root 'backgrounds/frontier-background.png') 0 0 1920 1080
Fill $g ([Drawing.Color]::FromArgb(152,15,25,23)) 0 0 1920 1080
Frame $g 470 420 1390 560
Fill $g (C '#2D2119') 80 100 646 840;Rule $g '#BC9654' 80 100 646 840 6
Pic $g (Join-Path $root 'sources/philip-iv-1644.jpg') 94 114 618 808
Text $g 'THE SPANISH CROWN' 800 451 1010 52 36 '#F7E6C1' 'Georgia' $true
Text $g 'PHILIP IV  /  SPAIN  /  1644' 802 500 995 25 17 '#DCC297' 'Segoe UI'
Text $g 'A dispatch from the Crown awaits your response. Review its terms before sending a reply.' 800 577 980 158 31 '#35291F' 'Georgia'
Text $g 'Contemporary portrait by Diego Velazquez, 1644.' 800 762 970 41 22 '#6D5038' 'Segoe UI'
Button $g 'Read Dispatch' 800 851 450 80 $true;Button $g 'Return' 1280 851 450 80
Save $b 'screens/05-royal-source-portrait-variant.png';$g.Dispose();$b.Dispose()

# 10: Main menu; title is custom typesetting over the shared departure painting.
$layer=Canvas;$g=G $layer;$g.Clear([Drawing.Color]::Transparent)
Frame $g 1180 135 650 820
Text $g 'CHARTERED HORIZONS' 1208 169 594 47 30 '#F4DFB4' 'Georgia' $true 'Center'
Text $g 'CHARTERED' 1210 279 590 70 55 '#463322' 'Georgia' $false 'Center'
Text $g 'HORIZONS' 1208 350 594 90 66 '#463322' 'Georgia' $true 'Center'
Text $g 'A COLONIAL STRATEGY GAME' 1220 453 570 32 19 '#73563D' 'Segoe UI' $false 'Center'
Button $g 'New Game' 1260 533 490 82 $true
Button $g 'Load Game' 1260 640 490 82
Button $g 'Options' 1260 747 490 82
Button $g 'Exit' 1260 854 490 62
Save $layer 'overlays/10-main-menu-ui.png'
$b=Canvas;$bg=G $b;Pic $bg (Join-Path $root 'backgrounds/departure-splash-background.png') 0 0 1920 1080
Fill $bg ([Drawing.Color]::FromArgb(30,25,23,16)) 0 0 1920 1080
$bg.DrawImage($layer,[Drawing.Rectangle]::new(0,0,1920,1080),0,0,1920,1080,$px)
Save $b 'screens/10-main-menu.png';$g.Dispose();$layer.Dispose();$bg.Dispose();$b.Dispose()

# Ten-screen review sheet, 2 columns x 5 rows.
$b=Canvas 1640 2540;$g=G $b;$g.Clear((C '#E8D9BC'))
Text $g 'CHARTERED HORIZONS' 40 24 1560 62 45 '#35291F' 'Georgia' $true
Text $g 'EUROPEAN HARBOR  /  DEPARTURE  /  SEVEN DIALOGS  /  MAIN MENU' 42 91 1555 38 21 '#70573D' 'Segoe UI'
$ids=@('01-europe-harbor','02-departure-splash')+@($spec.dialogs | ForEach-Object {$_.id})+@('10-main-menu')
$titles=@('01  EUROPEAN HARBOR','02  DEPARTURE SPLASH','03  SCOUT REPORT','04  NAVAL REPORT','05  THE SPANISH CROWN','06  COLONY NEWS','07  MILITARY COUNCIL','08  MISSION REPORT','09  TRADE REPORT','10  MAIN MENU')
for($i=0;$i -lt 10;$i++) {
    $x=40+($i%2)*800;$y=150+[Math]::Floor($i/2)*474
    Pic $g (Join-Path $root ('screens/'+$ids[$i]+'.png')) $x $y 760 428
    Text $g $titles[$i] $x ($y+435) 760 32 20 '#483625' 'Segoe UI' $true
}
Save $b 'dialog-ui-overview.png';$g.Dispose();$b.Dispose()
Write-Output 'Exported 10 primary screens, 7 dialogue art composites, 7 characters, 3 backgrounds, interface overlays, shared panels and original goods.'
