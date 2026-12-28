namespace BuildMore.Application.Models;

/// <summary>A plan picture as it is sent to the browser.</summary>
public record PlanFile
{
    public required byte[] Content { get; init; }
    public required string ContentType { get; init; }
}
