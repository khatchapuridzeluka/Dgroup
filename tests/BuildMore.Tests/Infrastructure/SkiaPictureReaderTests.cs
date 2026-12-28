using BuildMore.Infrastructure.Pictures;
using SkiaSharp;

namespace BuildMore.Tests.Infrastructure;

public class SkiaPictureReaderTests
{
    private readonly SkiaPictureReader _reader = new();

    [Fact]
    public void Read_KeepsTheOriginalByteForByte_AndShrinksThePreviewToItsLongerSide()
    {
        var png = Drawing(3200, 1800, SKEncodedImageFormat.Png);

        var picture = _reader.Read(png, 1600)!;
        using var preview = SKBitmap.Decode(picture.Preview);

        Assert.Same(png, picture.Original);
        Assert.Equal(("image/png", "image/webp"), (picture.OriginalType, picture.PreviewType));
        Assert.Equal((3200, 1800), (picture.Width, picture.Height));
        Assert.Equal((1600, 900), (preview.Width, preview.Height));
        Assert.True(picture.Preview.Length < png.Length);
    }

    [Fact]
    public void Read_KeepsASmallPictureAtItsSize_AndKnowsJpeg()
    {
        var jpeg = Drawing(800, 1200, SKEncodedImageFormat.Jpeg);

        var picture = _reader.Read(jpeg, 1600)!;
        using var preview = SKBitmap.Decode(picture.Preview);

        Assert.Equal("image/jpeg", picture.OriginalType);
        Assert.Equal((800, 1200), (preview.Width, preview.Height));
    }

    [Fact]
    public void Read_ReturnsNull_ForAFileThatIsNoPicture()
    {
        Assert.Null(_reader.Read("%PDF-1.7 not a picture"u8.ToArray(), 1600));
    }

    private static byte[] Drawing(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.White);
            using var line = new SKPaint { Color = SKColors.Black, StrokeWidth = 6, IsAntialias = true };
            canvas.DrawLine(0, 0, width, height, line);
            canvas.DrawRect(width / 4f, height / 4f, width / 2f, height / 2f, line);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        return data.ToArray();
    }
}
