$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
public static class ProductionArtwork {
 public static void Export(string source,string output,int size) {
  using(var src=Image.FromFile(source)) using(var dst=new Bitmap(size,size,PixelFormat.Format32bppArgb)) using(var g=Graphics.FromImage(dst)) {
   g.Clear(Color.Transparent);g.CompositingQuality=CompositingQuality.HighQuality;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   float s=Math.Min((float)size/src.Width,(float)size/src.Height);float w=src.Width*s,h=src.Height*s;
   g.DrawImage(src,(size-w)/2,(size-h)/2,w,h);dst.Save(output,ImageFormat.Png);
  }
 }
 public static void Terrain(string source,string maskPath,string output) {
  using(var src=Image.FromFile(source)) using(var mask=new Bitmap(maskPath)) using(var texture=new Bitmap(256,256,PixelFormat.Format32bppArgb)) {
   using(var g=Graphics.FromImage(texture)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(src,0,0,256,256);}
   for(int y=0;y<256;y++)for(int x=0;x<256;x++){Color c=texture.GetPixel(x,y);int a=mask.GetPixel(x,y+128).A;texture.SetPixel(x,y,Color.FromArgb(a,c.R,c.G,c.B));}
   using(var dst=new Bitmap(256,256,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(dst)){
    g.Clear(Color.Transparent);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(texture,10,10,236,236);dst.Save(output,ImageFormat.Png);
   }
  }
 }
 public static int[] Check(string file) {
  using(var b=new Bitmap(file)) {int minX=b.Width,minY=b.Height,maxX=-1,maxY=-1,transparent=0,opaque=0;
   for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++){int a=b.GetPixel(x,y).A;if(a<=8)transparent++;if(a>=240)opaque++;if(a>16){minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);}}
   return new int[]{b.Width,b.Height,transparent,opaque,minX,minY,maxX,maxY,b.GetPixel(0,0).A,b.GetPixel(b.Width-1,0).A,b.GetPixel(0,b.Height-1).A,b.GetPixel(b.Width-1,b.Height-1).A};
  }
 }
}
'@ -ReferencedAssemblies 'System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core','System.Runtime'
$productionRoot=$PSScriptRoot
$projectRoot='D:\For studdies\bu_colonization_demo'
$previousGoods='C:\Users\ADMIN\.codex\visualizations\2026\10\24\01a16d97-2b22-7011-91cc-5a0ce79c9a63\resource-icons\256'
$productionData=Get-Content -LiteralPath (Join-Path $productionRoot 'production-data.json') -Raw | ConvertFrom-Json
$generated=Get-Content -LiteralPath (Join-Path $productionRoot 'generated-sources.json') -Raw | ConvertFrom-Json
$sourceRecords=[System.Collections.Generic.List[object]]::new()
$goods=[ordered]@{'food'='01-corn';'sugar'='02-sugar';'tobacco'='03-tobacco';'cotton'='04-cotton';'furs'='05-furs';'lumber'='06-lumber';'iron-ore'='07-iron-ore';'rum'='10-rum';'cigar'='11-cigar';'clothes'='12-cloth';'coat'='13-coat';'tools'='15-tools';'musket'='16-musket'}
foreach($id in $goods.Keys){
 $source=Join-Path $previousGoods ($goods[$id]+'.png');$output=Join-Path $productionRoot ('goods-256\'+$id+'.png')
 Copy-Item -LiteralPath $source -Destination $output
 $sourceRecords.Add([pscustomobject]@{kind='goods';id=$id;source=$source;file=('goods-256/'+$id+'.png');operation='Byte-identical reuse of previous 256px resource icon'})
}
$units=[ordered]@{'farmer'='Farmer';'fisherman'='Fisherman';'cotton-planter'='CottonPlanter';'fur-trapper'='FurTrapper';'ore-miner'='OreMiner';'lumberjack'='Lumberjack';'weaver'='CottonWeaver';'fur-trader'='FurTrader';'blacksmith'='Blacksmith';'gunsmith'='Gunsmith';'carpenter'='Carpenter'}
foreach($id in $units.Keys){
 $source=Join-Path $projectRoot ('Assets\Textures\AssignmentArtwork\LandUnits\'+$units[$id]+'.png');$output=Join-Path $productionRoot ('units-256\'+$id+'.png')
 Copy-Item -LiteralPath $source -Destination $output
 $sourceRecords.Add([pscustomobject]@{kind='units';id=$id;source=$source;file=('units-256/'+$id+'.png');operation='Byte-identical reuse of original AssignmentArtwork unit'})
}
foreach($item in $generated){
 $source=$item.source;$output=Join-Path $productionRoot ($item.type+'-256\'+$item.id+'.png')
 Copy-Item -LiteralPath $source -Destination (Join-Path $productionRoot ('generated-originals\'+$item.id+'.png'))
 [ProductionArtwork]::Export($source,$output,256)
 $sourceRecords.Add([pscustomobject]@{kind=$item.type;id=$item.id;source=$source;file=($item.type+'-256/'+$item.id+'.png');operation='Built-in Image Gen with original assignment art references; mechanical 256px PNG export'})
}
$terrain=[ordered]@{
 'prairie'='terrain_database_topdown_v3-slide7-image11.png'
 'ocean-with-fish'='terrain_database_topdown_v3-slide3-image5.png'
 'swamp'='terrain_database_topdown_v3-slide17-image26.png'
 'plain'='terrain_database_topdown_v3-slide11-image17.png'
 'savanna'='terrain_database_topdown_v3-slide9-image14.png'
 'boreal-forest'='forest_terrain_database-slide9-image14.png'
 'mountains'='terrain_database_topdown_v3-slide23-image35.png'
 'conifer-forest'='forest_terrain_database-slide1-image2.png'
}
foreach($id in $terrain.Keys){
 $source=Join-Path $productionRoot ('reference-sources\'+$terrain[$id]);$output=Join-Path $productionRoot ('terrain-256\'+$id+'.png')
 [ProductionArtwork]::Terrain($source,(Join-Path $projectRoot 'Assets\Textures\HexDark.png'),$output)
 $sourceRecords.Add([pscustomobject]@{kind='terrain';id=$id;source=('Original assignment PPTX embedded image: '+$terrain[$id]);file=('terrain-256/'+$id+'.png');operation='Original texture reused with existing HexDark alpha footprint, cropped from the original 256x384 grid canvas and exported with clear margins; no generated terrain replacement'})
}
$ink=[System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#332B22'))
$formulaInk=[System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#63703D'))
$titleFont=[System.Drawing.Font]::new('Georgia',25,[System.Drawing.FontStyle]::Bold,[System.Drawing.GraphicsUnit]::Pixel)
$labelFont=[System.Drawing.Font]::new('Segoe UI',22,[System.Drawing.FontStyle]::Bold,[System.Drawing.GraphicsUnit]::Pixel)
$formulaFont=[System.Drawing.Font]::new('Segoe UI',25,[System.Drawing.FontStyle]::Bold,[System.Drawing.GraphicsUnit]::Pixel)
$center=[System.Drawing.StringFormat]::new();$center.Alignment=[System.Drawing.StringAlignment]::Center
$arrow=[System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#816542'),3.5)
$arrow.CustomEndCap=[System.Drawing.Drawing2D.AdjustableArrowCap]::new(5,6)
$chainRecords=[System.Collections.Generic.List[object]]::new()
foreach($chain in $productionData.chains){
 if($chain.base*$chain.bonus -ne $chain.output){throw "Incorrect specialist yield: $($chain.id)"}
 $count=$chain.nodes.Count;$width=64+$count*256+($count-1)*56;$height=416
 $canvas=[System.Drawing.Bitmap]::new($width,$height,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
 $g=[System.Drawing.Graphics]::FromImage($canvas);$g.Clear([System.Drawing.Color]::Transparent)
 $g.SmoothingMode=[System.Drawing.Drawing2D.SmoothingMode]::AntiAlias;$g.TextRenderingHint=[System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
 $g.DrawString($chain.title,$titleFont,$ink,32,10)
 for($i=0;$i -lt $count;$i++){
  $node=$chain.nodes[$i];$x=32+$i*312;$file=Join-Path $productionRoot ($node.kind+'-256\'+$node.id+'.png')
  if(-not(Test-Path -LiteralPath $file)){throw "Missing chain asset: $file"}
  $img=[System.Drawing.Image]::FromFile($file);$g.DrawImage($img,[System.Drawing.Rectangle]::new($x,64,256,256),0,0,$img.Width,$img.Height,[System.Drawing.GraphicsUnit]::Pixel);$img.Dispose()
  $textRect=[System.Drawing.RectangleF]::new($x,330,256,34)
  if($g.MeasureString($node.label,$labelFont).Width -gt 256){throw "Label overflow: $($node.label)"}
  $g.DrawString($node.label,$labelFont,$ink,$textRect,$center)
  if($node.formula){$formulaRect=[System.Drawing.RectangleF]::new($x,368,256,34);$g.DrawString($node.formula,$formulaFont,$formulaInk,$formulaRect,$center)}
  if($i -lt $count-1){$g.DrawLine($arrow,($x+264),192,($x+300),192)}
 }
 $chainPath=Join-Path $productionRoot ('chains\'+$chain.id+'.png');$canvas.Save($chainPath,[System.Drawing.Imaging.ImageFormat]::Png)
 $chainRecords.Add([pscustomobject]@{id=$chain.id;file=('chains/'+$chain.id+'.png');width=$width;height=$height;nodes=$count;source=$chain.source;raw_output=$chain.output;processing_quantities='Not specified by assignment; no numeric conversion rates invented'})
 $g.Dispose();$canvas.Dispose()
}
$overview=[System.Drawing.Bitmap]::new(2240,3520)
$og=[System.Drawing.Graphics]::FromImage($overview);$og.Clear([System.Drawing.ColorTranslator]::FromHtml('#F3EFE5'))
$og.TextRenderingHint=[System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$overviewFont=[System.Drawing.Font]::new('Georgia',38,[System.Drawing.FontStyle]::Bold,[System.Drawing.GraphicsUnit]::Pixel)
$overviewSubFont=[System.Drawing.Font]::new('Segoe UI',22,[System.Drawing.FontStyle]::Regular,[System.Drawing.GraphicsUnit]::Pixel)
$og.DrawString('PRODUCTION CHAINS',$overviewFont,$ink,36,20)
$og.DrawString('Specialists double the terrain yield. Processing follows the assignment recipe.',$overviewSubFont,$ink,38,70)
for($i=0;$i -lt $chainRecords.Count;$i++){
 $img=[System.Drawing.Image]::FromFile((Join-Path $productionRoot $chainRecords[$i].file));$og.DrawImage($img,[System.Drawing.Rectangle]::new(0,(112+$i*424),$img.Width,$img.Height),0,0,$img.Width,$img.Height,[System.Drawing.GraphicsUnit]::Pixel);$img.Dispose()
}
$overview.Save((Join-Path $productionRoot 'production-chains-overview.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$og.Dispose();$overview.Dispose();$overviewFont.Dispose();$overviewSubFont.Dispose()
$goodsOrder=@('food','fish','sugar','rum','tobacco','cigar','cotton','clothes','furs','coat','iron-ore','tools','musket','lumber','hammer')
$goodsNames=@('Food (Corn)','Food (Fish)','Sugar','Rum','Tobacco','Cigar','Cotton','Clothes','Furs','Coats','Iron Ore','Tools','Musket','Lumber','Hammer')
$preview=[System.Drawing.Bitmap]::new(1440,960);$pg=[System.Drawing.Graphics]::FromImage($preview);$pg.Clear([System.Drawing.ColorTranslator]::FromHtml('#29363A'))
$pg.TextRenderingHint=[System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$lightInk=[System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#F0E8DA'))
for($i=0;$i -lt 15;$i++){
 $x=($i%5)*288+16;$y=[int][Math]::Floor($i/5)*320
 $img=[System.Drawing.Image]::FromFile((Join-Path $productionRoot ('goods-256\'+$goodsOrder[$i]+'.png')));$pg.DrawImage($img,[System.Drawing.Rectangle]::new($x,($y+8),256,256),0,0,$img.Width,$img.Height,[System.Drawing.GraphicsUnit]::Pixel);$img.Dispose()
 $labelRect=[System.Drawing.RectangleF]::new(($x-16),($y+276),288,38);$pg.DrawString($goodsNames[$i],$labelFont,$lightInk,$labelRect,$center)
}
$preview.Save((Join-Path $productionRoot 'goods-preview.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$pg.Dispose();$preview.Dispose();$lightInk.Dispose()
$checks=[System.Collections.Generic.List[object]]::new()
foreach($folder in @('goods-256','units-256','terrain-256')){
 foreach($file in (Get-ChildItem -LiteralPath (Join-Path $productionRoot $folder) -Filter '*.png')){
  $check=[ProductionArtwork]::Check($file.FullName)
  if($check[0] -ne 256 -or $check[1] -ne 256 -or $check[2] -eq 0 -or $check[3] -eq 0){throw "Invalid transparent icon: $($file.FullName)"}
  $checks.Add([pscustomobject]@{file=($folder+'/'+$file.Name);width=$check[0];height=$check[1];transparent_pixels=$check[2];opaque_pixels=$check[3];subject_bounds=@($check[4],$check[5],$check[6],$check[7]);corner_alpha=@($check[8],$check[9],$check[10],$check[11]);sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()})
 }
}
if(@($checks | Where-Object {$_.file -like 'goods-256/*'}).Count -ne 15){throw 'Expected exactly 15 goods icons'}
if(@($checks | Where-Object {$_.file -like 'units-256/*'}).Count -ne 15){throw 'Expected exactly 15 unit sprites'}
if(@($checks | Where-Object {$_.file -like 'terrain-256/*'}).Count -ne 8){throw 'Expected exactly 8 terrain icons'}
$manifest=[ordered]@{generated_with='Built-in Image Gen for two new goods and four matching profession variants; existing artwork reused for remaining assets';icons=$checks;sources=$sourceRecords;chains=$chainRecords}
$manifest | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $productionRoot 'asset-manifest.json') -Encoding utf8
$ink.Dispose();$formulaInk.Dispose();$titleFont.Dispose();$labelFont.Dispose();$formulaFont.Dispose();$center.Dispose();$arrow.Dispose()
[pscustomobject]@{Goods=15;Units=15;Terrains=8;Chains=$chainRecords.Count;IconsVerified=$checks.Count;Overview=(Join-Path $productionRoot 'production-chains-overview.png')} | ConvertTo-Json
