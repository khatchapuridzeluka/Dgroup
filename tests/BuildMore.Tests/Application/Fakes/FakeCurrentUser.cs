using BuildMore.Application.Interfaces;

namespace BuildMore.Tests.Application.Fakes;

public class FakeCurrentUser : ICurrentUser
{
    public string Name => "ლუკა";

    public string? ClientId => null;
}
