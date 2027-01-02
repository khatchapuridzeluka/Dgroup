using System.Security.Claims;
using BuildMore.Application.Interfaces;

namespace BuildMore.WebAPI.Live;

/// <summary>Who is working: the signed-in Google account's name, or its email when it has none.</summary>
public class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public const string ClientHeader = "X-Client-Id";

    private const string Program = "BuildMore";
    private const string Unknown = "API";
    private const int MaxNameLength = 80;
    private const int MaxClientLength = 64;

    private string? _actingAs;

    public string Name
    {
        get
        {
            if (_actingAs is not null)
            {
                return _actingAs;
            }

            if (accessor.HttpContext is not { } context)
            {
                return Program;
            }

            var name = (context.User.FindFirstValue(ClaimTypes.Name) ?? context.User.FindFirstValue(ClaimTypes.Email) ?? "").Trim();
            return name.Length == 0 ? Unknown : name[..Math.Min(name.Length, MaxNameLength)];
        }
    }

    public void ActAs(string name)
    {
        _actingAs = name[..Math.Min(name.Length, MaxNameLength)];
    }

    public string? ClientId
    {
        get
        {
            var id = accessor.HttpContext?.Request.Headers[ClientHeader].FirstOrDefault();
            return id is null ? null : id[..Math.Min(id.Length, MaxClientLength)];
        }
    }
}
