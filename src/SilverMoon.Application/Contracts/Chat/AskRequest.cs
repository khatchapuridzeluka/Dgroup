namespace SilverMoon.Application.Contracts;

public record AskRequest
{
    public required string Text { get; init; }

    /// <summary>The conversation to go on with; null starts a new one.</summary>
    public Guid? ConversationId { get; init; }
}
