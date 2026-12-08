using Dgroup.Application.Interfaces;

namespace Dgroup.WebAPI.Live;

/// <summary>Reads who is working from the headers the frontend sends; the name is percent-encoded because headers are ASCII.</summary>
public class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public const string NameHeader = "X-User-Name";
    public const string ClientHeader = "X-Client-Id";

    private const string Program = "D Group";
    private const string Unknown = "API";
    private const int MaxNameLength = 80;
    private const int MaxClientLength = 64;

    public string Name
    {
        get
        {
            if (accessor.HttpContext is null)
            {
                return Program;
            }

            var name = Uri.UnescapeDataString(Header(NameHeader) ?? "").Trim();
            return name.Length == 0 ? Unknown : name[..Math.Min(name.Length, MaxNameLength)];
        }
    }

    public string? ClientId
    {
        get
        {
            var id = Header(ClientHeader);
            return id is null ? null : id[..Math.Min(id.Length, MaxClientLength)];
        }
    }

    private string? Header(string name)
    {
        return accessor.HttpContext?.Request.Headers[name].FirstOrDefault();
    }
}
