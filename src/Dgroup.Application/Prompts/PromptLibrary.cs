namespace Dgroup.Application.Prompts;

/// <summary>
/// The model's fixed instructions: Markdown files in this folder, embedded in the assembly. A <c>{{name}}</c> placeholder marks
/// where code puts a value.
/// </summary>
public static class PromptLibrary
{
    private const string ResourcePrefix = "Dgroup.Application.Prompts.";

    private static readonly string ChatPrompt = Load("chat");

    public static string Chat(string project, string today)
    {
        return ChatPrompt.Replace("{{today}}", today, StringComparison.Ordinal).Replace("{{project}}", project, StringComparison.Ordinal);
    }

    private static string Load(string name)
    {
        using var stream = typeof(PromptLibrary).Assembly.GetManifestResourceStream(ResourcePrefix + name + ".md")
                           ?? throw new InvalidOperationException($"The prompt file Prompts/{name}.md is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n").TrimEnd();
    }
}
