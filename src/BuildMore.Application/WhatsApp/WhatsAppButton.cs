namespace BuildMore.Application.WhatsApp;

/// <summary>A reply button under a message. WhatsApp takes at most three, each with at most 20 characters.</summary>
public record WhatsAppButton
{
    /// <summary>Comes back when it is pressed.</summary>
    public required string Id { get; init; }

    public required string Title { get; init; }
}
