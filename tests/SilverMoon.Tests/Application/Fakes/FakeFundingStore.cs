using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Funding;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeFundingStore(FakeData data) : FakeStore(data), IFundingStore
{
    public Task<IReadOnlyList<FundingSource>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<FundingSource>>(Data.Sources.Where(s => s.ProjectId == projectId && !s.IsDeleted).ToList());
    }

    public Task<FundingSource?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Sources.Find(s => s.Id == id && !s.IsDeleted));
    }

    public Task<FundingEntry?> FindEntryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Entries.Find(e => e.Id == id && !e.IsDeleted));
    }

    public Task<int> GetLastPositionAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Sources.Select(s => s.Position).DefaultIfEmpty().Max());
    }

    public void Add(FundingSource source)
    {
        Data.Sources.Add(source);
    }

    public void Add(FundingEntry entry)
    {
        Data.Link(entry);
    }
}
