namespace SilverMoon.WebAPI.Authentication;

public static class UserAuthentication
{
    public const string GoogleScheme = "Google";

    public const string CallbackPath = "/auth/signin-google";

    public const string SessionCookieName = "silvermoon_session";

    public const string EmailVerifiedClaim = "email_verified";

    public const string PictureClaim = "picture";

    public const string SignInPage = "/sign-in";
}
