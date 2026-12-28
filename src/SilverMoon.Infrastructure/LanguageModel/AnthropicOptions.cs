namespace SilverMoon.Infrastructure.LanguageModel;

public class AnthropicOptions
{
    public const string SectionName = "Anthropic";

    /// <summary>Only in user-secrets or the ANTHROPIC_API_KEY environment variable, never in a file of the repository.</summary>
    public string? ApiKey { get; set; }

    public string Model { get; set; } = "claude-sonnet-5-5";

    public int MaxTokens { get; set; } = 8192;

    public int DailyQuestions { get; set; } = 100;
}
