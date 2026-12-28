using BuildMore.Domain.Chat;

namespace BuildMore.Application.Models;

/// <summary>One message as the language model gets it.</summary>
public record ModelMessage
{
    public required ChatRole Role { get; init; }
    public required string Text { get; init; }
}
