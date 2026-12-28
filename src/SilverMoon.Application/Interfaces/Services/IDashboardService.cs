using SilverMoon.Application.Contracts;

namespace SilverMoon.Application.Interfaces.Services;

public interface IDashboardService
{
    Task<DashboardResponse> GetAsync(Guid projectId, CancellationToken cancellationToken = default);
}
