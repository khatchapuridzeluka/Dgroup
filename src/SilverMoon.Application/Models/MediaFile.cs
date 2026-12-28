namespace SilverMoon.Application.Models;

public record MediaFile
{
    public required byte[] Content { get; init; }

    /// <summary>The file's type as WhatsApp gives it, e.g. audio/ogg; codecs=opus.</summary>
    public required string MimeType { get; init; }
}
