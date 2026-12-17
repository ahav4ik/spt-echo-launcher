param(
    [string]$InputGlyph = (Join-Path $PSScriptRoot 'assets/escape.png'),
    [string]$OutputIcon = (Join-Path $PSScriptRoot 'assets/icon.ico'),
    [string]$PreviewPath = (Join-Path $PSScriptRoot 'assets/app-icon.png')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$mint = [Drawing.Color]::FromArgb(255,126,241,168)
$sizes = 16,20,24,30,32,36,40,48,60,64,72,80,96,128,256
$input = [Drawing.Bitmap]::new((Resolve-Path -LiteralPath $InputGlyph).Path)
$glyph = $null
try {
    $xmin=$input.Width; $ymin=$input.Height; $xmax=-1; $ymax=-1
    for($y=0;$y -lt $input.Height;$y++){
        for($x=0;$x -lt $input.Width;$x++){
            $pixel=$input.GetPixel($x,$y)
            if($pixel.A * $pixel.G / 205 -lt 64){continue}
            $xmin=[Math]::Min($xmin,$x); $xmax=[Math]::Max($xmax,$x)
            $ymin=[Math]::Min($ymin,$y); $ymax=[Math]::Max($ymax,$y)
        }
    }
    $xmin=[Math]::Max(0,$xmin-1); $ymin=[Math]::Max(0,$ymin-1)
    $xmax=[Math]::Min($input.Width-1,$xmax+1); $ymax=[Math]::Min($input.Height-1,$ymax+1)
    $glyph=[Drawing.Bitmap]::new($xmax-$xmin+1,$ymax-$ymin+1)
    for($y=0;$y -lt $glyph.Height;$y++){
        for($x=0;$x -lt $glyph.Width;$x++){
            $pixel=$input.GetPixel($x+$xmin,$y+$ymin)
            # Tint the original light glyph and leave its dark matte transparent.
            $alpha=[int][Math]::Min(255,[Math]::Round($pixel.A*$pixel.G/205))
            $glyph.SetPixel($x,$y,[Drawing.Color]::FromArgb($alpha,$mint))
        }
    }

    $images=[Collections.Generic.List[byte[]]]::new()
    foreach($size in $sizes){
        $sample=$size*4
        $canvas=[Drawing.Bitmap]::new($sample,$sample,[Drawing.Imaging.PixelFormat]::Format32bppPArgb)
        $graphics=[Drawing.Graphics]::FromImage($canvas)
        try {
            $graphics.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
            $graphics.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $scale=[Math]::Min($sample*.79/$glyph.Width,$sample*.79/$glyph.Height)
            $width=[single]($glyph.Width*$scale)
            $height=[single]($glyph.Height*$scale)
            # Center the visible strokes rather than the original shadow pixels.
            $box=[Drawing.RectangleF]::new(($sample-$width)*.5+$sample*.009,
                ($sample-$height)*.5+$sample*.019,$width,$height)
            # A small halo sits behind the original alpha silhouette. Only the
            # halo is feathered, so the figure and door remain legible at 16 px.
            $halo=[Drawing.Imaging.ImageAttributes]::new()
            try{
                foreach($ring in 3,2,1){
                    $matrix=[Drawing.Imaging.ColorMatrix]::new()
                    $matrix.Matrix33=[single]$(if($ring -eq 3){.010}elseif($ring -eq 2){.018}else{.032})
                    $halo.SetColorMatrix($matrix)
                    $distance=$sample*.012*$ring
                    for($angle=0;$angle -lt 8;$angle++){
                        $x=$box.X+$distance*[Math]::Cos($angle*[Math]::PI/4)
                        $y=$box.Y+$distance*[Math]::Sin($angle*[Math]::PI/4)
                        $at=[Drawing.Rectangle]::Round([Drawing.RectangleF]::new($x,$y,$width,$height))
                        $graphics.DrawImage($glyph,$at,0,0,$glyph.Width,$glyph.Height,[Drawing.GraphicsUnit]::Pixel,$halo)
                    }
                }
            }finally{$halo.Dispose()}
            $coreLayer=[Drawing.Bitmap]::new($sample,$sample,[Drawing.Imaging.PixelFormat]::Format32bppPArgb)
            $coreGraphics=[Drawing.Graphics]::FromImage($coreLayer)
            $core=[Drawing.Imaging.ImageAttributes]::new()
            try{
                $coreGraphics.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $coreGraphics.DrawImage($glyph,$box)
                $alphaCurve=[Drawing.Imaging.ColorMatrix]::new()
                $alphaCurve.Matrix33=[single]$(if($size -ge 40){2.4}else{1.35})
                $alphaCurve.Matrix43=(1-$alphaCurve.Matrix33)/2
                $core.SetColorMatrix($alphaCurve)
                $stamp=[Drawing.Rectangle]::new(0,0,$sample,$sample)
                $graphics.DrawImage($coreLayer,$stamp,0,0,$sample,$sample,[Drawing.GraphicsUnit]::Pixel,$core)
            }finally{$core.Dispose();$coreGraphics.Dispose();$coreLayer.Dispose()}

            $frame=[Drawing.Bitmap]::new($size,$size,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
            $down=[Drawing.Graphics]::FromImage($frame)
            $buffer=[IO.MemoryStream]::new()
            try {
                $down.CompositingMode=[Drawing.Drawing2D.CompositingMode]::SourceCopy
                $down.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $down.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::Half
                $down.DrawImage($canvas,0,0,$size,$size)
                $frame.Save($buffer,[Drawing.Imaging.ImageFormat]::Png)
                $images.Add($buffer.ToArray())
                if($size -eq 256 -and $PreviewPath){[IO.File]::WriteAllBytes($PreviewPath,$images[-1])}
            }
            finally{$buffer.Dispose();$down.Dispose();$frame.Dispose()}
        }
        finally{$graphics.Dispose();$canvas.Dispose()}
    }

    $stream=[IO.File]::Create($OutputIcon)
    $writer=[IO.BinaryWriter]::new($stream)
    try {
        $writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$sizes.Count)
        $offset=6+16*$sizes.Count
        for($i=0;$i -lt $sizes.Count;$i++){
            $dim=[byte]($sizes[$i]%256)
            $writer.Write($dim);$writer.Write($dim);$writer.Write([uint16]0)
            $writer.Write([uint16]1);$writer.Write([uint16]32)
            $writer.Write([uint32]$images[$i].Length);$writer.Write([uint32]$offset)
            $offset+=$images[$i].Length
        }
        foreach($image in $images){$writer.Write($image)}
    }
    finally{$writer.Dispose()}
}
finally{if($glyph){$glyph.Dispose()};$input.Dispose()}

