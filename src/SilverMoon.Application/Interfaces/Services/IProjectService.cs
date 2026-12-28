using SilverMoon.Application.Contracts;

namespace SilverMoon.Application.Interfaces.Services;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectResponse>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds an empty project with the usual expense categories.</summary>
    Task<ProjectResponse> AddAsync(ProjectRequest request, CancellationToken cancellationToken = default);

    Task<ProjectResponse> UpdateAsync(Guid id, ProjectRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
