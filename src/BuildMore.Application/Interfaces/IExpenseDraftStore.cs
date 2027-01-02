using BuildMore.Domain.Chat;

namespace BuildMore.Application.Interfaces;

public interface IExpenseDraftStore
{
    Task<ExpenseDraft?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The conversation's drafts in the order they were made, whatever became of them.</summary>
    Task<IReadOnlyList<ExpenseDraft>> GetOfConversationAsync(Guid conversationId, CancellationToken cancellationToken = default);

    void Add(ExpenseDraft draft);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
