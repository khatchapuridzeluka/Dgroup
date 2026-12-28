using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Chat;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeChatStore(FakeData data) : FakeStore(data), IChatStore
{
    public List<ChatConversation> Conversations { get; } = [];

    public List<ModelCall> Calls { get; } = [];

    public Task<ChatConversation?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Conversations.SingleOrDefault(c => c.Id == id));
    }

    public Task<ChatConversation?> FindOnWhatsAppAsync(
        Guid projectId, string number, DateTimeOffset activeSince, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Conversations
            .Where(c => c.ProjectId == projectId && c.WhatsAppNumber == number && c.LastActivityAt >= activeSince)
            .OrderByDescending(c => c.LastActivityAt)
            .ThenByDescending(c => c.CreatedAt)
            .ThenByDescending(c => Conversations.IndexOf(c))
            .FirstOrDefault());
    }

    public Task<int> CountCallsSinceAsync(DateTimeOffset since, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Calls.Count(c => c.CreatedAt >= since));
    }

    public void Add(ChatConversation conversation)
    {
        Conversations.Add(conversation);
    }

    public void Add(ModelCall call)
    {
        Calls.Add(call);
    }
}
