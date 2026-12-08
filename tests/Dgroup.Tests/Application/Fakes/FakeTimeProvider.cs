namespace Dgroup.Tests.Application.Fakes;

public class FakeTimeProvider : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow()
    {
        return new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);
    }
}
