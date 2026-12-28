namespace BuildMore.Infrastructure.Documents;

public class DocumentFilesOptions
{
    public const string SectionName = "Documents";

    /// <summary>The folder the files are kept in; a relative path is taken from the app's folder.</summary>
    public string Folder { get; set; } = "documents";
}
