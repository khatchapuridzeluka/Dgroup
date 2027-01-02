using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces;
using BuildMore.Application.Models;
using BuildMore.Application.WhatsApp;

namespace BuildMore.Tests.Application.Fakes;

public class FakeWhatsAppSender : IWhatsAppSender
{
    public List<(string To, string Text)> Sent { get; } = [];

    public List<string> Typing { get; } = [];

    /// <summary>The recordings that can be downloaded, by media ID.</summary>
    public Dictionary<string, MediaFile> Media { get; } = [];

    public Task SendTextAsync(string to, string text, CancellationToken cancellationToken = default)
    {
        Sent.Add((to, text));
        return Task.CompletedTask;
    }

    /// <summary>The messages with buttons, which are also in <see cref="Sent"/>.</summary>
    public List<IReadOnlyList<WhatsAppButton>> Buttons { get; } = [];

    public Task SendButtonsAsync(string to, string text, IReadOnlyList<WhatsAppButton> buttons, CancellationToken cancellationToken = default)
    {
        Buttons.Add(buttons);
        return SendTextAsync(to, text, cancellationToken);
    }

    public Task<MediaFile> DownloadAsync(string mediaId, CancellationToken cancellationToken = default)
    {
        return Media.TryGetValue(mediaId, out var file) ? Task.FromResult(file) : throw new WhatsAppException("No such media.");
    }

    public Task ShowTypingAsync(string messageId, CancellationToken cancellationToken = default)
    {
        Typing.Add(messageId);
        return Task.CompletedTask;
    }
}
