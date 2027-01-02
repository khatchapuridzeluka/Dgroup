using BuildMore.Application.Contracts;

namespace BuildMore.Application.Interfaces.Services;

public interface IExpenseService
{
    Task<ExpenseListResponse> GetAsync(Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default);

    Task<ExpenseSummaryResponse> GetSummaryAsync(Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default);

    Task<ExpenseSuggestionsResponse> GetSuggestionsAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<ExpenseResponse> AddAsync(Guid projectId, ExpenseRequest request, CancellationToken cancellationToken = default);

    /// <summary>Adds an expense that was a draft, under the draft's ID.</summary>
    Task<ExpenseResponse> AddDraftedAsync(Guid id, Guid projectId, ExpenseRequest request, CancellationToken cancellationToken = default);

    /// <summary>Reads rows copied from the workbook as expenses, without saving them.</summary>
    Task<PastedExpensesResponse> ReadPasteAsync(Guid projectId, PasteExpensesRequest request, CancellationToken cancellationToken = default);

    /// <summary>Adds all the expenses or, when one of them is refused, none.</summary>
    Task<ChangeSummary> AddManyAsync(Guid projectId, AddExpensesRequest request, CancellationToken cancellationToken = default);

    Task<ExpenseResponse> UpdateAsync(Guid id, ExpenseRequest request, CancellationToken cancellationToken = default);

    Task<ChangeSummary> ChangeManyAsync(Guid projectId, ChangeExpensesRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ChangeSummary> DeleteManyAsync(Guid projectId, ExpenseIdsRequest request, CancellationToken cancellationToken = default);
}
