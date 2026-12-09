using Dgroup.Application.Interfaces;
using Dgroup.Domain.Chat;

namespace Dgroup.Tests.Application.Fakes;

public class FakeChatStore(FakeData data) : FakeStore(data), IChatStore
{
    public List<ChatConversation> Conversations { get; } = [];

    public List<ModelCall> Calls { get; } = [];

    public Task<ChatConversation?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Conversations.SingleOrDefault(c => c.Id == id));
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
