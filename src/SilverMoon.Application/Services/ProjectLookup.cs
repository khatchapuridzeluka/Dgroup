using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Projects;

namespace SilverMoon.Application.Services;

internal static class ProjectLookup
{
    public static async Task<Project> GetAsync(this IProjectStore projects, Guid id, CancellationToken cancellationToken)
    {
        return await projects.FindAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Project {id} does not exist.");
    }
}
