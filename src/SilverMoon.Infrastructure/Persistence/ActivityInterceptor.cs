using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Expenses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace SilverMoon.Infrastructure.Persistence;

/// <summary>
/// Runs on every save: stamps who changed each record and when, writes the history line with the old and new values, and
/// tells the open windows. Being here and not in the services, no change can be saved without it.
/// </summary>
public class ActivityInterceptor(ICurrentUser currentUser, IChangeNotifier notifier, TimeProvider timeProvider) : SaveChangesInterceptor
{
    private const int MaxRecordIds = 100;

    private DataChange? _change;

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is AppDbContext db)
        {
            await RecordAsync(db, cancellationToken);
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        if (_change is { } change)
        {
            _change = null;
            await notifier.NotifyAsync(change, cancellationToken);
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _change = null;
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private async Task RecordAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        var records = db.ChangeTracker.Entries<TrackedRecord>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified)
            .ToList();
        if (records.Count == 0)
        {
            return;
        }

        var at = timeProvider.GetUtcNow();
        var by = currentUser.Name;
        var categoryNames = await CategoryNamesAsync(db, records, cancellationToken);
        var entries = new List<ActivityEntry>();
        foreach (var record in records)
        {
            if (!db.IsImporting)
            {
                entries.Add(new ActivityEntry(Guid.CreateVersion7(at), record.Entity.ProjectId, at, by, ActionOf(record),
                    record.Entity.RecordType, record.Entity.Id, record.Entity.Title, ChangesOf(record, categoryNames)));
            }

            record.Entity.Stamp(at, by);
        }

        db.Activity.AddRange(entries);

        var first = records[0];
        _change = new DataChange
        {
            ProjectId = first.Entity.ProjectId,
            RecordTypes = records.Select(r => r.Entity.RecordType).Distinct().ToList(),
            RecordIds = records.Select(r => r.Entity.Id).Take(MaxRecordIds).ToList(),
            Action = db.IsImporting ? ActivityAction.Imported : ActionOf(first),
            RecordType = first.Entity.RecordType,
            Title = first.Entity.Title,
            Count = records.Count,
            By = by,
            ClientId = currentUser.ClientId,
        };
    }

    private static ActivityAction ActionOf(EntityEntry<TrackedRecord> record)
    {
        if (record.State == EntityState.Added)
        {
            return ActivityAction.Created;
        }

        var deleted = record.Property(r => r.IsDeleted);
        if (deleted.IsModified)
        {
            return deleted.CurrentValue ? ActivityAction.Deleted : ActivityAction.Restored;
        }

        return ActivityAction.Updated;
    }

    private static List<FieldChange> ChangesOf(EntityEntry<TrackedRecord> record, IReadOnlyDictionary<Guid, string> categoryNames)
    {
        if (record.State != EntityState.Modified)
        {
            return [];
        }

        return record.Properties
            .Where(p => p.IsModified && p.Metadata.Name != nameof(TrackedRecord.IsDeleted))
            .Select(p => new FieldChange
            {
                Field = p.Metadata.Name,
                Old = FieldText.Of(p.OriginalValue, categoryNames),
                New = FieldText.Of(p.CurrentValue, categoryNames),
            })
            .Where(c => c.Old != c.New)
            .ToList();
    }

    private static async Task<IReadOnlyDictionary<Guid, string>> CategoryNamesAsync(
        AppDbContext db, IReadOnlyList<EntityEntry<TrackedRecord>> records, CancellationToken cancellationToken)
    {
        var ids = records
            .Where(r => r.State == EntityState.Modified && r.Entity.RecordType == RecordType.Expense)
            .Select(r => r.Property(nameof(Expense.CategoryId)))
            .Where(p => p.IsModified)
            .SelectMany(p => new[] { (Guid)p.OriginalValue!, (Guid)p.CurrentValue! })
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await db.ExpenseCategories
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => ids.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
    }
}
