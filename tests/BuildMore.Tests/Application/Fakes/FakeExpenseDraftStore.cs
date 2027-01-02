using BuildMore.Application.Interfaces;
using BuildMore.Domain.Chat;

namespace BuildMore.Tests.Application.Fakes;

public class FakeExpenseDraftStore(FakeData data) : FakeStore(data), IExpenseDraftStore
{
    public List<ExpenseDraft> Drafts { get; } = [];

    public Task<ExpenseDraft?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Drafts.SingleOrDefault(d => d.Id == id));
    }

    public Task<IReadOnlyList<ExpenseDraft>> GetOfConversationAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ExpenseDraft>>(
            Drafts.Where(d => d.ConversationId == conversationId).OrderBy(d => d.Number).ToList());
    }

    public void Add(ExpenseDraft draft)
    {
        Drafts.Add(draft);
    }
}
