using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeUnitStore(FakeData data) : FakeStore(data), IUnitStore
{
    public Task<IReadOnlyList<Unit>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Unit>>(
            Data.Units.Where(u => u.ProjectId == projectId && !u.IsDeleted).OrderBy(u => u.Type).ThenBy(u => u.Number).ToList());
    }

    public Task<Unit?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Units.Find(u => u.Id == id && !u.IsDeleted));
    }

    public Task<bool> IsNumberTakenAsync(
        Guid projectId, UnitType type, int number, Guid exceptId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            Data.Units.Any(u => u.ProjectId == projectId && !u.IsDeleted && u.Type == type && u.Number == number && u.Id != exceptId));
    }

    public void Add(Unit unit)
    {
        Data.Units.Add(unit);
    }
}
