using BuildMore.Application.Interfaces;
using BuildMore.Domain.Activity;
using BuildMore.Domain.Common;

namespace BuildMore.Tests.Application.Fakes;

public class FakeRecordStore(FakeData data) : FakeStore(data), IRecordStore
{
    public Task<IReadOnlyList<Guid>> GetDeletedIdsAsync(
        RecordType type, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Guid>>(Deleted(type, ids).Select(r => r.Id).ToList());
    }

    public Task<IReadOnlyList<TrackedRecord>> FindDeletedAsync(
        RecordType type, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<TrackedRecord>>(Deleted(type, ids).ToList());
    }

    private IEnumerable<TrackedRecord> Deleted(RecordType type, IReadOnlyList<Guid> ids)
    {
        return Data.All().Where(r => r.RecordType == type && r.IsDeleted && ids.Contains(r.Id));
    }
}
