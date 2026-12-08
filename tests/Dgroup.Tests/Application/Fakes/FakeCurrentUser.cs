using Dgroup.Application.Interfaces;

namespace Dgroup.Tests.Application.Fakes;

public class FakeCurrentUser : ICurrentUser
{
    public string Name => "ლუკა";

    public string? ClientId => null;
}
