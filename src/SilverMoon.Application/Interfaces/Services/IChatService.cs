using SilverMoon.Application.Contracts;

namespace SilverMoon.Application.Interfaces.Services;

public interface IChatService
{
    Task<ChatResponse> GetAsync(Guid projectId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Asks the language model and saves the question with its answer, in a new conversation when none is named.</summary>
    Task<ChatResponse> AskAsync(Guid projectId, AskRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Answers a WhatsApp message in that number's conversation, or in a new one when it has been quiet for
    /// ChatService.WhatsAppPause; the question is saved under the given name.
    /// </summary>
    Task<ChatResponse> AskOnWhatsAppAsync(Guid projectId, string number, string by, string text, CancellationToken cancellationToken = default);

    /// <summary>Starts an empty conversation with the number, so the next message does not continue the old one.</summary>
    Task StartOverOnWhatsAppAsync(Guid projectId, string number, CancellationToken cancellationToken = default);
}
