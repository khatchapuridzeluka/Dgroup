using SilverMoon.Domain.Common;

namespace SilverMoon.Tests.Domain;

public class RecordIdSequenceTests
{
    [Fact]
    public void Ids_SortInTheOrderTheyWereTaken_AndBeforeWhateverIsAddedLater()
    {
        var now = new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);
        var sequence = new RecordIdSequence(now, 500);

        var ids = Enumerable.Range(0, 500).Select(_ => sequence.Next()).ToList();

        Assert.Equal(ids.Order(), ids);
        Assert.All(ids, id => Assert.True(id.CompareTo(Guid.CreateVersion7(now)) < 0));
    }
}
