using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Chat;
using Microsoft.EntityFrameworkCore;

namespace SilverMoon.Infrastructure.Persistence;

public class ChatStore(AppDbContext db) : IChatStore
{
    public Task<ChatConversation?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.ChatConversations.Include(c => c.Messages.OrderBy(m => m.Sequence)).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public Task<ChatConversation?> FindOnWhatsAppAsync(
        Guid projectId, string number, DateTimeOffset activeSince, CancellationToken cancellationToken = default)
    {
        var since = activeSince.ToUniversalTime();
        return db.ChatConversations
            .Include(c => c.Messages.OrderBy(m => m.Sequence))
            .Where(c => c.ProjectId == projectId && c.WhatsAppNumber == number && c.LastActivityAt >= since)
            .OrderByDescending(c => c.LastActivityAt)
            .ThenByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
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
