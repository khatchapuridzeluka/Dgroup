using System.Threading.Channels;
using SilverMoon.Application.WhatsApp;

namespace SilverMoon.WebAPI.Background;

/// <summary>Messages taken from the webhook and waiting for an answer, so Meta gets its reply at once.</summary>
public class WhatsAppQueue
{
    private readonly Channel<WhatsAppMessage> _messages = Channel.CreateBounded<WhatsAppMessage>(
        new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });

    public bool Add(WhatsAppMessage message)
    {
        return _messages.Writer.TryWrite(message);
    }

    public IAsyncEnumerable<WhatsAppMessage> ReadAllAsync(CancellationToken cancellationToken)
    {
        return _messages.Reader.ReadAllAsync(cancellationToken);
    }
}
