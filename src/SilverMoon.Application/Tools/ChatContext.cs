using SilverMoon.Domain.Chat;

namespace SilverMoon.Application.Tools;

/// <summary>One answer in progress: its project, and what its tools did. One per request.</summary>
public class ChatContext
{
    public const int MaxToolCalls = 10;

    private readonly List<string> _tools = [];
    private readonly List<ChatLink> _links = [];

    public Guid ProjectId { get; private set; }

    public IReadOnlyList<string> Tools => _tools;

    public IReadOnlyList<ChatLink> Links => _links;

    public void Begin(Guid projectId)
    {
        ProjectId = projectId;
        _tools.Clear();
        _links.Clear();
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

    public void Link(string page, string? query = null)
    {
        var link = new ChatLink { Page = page, Query = string.IsNullOrEmpty(query) ? null : query };
        if (!_links.Contains(link))
        {
            _links.Add(link);
        }
    }
}
