using SilverMoon.Application.Models;

namespace SilverMoon.Application.Interfaces;

public interface ILanguageModel
{
    string ModelId { get; }

    /// <summary>How many questions may be asked in one day, all people and projects together.</summary>
    int DailyQuestions { get; }

    /// <summary>False while no API key is set.</summary>
    bool IsConfigured { get; }

    /// <summary>
    /// Answers the last message, calling the tools' <see cref="Tools.AgentToolAttribute"/> methods as it needs them. Throws
    /// <see cref="Exceptions.LanguageModelException"/> when there is no answer.
    /// </summary>
    Task<ModelReply> ChatAsync(
        string systemPrompt, IReadOnlyList<ModelMessage> messages, IReadOnlyList<object> tools, CancellationToken cancellationToken = default);
}
