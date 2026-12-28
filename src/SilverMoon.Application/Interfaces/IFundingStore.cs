using SilverMoon.Domain.Funding;

namespace SilverMoon.Application.Interfaces;

/// <summary>Funding sources always come with their entries.</summary>
public interface IFundingStore
{
    /// <summary>The project's sources not deleted, in order.</summary>
    Task<IReadOnlyList<FundingSource>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<FundingSource?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The entry with its source.</summary>
    Task<FundingEntry?> FindEntryAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The highest position used so far, deleted sources included (0 when there are none).</summary>
    Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default);

    void Add(FundingSource source);

    void Add(FundingEntry entry);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
