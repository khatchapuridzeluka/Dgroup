using Dgroup.Application.Contracts;

namespace Dgroup.Application.Interfaces.Services;

public interface IChatService
{
    Task<ChatResponse> GetAsync(Guid projectId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Asks the language model and saves the question with its answer, in a new conversation when none is named.</summary>
    Task<ChatResponse> AskAsync(Guid projectId, AskRequest request, CancellationToken cancellationToken = default);
}
