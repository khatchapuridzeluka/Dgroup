using System.Reflection;
using Anthropic;
using Anthropic.Exceptions;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;
using SilverMoon.Application.Tools;
using SilverMoon.Domain.Chat;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using AiChatMessage = Microsoft.Extensions.AI.ChatMessage;
using AiChatRole = Microsoft.Extensions.AI.ChatRole;
using ChatRole = SilverMoon.Domain.Chat.ChatRole;

namespace SilverMoon.Infrastructure.LanguageModel;

/// <summary>Claude through Microsoft Agent Framework, which calls the tools and gives their results back until there is an answer.</summary>
public class ClaudeLanguageModel : ILanguageModel
{
    private readonly IChatClient _chatClient;
    private readonly AnthropicOptions _options;
    private readonly ILogger<ClaudeLanguageModel> _logger;

    public ClaudeLanguageModel(AnthropicOptions options, ILogger<ClaudeLanguageModel> logger)
    {
        _options = options;
        _logger = logger;
        _chatClient = new AnthropicClient { ApiKey = options.ApiKey ?? "" }.AsIChatClient(options.Model, options.MaxTokens);
    }

    public string ModelId => _options.Model;

    public int DailyQuestions => _options.DailyQuestions;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ApiKey);

    public async Task<ModelReply> ChatAsync(
        string systemPrompt, IReadOnlyList<ModelMessage> messages, IReadOnlyList<object> tools, CancellationToken cancellationToken = default)
    {
        try
        {
            var agent = new ChatClientAgent(_chatClient, instructions: systemPrompt, name: "silvermoon", tools: tools.SelectMany(ToFunctions).ToList());
            var response = await agent.RunAsync(messages.Select(ToMessage).ToList(), cancellationToken: cancellationToken);
            var text = response.Messages
                .Where(m => m.Role == AiChatRole.Assistant)
                .Select(m => m.Text.Trim())
                .LastOrDefault(t => t.Length > 0);
            return text is null
                ? throw new LanguageModelException(ErrorCode.ChatUnavailable, "The model returned no text.")
                : new ModelReply { Text = text, Tokens = ToTokens(response.Usage) };
        }
        catch (Exception ex) when ((Translate(ex) ?? Translate(ex.InnerException)) is { } translated)
        {
            _logger.LogWarning("The language model did not answer: {Problem}", translated.Message);
            throw translated;
        }
    }

    private static IEnumerable<AITool> ToFunctions(object tools)
    {
        foreach (var method in tools.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
        {
            if (method.GetCustomAttribute<AgentToolAttribute>() is { } tool)
            {
                yield return AIFunctionFactory.Create(method, tools, tool.Name);
            }
        }
    }

    private static AiChatMessage ToMessage(ModelMessage message)
    {
        return new AiChatMessage(message.Role == ChatRole.User ? AiChatRole.User : AiChatRole.Assistant, message.Text);
    }

    private static ModelTokens ToTokens(UsageDetails? usage)
    {
        return new ModelTokens
        {
            Input = usage?.InputTokenCount ?? 0,
            Output = usage?.OutputTokenCount ?? 0,
            CacheRead = usage?.CachedInputTokenCount ?? 0,
            CacheWrite = 0,
        };
    }

    private LanguageModelException? Translate(Exception? ex)
    {
        return ex switch
        {
            LanguageModelException known => known,
            AnthropicUnauthorizedException => new(ErrorCode.ChatKeyRejected, "The Anthropic API key was not accepted.", ex),
            AnthropicNotFoundException => new(ErrorCode.ChatUnavailable, $"The model '{_options.Model}' was not found.", ex),
            AnthropicRateLimitException => new(ErrorCode.ChatBusy, "The Anthropic API is getting too many requests.", ex),
            AnthropicApiException => new(ErrorCode.ChatUnavailable, $"Anthropic API error: {ex.Message}", ex),
            AnthropicIOException => new(ErrorCode.ChatUnavailable, "The Anthropic API could not be reached.", ex),
            _ => null,
        };
    }
}
