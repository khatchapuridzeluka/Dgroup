using SilverMoon.Application.Models;
using SilverMoon.Domain.Activity;

namespace SilverMoon.Application.Interfaces;

public interface IActivityStore
{
    /// <summary>One page of the project's history, newest first.</summary>
    Task<ActivityPage> GetPageAsync(
        Guid projectId, RecordType? recordType, ActivityAction? action, int page, int pageSize, CancellationToken cancellationToken = default);
}
