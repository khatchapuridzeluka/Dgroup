using SilverMoon.Application.Contracts;
using SilverMoon.Domain.Activity;

namespace SilverMoon.Application.Interfaces.Services;

public interface IActivityService
{
    Task<ActivityListResponse> GetAsync(
        Guid projectId, RecordType? recordType, ActivityAction? action, int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>Brings deleted records back.</summary>
    Task<ChangeSummary> RestoreAsync(RestoreRequest request, CancellationToken cancellationToken = default);
}
