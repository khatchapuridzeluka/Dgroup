namespace BuildMore.Application.Contracts;

public record ExpenseDraftRequest
{
    /// <summary>The version that was on the screen.</summary>
    public required int Version { get; init; }
}
