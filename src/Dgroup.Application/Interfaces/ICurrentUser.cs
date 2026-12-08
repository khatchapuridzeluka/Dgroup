namespace Dgroup.Application.Interfaces;

/// <summary>Who is working. There is no sign-in yet, so it is the name the person chose in the interface.</summary>
public interface ICurrentUser
{
    string Name { get; }

    /// <summary>The browser window the request came from; null outside a request.</summary>
    string? ClientId { get; }
}
