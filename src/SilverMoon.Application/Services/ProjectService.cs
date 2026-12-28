using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Expenses;
using SilverMoon.Domain.Projects;

namespace SilverMoon.Application.Services;

public class ProjectService : IProjectService
{
    private const decimal LargestRate = 1000;

    private readonly IProjectStore _projects;
    private readonly IExpenseCategoryStore _categories;

    public ProjectService(IProjectStore projects, IExpenseCategoryStore categories)
    {
        _projects = projects;
        _categories = categories;
    }

    public async Task<IReadOnlyList<ProjectResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return (await _projects.GetAllAsync(cancellationToken)).Select(ToResponse).ToList();
    }

    public async Task<ProjectResponse> AddAsync(ProjectRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        var project = new Project(Guid.CreateVersion7(), request.Name, request.Address, request.CadastralCode, request.Company, request.TaxId,
            request.UsdRate, request.BankTarget);
        _projects.Add(project);
        foreach (var category in CreateCategories(project.Id, new RecordIdSequence(DateTimeOffset.UtcNow, DefaultCategories.All.Count)))
        {
            _categories.Add(category);
        }

        await _projects.SaveChangesAsync(cancellationToken);
        return ToResponse(project);
    }

    public async Task<ProjectResponse> UpdateAsync(Guid id, ProjectRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        var project = await _projects.GetAsync(id, cancellationToken);
        project.Edit(request.Name, request.Address, request.CadastralCode, request.Company, request.TaxId, request.UsdRate, request.BankTarget);
        await _projects.SaveChangesAsync(cancellationToken);
        return ToResponse(project);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetAsync(id, cancellationToken);
        project.Delete();
        await _projects.SaveChangesAsync(cancellationToken);
    }

    internal static ProjectResponse ToResponse(Project project)
    {
        return new ProjectResponse
        {
            Id = project.Id,
            Name = project.Name,
            Address = project.Address,
            CadastralCode = project.CadastralCode,
            Company = project.Company,
            TaxId = project.TaxId,
            UsdRate = project.UsdRate,
            BankTarget = project.BankTarget,
            UpdatedAt = project.UpdatedAt,
        };
    }

    internal static IReadOnlyList<ExpenseCategory> CreateCategories(Guid projectId, RecordIdSequence ids)
    {
        return DefaultCategories.All
            .Select((c, index) => new ExpenseCategory(ids.Next(), projectId, index + 1, c.Name, c.Color, c.Kind, c.Key))
            .ToList();
    }

    internal static string CheckName(string name)
    {
        return Checks.Name(name, Project.MaxNameLength);
    }

    internal static decimal CheckRate(decimal rate)
    {
        return rate is > 0 and <= LargestRate
            ? rate
            : throw new InvalidRequestException(
                ErrorCode.RateInvalid, "The exchange rate is the number of lari in one dollar, for example 2.70.");
    }

    private static void Validate(ProjectRequest request)
    {
        CheckName(request.Name);
        CheckRate(request.UsdRate);
        Checks.Length(request.Address, Project.MaxTextLength);
        Checks.Length(request.CadastralCode, Project.MaxTextLength);
        Checks.Length(request.Company, Project.MaxTextLength);
        Checks.Length(request.TaxId, Project.MaxTextLength);
        Checks.Price(request.BankTarget);
    }
}
