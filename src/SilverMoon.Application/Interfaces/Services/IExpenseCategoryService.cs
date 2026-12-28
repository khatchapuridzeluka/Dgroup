using SilverMoon.Application.Contracts;

namespace SilverMoon.Application.Interfaces.Services;

public interface IExpenseCategoryService
{
    Task<IReadOnlyList<ExpenseCategoryResponse>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<ExpenseCategoryResponse> AddAsync(Guid projectId, ExpenseCategoryRequest request, CancellationToken cancellationToken = default);

    Task<ExpenseCategoryResponse> UpdateAsync(Guid id, ExpenseCategoryRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes a category. One that has expenses needs another category to move them to.</summary>
    Task DeleteAsync(Guid id, Guid? moveTo, CancellationToken cancellationToken = default);
}
