namespace BuildMore.Application.Models;

/// <summary>An uploaded picture after it was read: the file as it came, and a smaller copy of it.</summary>
public record PlanPicture
{
    public required byte[] Original { get; init; }
    public required string OriginalType { get; init; }
    public required byte[] Preview { get; init; }
    public required string PreviewType { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
}
