using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Expenses;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeExpenseCategoryStore(FakeData data) : FakeStore(data), IExpenseCategoryStore
{
    public Task<IReadOnlyList<ExpenseCategory>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<ExpenseCategory>>(
            Data.Categories.Where(c => c.ProjectId == projectId && !c.IsDeleted).OrderBy(c => c.Position).ToList());
    }

    public Task<ExpenseCategory?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Categories.Find(c => c.Id == id && !c.IsDeleted));
    }

    public Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Categories.Where(c => c.ProjectId == projectId).Select(c => c.Position).DefaultIfEmpty().Max());
    }

    public void Add(ExpenseCategory category)
    {
        Data.Categories.Add(category);
    }
}
