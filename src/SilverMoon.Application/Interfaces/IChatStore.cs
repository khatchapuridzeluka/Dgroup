using SilverMoon.Domain.Chat;

namespace SilverMoon.Application.Interfaces;

public interface IChatStore
{
    /// <summary>The conversation with its messages in order.</summary>
    Task<ChatConversation?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The newest conversation with this WhatsApp number that was active since the given time.</summary>
    Task<ChatConversation?> FindOnWhatsAppAsync(Guid projectId, string number, DateTimeOffset activeSince, CancellationToken cancellationToken = default);

    Task<int> CountCallsSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default);

    void Add(ChatConversation conversation);

    void Add(ModelCall call);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
