using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Projects;
using Microsoft.EntityFrameworkCore;

namespace SilverMoon.Infrastructure.Persistence;

public class ProjectStore(AppDbContext db) : IProjectStore
{
    public async Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await db.Projects.OrderBy(p => p.CreatedAt).ToListAsync(cancellationToken);
    }

    public Task<Project?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return db.Projects.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public void Add(Project project)
    {
        db.Projects.Add(project);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return db.SaveChangesAsync(cancellationToken);
    }
}
