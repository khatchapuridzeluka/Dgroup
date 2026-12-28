using SilverMoon.Domain.Chat;

namespace SilverMoon.Application.Models;

public record ModelReply
{
    public required string Text { get; init; }
    public required ModelTokens Tokens { get; init; }
}
