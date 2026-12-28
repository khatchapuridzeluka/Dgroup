namespace SilverMoon.Application.Contracts;

public record ChatResponse
{
    public required Guid Id { get; init; }

    /// <summary>The whole conversation, oldest first.</summary>
    public required IReadOnlyList<ChatMessageResponse> Messages { get; init; }
}
