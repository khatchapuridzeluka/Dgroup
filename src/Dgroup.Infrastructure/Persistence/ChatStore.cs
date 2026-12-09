using Dgroup.Application.Interfaces;
using Dgroup.Domain.Chat;
using Microsoft.EntityFrameworkCore;

namespace Dgroup.Infrastructure.Persistence;

public class ChatStore(AppDbContext db) : IChatStore
{
    public Task<ChatConversation?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.ChatConversations.Include(c => c.Messages.OrderBy(m => m.Sequence)).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public Task<int> CountCallsSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default)
    {
        var from = since.ToUniversalTime();
        return db.ModelCalls.CountAsync(c => c.CreatedAt >= from, cancellationToken);
    }

    public void Add(ChatConversation conversation)
    {
        db.ChatConversations.Add(conversation);
    }

    public void Add(ModelCall call)
    {
        db.ModelCalls.Add(call);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}
