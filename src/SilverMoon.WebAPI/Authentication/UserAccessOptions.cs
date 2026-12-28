using System.Security.Claims;

namespace SilverMoon.WebAPI.Authentication;

public class UserAccessOptions
{
    public const string SectionName = "Auth";

    public List<string> AllowedEmails { get; set; } = [];

    public bool IsAllowed(ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var verified = user.FindFirstValue(UserAuthentication.EmailVerifiedClaim);
        if (!string.Equals(verified, "true", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var email = user.FindFirstValue(ClaimTypes.Email)?.Trim();
        if (string.IsNullOrEmpty(email))
        {
            return false;
        }

        return AllowedEmails.Any(allowed => string.Equals(allowed.Trim(), email, StringComparison.OrdinalIgnoreCase));
    }
}
