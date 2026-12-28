using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces;
using BuildMore.Domain.Projects;

namespace BuildMore.Application.Services;

internal static class ProjectLookup
{
    public static async Task<Project> GetAsync(this IProjectStore projects, Guid id, CancellationToken cancellationToken)
    {
        return await projects.FindAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Project {id} does not exist.");
    }
}
