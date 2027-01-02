using BuildMore.Application.Interfaces;

namespace BuildMore.Tests.Application.Fakes;

public class FakeCurrentUser : ICurrentUser
{
    public string Name { get; private set; } = "ლუკა";

    public string? ClientId => null;

    public void ActAs(string name)
    {
        Name = name;
    }
}
