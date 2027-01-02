using BuildMore.Application.Models;
using BuildMore.Application.WhatsApp;

namespace BuildMore.Application.Interfaces;

/// <summary>Sends through the WhatsApp Business API. Throws <see cref="Exceptions.WhatsAppException"/> when Meta refuses.</summary>
public interface IWhatsAppSender
{
    Task SendTextAsync(string to, string text, CancellationToken cancellationToken = default);

    /// <summary>Sends a text of at most 1,024 characters with one to three reply buttons under it.</summary>
    Task SendButtonsAsync(string to, string text, IReadOnlyList<WhatsAppButton> buttons, CancellationToken cancellationToken = default);

    /// <summary>Marks the message as read and shows that an answer is being typed; a failure is only logged.</summary>
    Task ShowTypingAsync(string messageId, CancellationToken cancellationToken = default);

    /// <summary>Downloads a recording or file someone sent.</summary>
    Task<MediaFile> DownloadAsync(string mediaId, CancellationToken cancellationToken = default);
}
