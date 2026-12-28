using BuildMore.Application.Interfaces;
using BuildMore.Application.Models;
using BuildMore.Domain.Activity;
using BuildMore.Domain.Common;
using BuildMore.Domain.Documents;
using BuildMore.Domain.Expenses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BuildMore.Infrastructure.Persistence;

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
        var names = await NamesAsync(db, records, cancellationToken);
        var entries = new List<ActivityEntry>();
        foreach (var record in records)
        {
            if (!db.IsImporting)
            {
                entries.Add(new ActivityEntry(Guid.CreateVersion7(at), record.Entity.ProjectId, at, by, ActionOf(record),
                    record.Entity.RecordType, record.Entity.Id, record.Entity.Title, ChangesOf(record, names)));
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

    private static List<FieldChange> ChangesOf(EntityEntry<TrackedRecord> record, IReadOnlyDictionary<Guid, string> names)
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
                Old = FieldText.Of(p.OriginalValue, names),
                New = FieldText.Of(p.CurrentValue, names),
            })
            .Where(c => c.Old != c.New)
            .ToList();
    }

    private static async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(
        AppDbContext db, IReadOnlyList<EntityEntry<TrackedRecord>> records, CancellationToken cancellationToken)
    {
        var categories = ChangedIds(records, RecordType.Expense, nameof(Expense.CategoryId));
        var groups = ChangedIds(records, RecordType.Document, nameof(Document.GroupId));
        var units = ChangedIds(records, RecordType.Document, nameof(Document.UnitId));
        var names = new Dictionary<Guid, string>();
        if (categories.Count > 0)
        {
            foreach (var category in await db.ExpenseCategories.IgnoreQueryFilters().AsNoTracking()
                .Where(c => categories.Contains(c.Id)).ToListAsync(cancellationToken))
            {
                names[category.Id] = category.Name;
            }
        }

        if (groups.Count > 0)
        {
            foreach (var group in await db.DocumentGroups.IgnoreQueryFilters().AsNoTracking()
                .Where(g => groups.Contains(g.Id)).ToListAsync(cancellationToken))
            {
                names[group.Id] = group.Name;
            }
        }

        if (units.Count > 0)
        {
            foreach (var unit in await db.Units.IgnoreQueryFilters().AsNoTracking()
                .Where(u => units.Contains(u.Id)).ToListAsync(cancellationToken))
            {
                names[unit.Id] = unit.Title;
            }
        }

        return names;
    }

    private static List<Guid> ChangedIds(IReadOnlyList<EntityEntry<TrackedRecord>> records, RecordType type, string property)
    {
        return records
            .Where(r => r.State == EntityState.Modified && r.Entity.RecordType == type)
            .Select(r => r.Property(property))
            .Where(p => p.IsModified)
            .SelectMany(p => new[] { p.OriginalValue as Guid?, p.CurrentValue as Guid? })
            .OfType<Guid>()
            .Distinct()
            .ToList();
    }
}
