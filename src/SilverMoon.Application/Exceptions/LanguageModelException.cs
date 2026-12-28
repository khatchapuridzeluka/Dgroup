namespace SilverMoon.Application.Exceptions;

/// <summary>The language model gave no answer, for a reason outside this app.</summary>
public class LanguageModelException(ErrorCode code, string message, Exception? innerException = null) : Exception(message, innerException)
{
    public ErrorCode Code { get; } = code;
}
