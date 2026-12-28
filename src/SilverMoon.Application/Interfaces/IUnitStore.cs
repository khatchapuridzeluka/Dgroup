using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Interfaces;

public interface IUnitStore
{
    /// <summary>The project's units not deleted, by type and number.</summary>
    Task<IReadOnlyList<Unit>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<Unit?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Whether another unit of the project has this type and number.</summary>
    Task<bool> IsNumberTakenAsync(Guid projectId, UnitType type, int number, Guid exceptId, CancellationToken cancellationToken = default);

    void Add(Unit unit);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
