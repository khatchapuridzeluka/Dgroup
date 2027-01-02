namespace BuildMore.Application.Prompts;

/// <summary>
/// The model's fixed instructions: Markdown files in this folder, embedded in the assembly. A <c>{{name}}</c> placeholder marks
/// where code puts a value.
/// </summary>
public static class PromptLibrary
{
    private const string ResourcePrefix = "BuildMore.Application.Prompts.";

    private static readonly string ChatPrompt = Load("chat");

    private static readonly string WhatsAppPrompt = Load("whatsapp");

    public static string Chat(string project, string today, bool onWhatsApp = false, string drafts = "")
    {
        var prompt = ChatPrompt.Replace("{{today}}", today, StringComparison.Ordinal).Replace("{{project}}", project, StringComparison.Ordinal);
        return string.Join("\n\n", new[] { prompt, onWhatsApp ? WhatsAppPrompt : "", drafts }.Where(part => part.Length > 0));
    }

    private static string Load(string name)
    {
        using var stream = typeof(PromptLibrary).Assembly.GetManifestResourceStream(ResourcePrefix + name + ".md")
                           ?? throw new InvalidOperationException($"The prompt file Prompts/{name}.md is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings("\n").TrimEnd();
    }
}
