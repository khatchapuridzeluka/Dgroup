using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Interfaces;

public interface IImportStore
{
    /// <summary>Saves a whole project at once, all of it or nothing, with one line in the history instead of one per record.</summary>
    Task SaveAsync(IReadOnlyList<TrackedRecord> records, ActivityEntry entry, CancellationToken cancellationToken = default);
}
