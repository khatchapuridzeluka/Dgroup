using BuildMore.Application.Interfaces;
using BuildMore.Application.Models;

namespace BuildMore.Tests.Application.Fakes;

/// <summary>Takes a file that starts with "PNG" for a picture; its preview is the file reversed.</summary>
public class FakePictureReader : IPictureReader
{
    public int? AskedSize { get; private set; }

    public PlanPicture? Read(byte[] file, int previewSize)
    {
        AskedSize = previewSize;
        if (file.Length < 3 || file[0] != 'P' || file[1] != 'N' || file[2] != 'G')
        {
            return null;
        }

        return new PlanPicture
        {
            Original = file,
            OriginalType = "image/png",
            Preview = file.Reverse().ToArray(),
            PreviewType = "image/webp",
            Width = 3000,
            Height = 2000,
        };
    }
}
