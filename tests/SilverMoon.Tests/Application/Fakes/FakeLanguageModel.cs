using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Chat;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeLanguageModel : ILanguageModel
{
    public string ModelId => "fake";

    public int DailyQuestions { get; set; } = 100;

    public bool IsConfigured { get; set; } = true;

    public bool IsDown { get; set; }

    public string? SystemPrompt { get; private set; }

    public IReadOnlyList<object> Tools { get; private set; } = [];

    /// <summary>What the model does while it answers, for example calling a tool.</summary>
    public Action? OnAsk { get; set; }

    public IReadOnlyList<ModelMessage> Sent { get; private set; } = [];

    public Task<ModelReply> ChatAsync(string systemPrompt, IReadOnlyList<ModelMessage> messages, IReadOnlyList<object> tools, CancellationToken cancellationToken = default)
    {
        if (IsDown)
        {
            throw new LanguageModelException(ErrorCode.ChatUnavailable, "Down.");
        }

        SystemPrompt = systemPrompt;
        Tools = tools;
        OnAsk?.Invoke();
        Sent = messages.ToList();
        return Task.FromResult(new ModelReply
        {
            Text = "პასუხი", Tokens = new ModelTokens { Input = 100, Output = 20, CacheRead = 3, CacheWrite = 4 },
        });
    }
}
