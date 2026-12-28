using SilverMoon.Application.Contracts;

namespace SilverMoon.Application.Interfaces.Services;

public interface IBudgetService
{
    Task<BudgetResponse> GetAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<BudgetItemResponse> AddAsync(Guid projectId, BudgetItemRequest request, CancellationToken cancellationToken = default);

    Task<BudgetItemResponse> UpdateAsync(Guid id, BudgetItemRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
