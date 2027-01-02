using BuildMore.Domain.Chat;

namespace BuildMore.Application.Tools;

/// <summary>A draft as the tools see it during one answer. It is stored only with the finished answer, so a failed call changes nothing.</summary>
public class DraftInProgress
{
    /// <summary>The stored draft; null for one made in this answer.</summary>
    public ExpenseDraft? Stored { get; init; }

    public required int Number { get; init; }

    public required ExpenseDraftValues Values { get; set; }

    public required ExpenseDraftState State { get; set; }

    /// <summary>Whether this answer made, changed or repeated it, so it is shown under the answer.</summary>
    public bool IsTouched { get; set; }
}
