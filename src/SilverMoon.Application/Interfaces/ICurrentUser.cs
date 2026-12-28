namespace SilverMoon.Application.Interfaces;

/// <summary>Who is working: the signed-in user.</summary>
public interface ICurrentUser
{
    string Name { get; }

    /// <summary>The browser window the request came from; null outside a request.</summary>
    string? ClientId { get; }
}
