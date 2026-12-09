using Dgroup.Application.Interfaces;

namespace Dgroup.Tests.Application.Fakes;

public class FakeWhatsAppSender : IWhatsAppSender
{
    public List<(string To, string Text)> Sent { get; } = [];

    public List<string> Typing { get; } = [];

    public Task SendTextAsync(string to, string text, CancellationToken cancellationToken = default)
    {
        Sent.Add((to, text));
        return Task.CompletedTask;
    }

    public Task ShowTypingAsync(string messageId, CancellationToken cancellationToken = default)
    {
        Typing.Add(messageId);
        return Task.CompletedTask;
    }
}
