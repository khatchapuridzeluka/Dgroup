namespace SilverMoon.Tests.Application.Fakes;

/// <summary>What every fake store does when it is asked to save.</summary>
public abstract class FakeStore(FakeData data)
{
    protected FakeData Data { get; } = data;

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        Data.Saves++;
        return Task.CompletedTask;
    }
}
