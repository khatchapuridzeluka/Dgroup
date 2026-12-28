namespace SilverMoon.Application.Models;

public record ExportedFile
{
    public required string Name { get; init; }
    public required byte[] Content { get; init; }
}
