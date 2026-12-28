using SilverMoon.Domain.Budget;

namespace SilverMoon.Application.Interfaces;

public interface IBudgetStore
{
    /// <summary>The project's planned costs not deleted, in order.</summary>
    Task<IReadOnlyList<BudgetItem>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<BudgetItem?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The highest position used so far, deleted items included (0 when there are none).</summary>
    Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default);

    void Add(BudgetItem item);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
