using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces;
using BuildMore.Application.Interfaces.Services;
using BuildMore.Domain.Activity;
using BuildMore.Domain.Common;
using BuildMore.Domain.Documents;
using BuildMore.Domain.Expenses;
using BuildMore.Domain.Sales;

namespace BuildMore.Application.Services;

public class ActivityService : IActivityService
{
    private const int MaxPageSize = 200;

    private readonly IActivityStore _activity;
    private readonly IRecordStore _records;
    private readonly IUnitStore _units;
    private readonly IDealStore _deals;
    private readonly IExpenseCategoryStore _categories;
    private readonly IDocumentGroupStore _documentGroups;

    public ActivityService(
        IActivityStore activity, IRecordStore records, IUnitStore units, IDealStore deals, IExpenseCategoryStore categories,
        IDocumentGroupStore documentGroups)
    {
        _activity = activity;
        _records = records;
        _units = units;
        _deals = deals;
        _categories = categories;
        _documentGroups = documentGroups;
    }

    public async Task<ActivityListResponse> GetAsync(
        Guid projectId, RecordType? recordType, ActivityAction? action, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var found = await _activity.GetPageAsync(projectId, recordType, action, page, pageSize, cancellationToken);

        var stillDeleted = new HashSet<Guid>();
        foreach (var group in found.Entries.Where(e => e.Action == ActivityAction.Deleted).GroupBy(e => e.RecordType))
        {
            var ids = group.Select(e => e.RecordId).Distinct().ToList();
            stillDeleted.UnionWith(await _records.GetDeletedIdsAsync(group.Key, ids, cancellationToken));
        }

        return new ActivityListResponse
        {
            Entries = found.Entries
                .Select(e => new ActivityEntryResponse
                {
                    Id = e.Id,
                    At = e.At,
                    By = e.By,
                    Action = e.Action,
                    RecordType = e.RecordType,
                    RecordId = e.RecordId,
                    Title = e.Title,
                    Changes = e.Changes,
                    CanRestore = e.Action == ActivityAction.Deleted && stillDeleted.Contains(e.RecordId),
                })
                .ToList(),
            Page = page,
            PageSize = pageSize,
            Count = found.Count,
        };
    }

    public async Task<ChangeSummary> RestoreAsync(RestoreRequest request, CancellationToken cancellationToken = default)
    {
        Checks.Known(request.RecordType);
        var records = await _records.FindDeletedAsync(request.RecordType, request.Ids, cancellationToken);
        if (records.Count == 0)
        {
            throw new RecordNotFoundException("There is nothing to bring back.");
        }

        foreach (var record in records)
        {
            await CheckAsync(record, cancellationToken);
            record.Restore();
        }

        await _records.SaveChangesAsync(cancellationToken);
        return new ChangeSummary { Count = records.Count };
    }

    private async Task CheckAsync(TrackedRecord record, CancellationToken cancellationToken)
    {
        switch (record)
        {
            case Unit unit when await _units.IsNumberTakenAsync(unit.ProjectId, unit.Type, unit.Number, unit.Id, cancellationToken):
                throw new InvalidRequestException(ErrorCode.UnitNumberTaken, $"{unit.Title} already exists again.");

            case Deal deal when await _units.FindAsync(deal.UnitId, cancellationToken) is null:
                throw new InvalidRequestException(ErrorCode.ParentDeleted, "The deal's unit is deleted; bring it back first.");

            case Deal deal when await _deals.FindByUnitAsync(deal.UnitId, cancellationToken) is not null:
                throw new InvalidRequestException(ErrorCode.UnitHasDeal, "The unit has a new deal.");

            case Payment payment when await _deals.FindAsync(payment.DealId, cancellationToken) is null:
                throw new InvalidRequestException(ErrorCode.ParentDeleted, "The payment's deal is deleted; bring it back first.");

            case Document document when await _documentGroups.FindAsync(document.GroupId, cancellationToken) is null:
                throw new InvalidRequestException(ErrorCode.ParentDeleted, "The document's group is deleted; bring it back first.");

            case Expense expense when await _categories.FindAsync(expense.CategoryId, cancellationToken) is null:
                expense.MoveToCategory((await _categories.GetAllAsync(expense.ProjectId, cancellationToken))[^1].Id);
                break;
        }
    }
}
