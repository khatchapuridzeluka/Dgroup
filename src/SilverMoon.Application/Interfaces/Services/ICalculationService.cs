using SilverMoon.Application.Contracts;

namespace SilverMoon.Application.Interfaces.Services;

public interface ICalculationService
{
    Task<IReadOnlyList<CalculationResponse>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<CalculationResponse> AddAsync(Guid projectId, CalculationRequest request, CancellationToken cancellationToken = default);

    Task<CalculationResponse> UpdateAsync(Guid id, CalculationRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
