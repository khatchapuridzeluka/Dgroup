using BuildMore.Application.Interfaces;
using BuildMore.Domain.Chat;
using Microsoft.EntityFrameworkCore;

namespace BuildMore.Infrastructure.Persistence;

public class ExpenseDraftStore(AppDbContext db) : IExpenseDraftStore
{
    public Task<ExpenseDraft?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.ExpenseDrafts.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<ExpenseDraft>> GetOfConversationAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        return await db.ExpenseDrafts.Where(d => d.ConversationId == conversationId).OrderBy(d => d.Number).ToListAsync(cancellationToken);
    }

    public void Add(ExpenseDraft draft)
    {
        db.ExpenseDrafts.Add(draft);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}
