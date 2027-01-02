namespace BuildMore.Domain.Chat;

/// <summary>
/// An expense the assistant wrote down for somebody and that counts nowhere until that person agrees to it. The expense then
/// gets the draft's ID, so one draft can never become two expenses.
/// </summary>
public class ExpenseDraft
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    private ExpenseDraft()
    {
    }

    public ExpenseDraft(ChatConversation conversation, int number, ExpenseDraftValues values, DateTimeOffset at)
    {
        Id = Guid.CreateVersion7(at);
        ProjectId = conversation.ProjectId;
        ConversationId = conversation.Id;
        Number = number;
        Version = 1;
        Values = values;
        CreatedAt = at.ToUniversalTime();
        UpdatedAt = CreatedAt;
    }

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public Guid ConversationId { get; private set; }

    /// <summary>The newest answer it was shown under.</summary>
    public Guid MessageId { get; private set; }

    /// <summary>Its place among the conversation's drafts, from 1; the assistant names it by this.</summary>
    public int Number { get; private set; }

    /// <summary>Goes up with every change, so a button under an older version can be told apart.</summary>
    public int Version { get; private set; }

    public ExpenseDraftState State { get; private set; }

    public ExpenseDraftValues Values { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public ExpenseDraftState StateAt(DateTimeOffset now)
    {
        return State == ExpenseDraftState.Open && now - UpdatedAt > Lifetime ? ExpenseDraftState.Expired : State;
    }

    public void Change(ExpenseDraftValues values, DateTimeOffset at)
    {
        UpdatedAt = at.ToUniversalTime();
        if (values != Values)
        {
            Values = values;
            Version++;
        }
    }

    public void ShowUnder(ChatMessage message)
    {
        MessageId = message.Id;
    }

    public void MoveTo(ExpenseDraftState state, DateTimeOffset at)
    {
        State = state;
        UpdatedAt = at.ToUniversalTime();
    }
}
