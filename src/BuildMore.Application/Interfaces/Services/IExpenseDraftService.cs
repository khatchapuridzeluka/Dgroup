using BuildMore.Application.Contracts;
using BuildMore.Domain.Chat;

namespace BuildMore.Application.Interfaces.Services;

/// <summary>What a person does with the expenses the assistant wrote down. The assistant itself cannot call any of it.</summary>
public interface IExpenseDraftService
{
    /// <summary>The draft as it is now, if it was made in the conversation with this WhatsApp number; otherwise null.</summary>
    Task<ExpenseDraftResponse?> FindOnWhatsAppAsync(Guid id, string number, CancellationToken cancellationToken = default);

    /// <summary>The drafts as they are shown; one that still lacks a required field is left out.</summary>
    Task<IReadOnlyList<ExpenseDraftResponse>> DescribeAsync(
        Guid projectId, IReadOnlyList<ExpenseDraft> drafts, CancellationToken cancellationToken = default);

    /// <summary>Saves the draft as an expense; agreeing to it again changes nothing.</summary>
    Task<ExpenseDraftResponse> ConfirmAsync(Guid id, ExpenseDraftRequest request, CancellationToken cancellationToken = default);

    Task<ExpenseDraftResponse> DiscardAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Deletes the expense the draft became; the history can bring it back.</summary>
    Task<ExpenseDraftResponse> UndoAsync(Guid id, CancellationToken cancellationToken = default);
}
