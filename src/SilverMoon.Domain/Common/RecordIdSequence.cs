namespace SilverMoon.Domain.Common;

/// <summary>Ids for records saved together. They sort in the order they were taken, although all are made in the same moment.</summary>
public class RecordIdSequence
{
    private DateTimeOffset _next;

    /// <param name="now">The moment of the save; the ids lie before it, so whatever is added later sorts after them.</param>
    /// <param name="count">At least as many as will be taken.</param>
    public RecordIdSequence(DateTimeOffset now, int count)
    {
        _next = now.AddMilliseconds(-count);
    }

    public Guid Next()
    {
        var id = Guid.CreateVersion7(_next);
        _next = _next.AddMilliseconds(1);
        return id;
    }
}
