namespace BuildMore.Application.Interfaces;

/// <summary>Who is working: the signed-in user.</summary>
public interface ICurrentUser
{
    string Name { get; }

    /// <summary>Gives what is saved from now on in this request another name, for example a WhatsApp contact's.</summary>
    void ActAs(string name);

    /// <summary>The browser window the request came from; null outside a request.</summary>
    string? ClientId { get; }
}
