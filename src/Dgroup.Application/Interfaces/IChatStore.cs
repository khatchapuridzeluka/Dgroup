using Dgroup.Domain.Chat;

namespace Dgroup.Application.Interfaces;

public interface IChatStore
{
    /// <summary>The conversation with its messages in order.</summary>
    Task<ChatConversation?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    Task<int> CountCallsSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default);

    void Add(ChatConversation conversation);

    void Add(ModelCall call);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
