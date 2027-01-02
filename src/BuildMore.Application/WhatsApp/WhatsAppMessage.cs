namespace BuildMore.Application.WhatsApp;

/// <summary>A message someone sent to the business number.</summary>
public record WhatsAppMessage
{
    /// <summary>Meta's ID of the message (wamid…), used to answer each message once.</summary>
    public required string Id { get; init; }

    /// <summary>The sender's number, digits only.</summary>
    public required string From { get; init; }

    /// <summary>text, audio, interactive (a pressed button), image and so on.</summary>
    public required string Type { get; init; }

    /// <summary>The text, for a text message.</summary>
    public string? Text { get; init; }

    /// <summary>Meta's ID of the recording, for a voice message.</summary>
    public string? AudioId { get; init; }

    /// <summary>The ID of the button that was pressed, for a reply to one.</summary>
    public string? ButtonId { get; init; }
}
