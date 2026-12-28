using SilverMoon.Domain.Calculations;

namespace SilverMoon.Application.Interfaces;

public interface ICalculationStore
{
    /// <summary>The project's calculations not deleted, in order.</summary>
    Task<IReadOnlyList<Calculation>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<Calculation?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The highest position used so far, deleted calculations included (0 when there are none).</summary>
    Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default);

    void Add(Calculation calculation);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
