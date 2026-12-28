using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Budget;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeBudgetStore(FakeData data) : FakeStore(data), IBudgetStore
{
    public Task<IReadOnlyList<BudgetItem>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<BudgetItem>>(Data.Budget.Where(b => b.ProjectId == projectId && !b.IsDeleted).ToList());
    }

    public Task<BudgetItem?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Budget.Find(b => b.Id == id && !b.IsDeleted));
    }

    public Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Budget.Select(b => b.Position).DefaultIfEmpty().Max());
    }

    public void Add(BudgetItem item)
    {
        Data.Budget.Add(item);
    }
}
