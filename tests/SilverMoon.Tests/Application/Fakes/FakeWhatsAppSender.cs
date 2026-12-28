using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;

namespace SilverMoon.Tests.Application.Fakes;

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
