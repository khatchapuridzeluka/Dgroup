using Dgroup.Domain.Chat;

namespace Dgroup.Application.Models;

public record ModelReply
{
    public required string Text { get; init; }
    public required ModelTokens Tokens { get; init; }
}
