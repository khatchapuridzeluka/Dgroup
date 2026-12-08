using Dgroup.Application.Interfaces;
using Dgroup.Domain.Activity;
using Dgroup.Domain.Common;

namespace Dgroup.Infrastructure.Persistence;

public class ImportStore(AppDbContext db) : IImportStore
{
    public async Task SaveAsync(IReadOnlyList<TrackedRecord> records, ActivityEntry entry, CancellationToken cancellationToken = default)
    {
        db.IsImporting = true;
        try
        {
            db.AddRange(records);
            db.Activity.Add(entry);
            await db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            db.IsImporting = false;
        }
    }
}
