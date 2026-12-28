using BuildMore.Application.Interfaces;
using BuildMore.Application.Models;
using SkiaSharp;

namespace BuildMore.Infrastructure.Pictures;

/// <summary>
/// Keeps the uploaded file as it is, so nothing of its quality is lost, and makes a WebP copy no larger than the preview
/// size on its longer side for showing on a page. Line drawings stay sharp with cubic resampling.
/// </summary>
public class SkiaPictureReader : IPictureReader
{
    private const int PreviewQuality = 90;

    private static readonly Dictionary<SKEncodedImageFormat, string> Types = new()
    {
        [SKEncodedImageFormat.Png] = "image/png",
        [SKEncodedImageFormat.Jpeg] = "image/jpeg",
        [SKEncodedImageFormat.Webp] = "image/webp",
    };

    public PlanPicture? Read(byte[] file, int previewSize)
    {
        using var data = SKData.CreateCopy(file);
        using var codec = SKCodec.Create(data);
        if (codec is null || !Types.TryGetValue(codec.EncodedFormat, out var originalType))
        {
            return null;
        }

        using var bitmap = SKBitmap.Decode(codec);
        if (bitmap is null)
        {
            return null;
        }

        var scale = Math.Min(1.0, (double)previewSize / Math.Max(bitmap.Width, bitmap.Height));
        var size = new SKImageInfo(Math.Max(1, (int)Math.Round(bitmap.Width * scale)), Math.Max(1, (int)Math.Round(bitmap.Height * scale)));
        using var small = scale < 1 ? bitmap.Resize(size, new SKSamplingOptions(SKCubicResampler.Mitchell)) : bitmap.Copy();
        using var image = SKImage.FromBitmap(small);
        using var preview = image.Encode(SKEncodedImageFormat.Webp, PreviewQuality);
        return new PlanPicture
        {
            Original = file,
            OriginalType = originalType,
            Preview = preview.ToArray(),
            PreviewType = "image/webp",
            Width = bitmap.Width,
            Height = bitmap.Height,
        };
    }
}
