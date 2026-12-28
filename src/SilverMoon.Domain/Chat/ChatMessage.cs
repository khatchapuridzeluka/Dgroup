namespace SilverMoon.Domain.Chat;

public class ChatMessage
{
    private ChatMessage()
    {
    }

    internal ChatMessage(
        Guid conversationId, int sequence, ChatRole role, string text, string? by, DateTimeOffset at, IReadOnlyList<string>? tools = null,
        IReadOnlyList<ChatLink>? links = null)
    {
        Id = Guid.CreateVersion7(at);
        ConversationId = conversationId;
        Sequence = sequence;
        Role = role;
        Text = text;
        By = by;
        CreatedAt = at.ToUniversalTime();
        Tools = tools ?? [];
        Links = links ?? [];
    }

    public Guid Id { get; private set; }

    public Guid ConversationId { get; private set; }

    /// <summary>Its place in the conversation, from 0.</summary>
    public int Sequence { get; private set; }

    public ChatRole Role { get; private set; }

    public string Text { get; private set; } = "";

    /// <summary>Who asked; null for an answer.</summary>
    public string? By { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>The tools the answer used, in the order they were called.</summary>
    public IReadOnlyList<string> Tools { get; private set; } = [];

    /// <summary>The pages that show what the answer is based on.</summary>
    public IReadOnlyList<ChatLink> Links { get; private set; } = [];
}
