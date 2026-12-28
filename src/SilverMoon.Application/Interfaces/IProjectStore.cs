using SilverMoon.Domain.Projects;

namespace SilverMoon.Application.Interfaces;

public interface IProjectStore
{
    /// <summary>The projects not deleted, oldest first.</summary>
    Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Project?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(Project project);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
