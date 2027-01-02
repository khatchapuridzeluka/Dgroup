using BuildMore.Domain.Chat;

namespace BuildMore.Application.Contracts;

public record ChatMessageResponse
{
    public required Guid Id { get; init; }
    public required ChatRole Role { get; init; }

    /// <summary>Plain text in a question, Markdown in an answer.</summary>
    public required string Text { get; init; }
    public string? By { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>The tools the answer used; empty for a question.</summary>
    public required IReadOnlyList<string> Tools { get; init; }

    /// <summary>The pages that show what the answer is based on.</summary>
    public required IReadOnlyList<ChatLink> Links { get; init; }

    /// <summary>The expenses written down that are shown under this answer; each only under the newest answer about it.</summary>
    public required IReadOnlyList<ExpenseDraftResponse> Drafts { get; init; }
}
