using BuildMore.Application.Interfaces;
using BuildMore.Domain.Activity;
using BuildMore.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace BuildMore.Infrastructure.Persistence;

public class RecordStore(AppDbContext db) : IRecordStore
{
    public async Task<IReadOnlyList<Guid>> GetDeletedIdsAsync(
        RecordType type, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default)
    {
        return (await FindDeletedAsync(type, ids, cancellationToken)).Select(r => r.Id).ToList();
    }

    public Task<IReadOnlyList<TrackedRecord>> FindDeletedAsync(
        RecordType type, IReadOnlyList<Guid> ids, CancellationToken cancellationToken = default)
    {
        return type switch
        {
            RecordType.Project => DeletedAsync(db.Projects, ids, cancellationToken),
            RecordType.Unit => DeletedAsync(db.Units, ids, cancellationToken),
            RecordType.Deal => DeletedAsync(db.Deals.Include(d => d.Unit), ids, cancellationToken),
            RecordType.Payment => DeletedAsync(db.Payments.Include(p => p.Deal), ids, cancellationToken),
            RecordType.Expense => DeletedAsync(db.Expenses, ids, cancellationToken),
            RecordType.ExpenseCategory => DeletedAsync(db.ExpenseCategories, ids, cancellationToken),
            RecordType.DocumentGroup => DeletedAsync(db.DocumentGroups, ids, cancellationToken),
            RecordType.Document => DeletedAsync(db.Documents, ids, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown record type."),
        };
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<IReadOnlyList<TrackedRecord>> DeletedAsync<TRecord>(
        IQueryable<TRecord> records, IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
        where TRecord : TrackedRecord
    {
        return await records.IgnoreQueryFilters().Where(r => r.IsDeleted && ids.Contains(r.Id)).ToListAsync(cancellationToken);
    }
}
