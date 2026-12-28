namespace SilverMoon.Domain.Chat;

/// <summary>One conversation with the assistant about a project. All of it is kept, also what is no longer sent to the model.</summary>
public class ChatConversation
{
    private readonly List<ChatMessage> _messages = [];

    private ChatConversation()
    {
    }

    public ChatConversation(Guid projectId, DateTimeOffset at, string? whatsAppNumber = null)
    {
        Id = Guid.CreateVersion7(at);
        ProjectId = projectId;
        WhatsAppNumber = whatsAppNumber;
        CreatedAt = at.ToUniversalTime();
        LastActivityAt = CreatedAt;
    }

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset LastActivityAt { get; private set; }

    /// <summary>The WhatsApp number the conversation is with, digits only; null for the chat in the app.</summary>
    public string? WhatsAppNumber { get; private set; }

    public IReadOnlyList<ChatMessage> Messages => _messages;

    /// <summary>A question is only added together with its answer, so the two always take turns.</summary>
    public IReadOnlyList<ChatMessage> AddExchange(
        string question, string by, DateTimeOffset askedAt, string answer, DateTimeOffset answeredAt, IReadOnlyList<string>? tools = null,
        IReadOnlyList<ChatLink>? links = null)
    {
        var asked = new ChatMessage(Id, _messages.Count, ChatRole.User, question, by, askedAt);
        var answered = new ChatMessage(Id, _messages.Count + 1, ChatRole.Assistant, answer, by: null, answeredAt, tools, links);
        _messages.AddRange([asked, answered]);
        LastActivityAt = answered.CreatedAt;
        return [asked, answered];
    }
}
