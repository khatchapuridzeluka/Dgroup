using Dgroup.Application.Exceptions;
using Dgroup.Application.Interfaces;
using Dgroup.Domain.Projects;

namespace Dgroup.Application.Services;

internal static class ProjectLookup
{
    public static async Task<Project> GetAsync(this IProjectStore projects, Guid id, CancellationToken cancellationToken)
    {
        return await projects.FindAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Project {id} does not exist.");
    }
}
