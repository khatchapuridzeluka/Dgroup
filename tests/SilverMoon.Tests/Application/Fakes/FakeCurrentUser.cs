using SilverMoon.Application.Interfaces;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeCurrentUser : ICurrentUser
{
    public string Name => "ლუკა";

    public string? ClientId => null;
}
