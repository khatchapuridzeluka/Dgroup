using SilverMoon.Domain.Expenses;

namespace SilverMoon.Application.Interfaces;

public interface IExpenseCategoryStore
{
    /// <summary>The project's categories not deleted, in order.</summary>
    Task<IReadOnlyList<ExpenseCategory>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<ExpenseCategory?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The highest position used so far, deleted categories included (0 when there are none).</summary>
    Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default);

    void Add(ExpenseCategory category);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
