using SilverMoon.Application.Models;

namespace SilverMoon.Application.Interfaces;

/// <summary>Sends through the WhatsApp Business API. Throws <see cref="Exceptions.WhatsAppException"/> when Meta refuses.</summary>
public interface IWhatsAppSender
{
    Task SendTextAsync(string to, string text, CancellationToken cancellationToken = default);

    /// <summary>Marks the message as read and shows that an answer is being typed; a failure is only logged.</summary>
    Task ShowTypingAsync(string messageId, CancellationToken cancellationToken = default);

    /// <summary>Downloads a recording or file someone sent.</summary>
    Task<MediaFile> DownloadAsync(string mediaId, CancellationToken cancellationToken = default);
}
