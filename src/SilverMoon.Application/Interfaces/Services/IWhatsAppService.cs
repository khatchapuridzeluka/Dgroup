using SilverMoon.Application.WhatsApp;

namespace SilverMoon.Application.Interfaces.Services;

public interface IWhatsAppService
{
    /// <summary>Answers a message from an allowed number; false when it came from any other number and was ignored.</summary>
    Task<bool> HandleAsync(WhatsAppMessage message, CancellationToken cancellationToken = default);
}
