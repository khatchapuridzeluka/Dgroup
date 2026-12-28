using BuildMore.Domain.Activity;
using BuildMore.Domain.Common;

namespace BuildMore.Application.Interfaces;

/// <summary>Deleted records of any type, to bring them back.</summary>
public interface IRecordStore
{
    /// <summary>Which of the records are deleted now.</summary>
    Task<IReadOnlyList<Guid>> GetDeletedIdsAsync(RecordType type, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TrackedRecord>> FindDeletedAsync(RecordType type, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
