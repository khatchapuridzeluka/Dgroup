using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Projects;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeProjectStore(FakeData data) : FakeStore(data), IProjectStore
{
    public Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Project>>(Data.Projects.Where(p => !p.IsDeleted).ToList());
    }

    public Task<Project?> FindAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Data.Projects.Find(p => p.Id == id && !p.IsDeleted));
    }

    public void Add(Project project)
    {
        Data.Projects.Add(project);
    }
}
