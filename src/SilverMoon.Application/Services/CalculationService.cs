using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Calculations;

namespace SilverMoon.Application.Services;

public class CalculationService : ICalculationService
{
    private readonly ICalculationStore _calculations;
    private readonly IProjectStore _projects;

    public CalculationService(ICalculationStore calculations, IProjectStore projects)
    {
        _calculations = calculations;
        _projects = projects;
    }

    public async Task<IReadOnlyList<CalculationResponse>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return (await _calculations.GetAllAsync(projectId, cancellationToken)).Select(ToResponse).ToList();
    }

    public async Task<CalculationResponse> AddAsync(Guid projectId, CalculationRequest request, CancellationToken cancellationToken = default)
    {
        var lines = Validate(request);
        await _projects.GetAsync(projectId, cancellationToken);
        var position = await _calculations.GetLastPositionAsync(projectId, cancellationToken) + 1;
        var calculation = new Calculation(Guid.CreateVersion7(), projectId, position, request.Name, request.Currency, request.Note, lines);
        _calculations.Add(calculation);
        await _calculations.SaveChangesAsync(cancellationToken);
        return ToResponse(calculation);
    }

    public async Task<CalculationResponse> UpdateAsync(Guid id, CalculationRequest request, CancellationToken cancellationToken = default)
    {
        var lines = Validate(request);
        var calculation = await FindAsync(id, cancellationToken);
        calculation.Edit(request.Name, request.Currency, request.Note, lines);
        await _calculations.SaveChangesAsync(cancellationToken);
        return ToResponse(calculation);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var calculation = await FindAsync(id, cancellationToken);
        calculation.Delete();
        await _calculations.SaveChangesAsync(cancellationToken);
    }

    private static CalculationResponse ToResponse(Calculation calculation)
    {
        return new CalculationResponse
        {
            Id = calculation.Id,
            Name = calculation.Name,
            Currency = calculation.Currency,
            Note = calculation.Note,
            Lines = calculation.Lines,
            Total = calculation.Total,
            UpdatedAt = calculation.UpdatedAt,
        };
    }

    private static IReadOnlyList<CalculationLine> Validate(CalculationRequest request)
    {
        Checks.Name(request.Name, Calculation.MaxNameLength);
        Checks.Known(request.Currency);
        Checks.Length(request.Note, Calculation.MaxNoteLength);
        if (request.Lines.Count > Calculation.MaxLines)
        {
            throw new InvalidRequestException(ErrorCode.TooManyRows, $"A calculation can have at most {Calculation.MaxLines} lines.");
        }

        return request.Lines
            .Select(l => new CalculationLine { Name = Checks.Name(l.Name, Calculation.MaxLineLength), Amount = Checks.Cents(l.Amount) })
            .ToList();
    }

    private async Task<Calculation> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _calculations.FindAsync(id, cancellationToken)
            ?? throw new RecordNotFoundException($"Calculation {id} does not exist.");
    }
}
