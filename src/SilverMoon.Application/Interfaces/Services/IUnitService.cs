using SilverMoon.Application.Contracts;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Interfaces.Services;

public interface IUnitService
{
    Task<UnitListResponse> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<UnitAnalyticsResponse> GetAnalyticsAsync(Guid projectId, UnitType type, CancellationToken cancellationToken = default);

    Task<UnitResponse> AddAsync(Guid projectId, UnitRequest request, CancellationToken cancellationToken = default);

    Task<UnitResponse> UpdateAsync(Guid id, UnitRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes a unit without a deal.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<RepriceResponse> RepriceAsync(Guid projectId, RepriceRequest request, CancellationToken cancellationToken = default);
}
