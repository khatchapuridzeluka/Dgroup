using BuildMore.Application.Contracts;

namespace BuildMore.Application.Interfaces.Services;

public interface IDashboardService
{
    Task<DashboardResponse> GetAsync(Guid projectId, CancellationToken cancellationToken = default);
}
