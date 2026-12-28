namespace BuildMore.Application.Contracts;

public record CategoryGuessResponse
{
    /// <summary>The category this name had last, or the one its words point to; "სხვა" when nothing matches.</summary>
    public required Guid CategoryId { get; init; }
}
