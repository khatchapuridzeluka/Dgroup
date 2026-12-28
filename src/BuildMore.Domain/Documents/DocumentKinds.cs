namespace BuildMore.Domain.Documents;

/// <summary>
/// The files a project may keep, by extension. The type comes from this list, never from what the browser says, and only
/// PDFs, pictures and plain text open in the browser: everything else is downloaded, so no uploaded file can run as a page.
/// </summary>
public static class DocumentKinds
{
    private static readonly Dictionary<string, DocumentKind> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = Opens("application/pdf"),
        [".png"] = Opens("image/png"),
        [".jpg"] = Opens("image/jpeg"),
        [".jpeg"] = Opens("image/jpeg"),
        [".webp"] = Opens("image/webp"),
        [".gif"] = Opens("image/gif"),
        [".txt"] = Opens("text/plain; charset=utf-8"),
        [".heic"] = Downloads("image/heic"),
        [".doc"] = Downloads("application/msword"),
        [".docx"] = Downloads("application/vnd.openxmlformats-officedocument.wordprocessingml.document"),
        [".xls"] = Downloads("application/vnd.ms-excel"),
        [".xlsx"] = Downloads("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"),
        [".ppt"] = Downloads("application/vnd.ms-powerpoint"),
        [".pptx"] = Downloads("application/vnd.openxmlformats-officedocument.presentationml.presentation"),
        [".odt"] = Downloads("application/vnd.oasis.opendocument.text"),
        [".ods"] = Downloads("application/vnd.oasis.opendocument.spreadsheet"),
        [".rtf"] = Downloads("application/rtf"),
        [".csv"] = Downloads("text/csv"),
        [".dwg"] = Downloads("application/acad"),
        [".dxf"] = Downloads("application/dxf"),
        [".zip"] = Downloads("application/zip"),
        [".rar"] = Downloads("application/vnd.rar"),
        [".7z"] = Downloads("application/x-7z-compressed"),
    };

    public static IReadOnlyCollection<string> Extensions => Known.Keys;

    /// <summary>The kind of a file by its name, or null when such files are not kept.</summary>
    public static DocumentKind? Of(string fileName)
    {
        return Known.GetValueOrDefault(Path.GetExtension(fileName.Trim()));
    }

    public static bool OpensInBrowser(string contentType)
    {
        return Known.Values.Any(k => k.OpensInBrowser && k.ContentType == contentType);
    }

    /// <summary>The name a new document gets: its file's name without the extension.</summary>
    public static string NameOf(string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName.Trim()).Trim();
        return name.Length == 0 ? fileName.Trim() : name;
    }

    private static DocumentKind Opens(string contentType)
    {
        return new DocumentKind { ContentType = contentType, OpensInBrowser = true };
    }

    private static DocumentKind Downloads(string contentType)
    {
        return new DocumentKind { ContentType = contentType, OpensInBrowser = false };
    }
}
