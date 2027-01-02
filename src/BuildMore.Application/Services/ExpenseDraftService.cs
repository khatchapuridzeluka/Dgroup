using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces;
using BuildMore.Application.Interfaces.Services;
using BuildMore.Domain.Chat;

namespace BuildMore.Application.Services;

public class ExpenseDraftService : IExpenseDraftService
{
    /// <summary>Written after the person's name in the history, so what came through the assistant can be told apart.</summary>
    internal const string ThroughAssistant = " (ასისტენტით)";

    private readonly IExpenseDraftStore _drafts;
    private readonly IExpenseService _expenses;
    private readonly IExpenseStore _expenseStore;
    private readonly IExpenseCategoryStore _categories;
    private readonly IChatStore _chats;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public ExpenseDraftService(
        IExpenseDraftStore drafts, IExpenseService expenses, IExpenseStore expenseStore, IExpenseCategoryStore categories, IChatStore chats,
        ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _drafts = drafts;
        _expenses = expenses;
        _expenseStore = expenseStore;
        _categories = categories;
        _chats = chats;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<ExpenseDraftResponse?> FindOnWhatsAppAsync(Guid id, string number, CancellationToken cancellationToken = default)
    {
        if (await _drafts.FindAsync(id, cancellationToken) is not { } draft)
        {
            return null;
        }

        var conversation = await _chats.FindAsync(draft.ConversationId, cancellationToken);
        return conversation?.WhatsAppNumber == number ? await DescribeAsync(draft, cancellationToken) : null;
    }

    public async Task<IReadOnlyList<ExpenseDraftResponse>> DescribeAsync(
        Guid projectId, IReadOnlyList<ExpenseDraft> drafts, CancellationToken cancellationToken = default)
    {
        var complete = drafts.Where(d => d.Values.IsComplete()).ToList();
        if (complete.Count == 0)
        {
            return [];
        }

        var categories = await _categories.GetAllAsync(projectId, cancellationToken);
        var finder = new CategoryFinder(await _expenseStore.GetNamesAsync(projectId, cancellationToken));
        var now = _timeProvider.GetUtcNow();
        return complete
            .Select(draft =>
            {
                var values = draft.Values;
                var guessed = finder.For(values.Name!);
                var state = draft.StateAt(now);
                return new ExpenseDraftResponse
                {
                    Id = draft.Id,
                    Version = draft.Version,
                    State = state,
                    Name = values.Name!,
                    Amount = values.Amount!.Value,
                    Currency = values.Currency,
                    Date = values.Date,
                    Category = values.Category ?? categories.FirstOrDefault(c => c.Id == guessed)?.Name,
                    IsNewCategory = state == ExpenseDraftState.Open && values.Category is { } name
                        && !categories.Any(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)),
                    Supplier = values.Supplier,
                    IsConstruction = values.IsConstruction,
                    PaidBy = values.PaidBy,
                    Method = values.Method,
                    Note = values.Note,
                };
            })
            .ToList();
    }

    public async Task<ExpenseDraftResponse> ConfirmAsync(Guid id, ExpenseDraftRequest request, CancellationToken cancellationToken = default)
    {
        var draft = await FindAsync(id, cancellationToken);
        var now = _timeProvider.GetUtcNow();
        if (draft.State == ExpenseDraftState.Saved)
        {
            return await DescribeAsync(draft, cancellationToken);
        }

        if (draft.StateAt(now) != ExpenseDraftState.Open)
        {
            throw Closed();
        }

        if (draft.Version != request.Version)
        {
            throw new InvalidRequestException(ErrorCode.DraftChanged, "The draft was changed after this version.");
        }

        var values = draft.Values;
        ActThroughAssistant();
        draft.MoveTo(ExpenseDraftState.Saved, now);
        await _expenses.AddDraftedAsync(
            draft.Id,
            draft.ProjectId,
            new ExpenseRequest
            {
                Date = values.Date,
                Name = values.Name ?? "",
                Supplier = values.Supplier,
                CategoryName = values.Category,
                Amount = values.Amount ?? 0,
                Currency = values.Currency,
                IsConstruction = values.IsConstruction,
                Method = values.Method,
                PaidBy = values.PaidBy,
                Note = values.Note,
            },
            cancellationToken);
        return await DescribeAsync(draft, cancellationToken);
    }

    public async Task<ExpenseDraftResponse> DiscardAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var draft = await FindAsync(id, cancellationToken);
        if (draft.State is not (ExpenseDraftState.Open or ExpenseDraftState.Discarded))
        {
            throw Closed();
        }

        draft.MoveTo(ExpenseDraftState.Discarded, _timeProvider.GetUtcNow());
        await _drafts.SaveChangesAsync(cancellationToken);
        return await DescribeAsync(draft, cancellationToken);
    }

    public async Task<ExpenseDraftResponse> UndoAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var draft = await FindAsync(id, cancellationToken);
        if (draft.State == ExpenseDraftState.Undone)
        {
            return await DescribeAsync(draft, cancellationToken);
        }

        if (draft.State != ExpenseDraftState.Saved)
        {
            throw Closed();
        }

        ActThroughAssistant();
        draft.MoveTo(ExpenseDraftState.Undone, _timeProvider.GetUtcNow());
        try
        {
            await _expenses.DeleteAsync(draft.Id, cancellationToken);
        }
        catch (RecordNotFoundException)
        {
            await _drafts.SaveChangesAsync(cancellationToken);
        }

        return await DescribeAsync(draft, cancellationToken);
    }

    private static InvalidRequestException Closed()
    {
        return new InvalidRequestException(ErrorCode.DraftClosed, "The draft was already saved, discarded or is too old.");
    }

    private void ActThroughAssistant()
    {
        _currentUser.ActAs(_currentUser.Name + ThroughAssistant);
    }

    private async Task<ExpenseDraftResponse> DescribeAsync(ExpenseDraft draft, CancellationToken cancellationToken)
    {
        return (await DescribeAsync(draft.ProjectId, [draft], cancellationToken)).FirstOrDefault()
            ?? throw new RecordNotFoundException($"Draft {draft.Id} is not complete yet.");
    }

    private async Task<ExpenseDraft> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var draft = await _drafts.FindAsync(id, cancellationToken);
        return draft?.Values.IsComplete() == true ? draft : throw new RecordNotFoundException($"Draft {id} does not exist.");
    }
}
