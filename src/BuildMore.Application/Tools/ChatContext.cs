using BuildMore.Domain.Chat;

namespace BuildMore.Application.Tools;

/// <summary>One answer in progress: its project, and what its tools did. One per request.</summary>
public class ChatContext
{
    public const int MaxToolCalls = 10;

    private readonly List<string> _tools = [];
    private readonly List<ChatLink> _links = [];
    private readonly List<DraftInProgress> _drafts = [];

    public Guid ProjectId { get; private set; }

    public IReadOnlyList<string> Tools => _tools;

    public IReadOnlyList<ChatLink> Links => _links;

    /// <summary>The conversation's drafts of expenses, also those already saved or discarded.</summary>
    public IReadOnlyList<DraftInProgress> Drafts => _drafts;

    public void Begin(Guid projectId, IEnumerable<DraftInProgress>? drafts = null)
    {
        ProjectId = projectId;
        _tools.Clear();
        _links.Clear();
        _drafts.Clear();
        _drafts.AddRange(drafts ?? []);
    }

    /// <summary>Counts a call; false once there were too many, so a confused model cannot go on calling tools for ever.</summary>
    public bool TryCall(string tool)
    {
        if (_tools.Count >= MaxToolCalls)
        {
            return false;
        }

        _tools.Add(tool);
        return true;
    }

    public DraftInProgress AddDraft(ExpenseDraftValues values)
    {
        var draft = new DraftInProgress
        {
            Number = _drafts.Select(d => d.Number).DefaultIfEmpty().Max() + 1,
            Values = values,
            State = ExpenseDraftState.Open,
            IsTouched = true,
        };
        _drafts.Add(draft);
        return draft;
    }

    public void Link(string page, string? query = null)
    {
        var link = new ChatLink { Page = page, Query = string.IsNullOrEmpty(query) ? null : query };
        if (!_links.Contains(link))
        {
            _links.Add(link);
        }
    }
}
