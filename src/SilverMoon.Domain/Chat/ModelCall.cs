namespace SilverMoon.Domain.Chat;

/// <summary>One paid call of the language model, also when it failed: which model, how many tokens and how long.</summary>
public class ModelCall
{
    public const int MaxErrorLength = 1000;

    private ModelCall()
    {
    }

    private ModelCall(Guid conversationId, string model, DateTimeOffset at, TimeSpan duration)
    {
        Id = Guid.CreateVersion7(at);
        ConversationId = conversationId;
        Model = model;
        CreatedAt = at.ToUniversalTime();
        DurationMs = (long)duration.TotalMilliseconds;
    }

    public Guid Id { get; private set; }

    /// <summary>A conversation whose first question failed was never saved, so there may be none with this ID.</summary>
    public Guid ConversationId { get; private set; }

    /// <summary>The answer this call gave; null when it failed.</summary>
    public Guid? MessageId { get; private set; }

    public string Model { get; private set; } = "";

    /// <summary>Why it failed; null when it did not.</summary>
    public string? Error { get; private set; }

    public long InputTokens { get; private set; }

    public long OutputTokens { get; private set; }

    public long CacheReadTokens { get; private set; }

    public long CacheWriteTokens { get; private set; }

    public long DurationMs { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static ModelCall Answered(Guid conversationId, Guid messageId, string model, ModelTokens tokens, DateTimeOffset at, TimeSpan duration)
    {
        return new ModelCall(conversationId, model, at, duration)
        {
            MessageId = messageId,
            InputTokens = tokens.Input,
            OutputTokens = tokens.Output,
            CacheReadTokens = tokens.CacheRead,
            CacheWriteTokens = tokens.CacheWrite,
        };
    }

    public static ModelCall Failed(Guid conversationId, string model, string error, DateTimeOffset at, TimeSpan duration)
    {
        return new ModelCall(conversationId, model, at, duration)
        {
            Error = error.Length > MaxErrorLength ? error[..MaxErrorLength] : error,
        };
    }
}
