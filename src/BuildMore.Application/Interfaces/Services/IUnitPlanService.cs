using BuildMore.Application.Contracts;
using BuildMore.Application.Models;

namespace BuildMore.Application.Interfaces.Services;

public interface IUnitPlanService
{
    Task<PlanFile> GetAsync(Guid unitId, bool original, CancellationToken cancellationToken = default);

    Task<UnitResponse> UploadAsync(Guid unitId, byte[] file, CancellationToken cancellationToken = default);

    Task<UnitResponse> DeleteAsync(Guid unitId, CancellationToken cancellationToken = default);
}
