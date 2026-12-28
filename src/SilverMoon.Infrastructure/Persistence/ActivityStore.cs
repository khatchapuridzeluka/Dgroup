using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Activity;
using Microsoft.EntityFrameworkCore;

namespace SilverMoon.Infrastructure.Persistence;

public class ActivityStore(AppDbContext db) : IActivityStore
{
    public async Task<ActivityPage> GetPageAsync(
        Guid projectId, RecordType? recordType, ActivityAction? action, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var entries = db.Activity.AsNoTracking().Where(a => a.ProjectId == projectId);
        if (recordType is not null)
        {
            entries = entries.Where(a => a.RecordType == recordType);
        }

        if (action is not null)
        {
            entries = entries.Where(a => a.Action == action);
        }

        return new ActivityPage
        {
            Entries = await entries
                .OrderByDescending(a => a.At)
                .ThenByDescending(a => a.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken),
            Count = await entries.CountAsync(cancellationToken),
        };
    }
}
