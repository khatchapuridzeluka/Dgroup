using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Services;

public class UnitService : IUnitService
{
    private const int LargestNumber = 100_000;
    private const int LowestFloor = -10;
    private const int HighestFloor = 200;
    private const decimal LargestArea = 1_000_000;

    private readonly IUnitStore _units;
    private readonly IDealStore _deals;
    private readonly IProjectStore _projects;

    public UnitService(IUnitStore units, IDealStore deals, IProjectStore projects)
    {
        _units = units;
        _deals = deals;
        _projects = projects;
    }

    public async Task<UnitListResponse> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        await _projects.GetAsync(projectId, cancellationToken);
        var units = UnitFigures.List(
            await _units.GetAllAsync(projectId, cancellationToken), await _deals.GetAllAsync(projectId, cancellationToken));

        return new UnitListResponse
        {
            Units = units,
            Types = UnitFigures.Types(units),
            Floors = UnitFigures.Floors(units),
        };
    }

    public async Task<UnitAnalyticsResponse> GetAnalyticsAsync(Guid projectId, UnitType type, CancellationToken cancellationToken = default)
    {
        var units = (await GetAllAsync(projectId, cancellationToken)).Units;
        return UnitFigures.Analytics(units.Where(u => u.Type == type).ToList());
    }

    public async Task<UnitResponse> AddAsync(Guid projectId, UnitRequest request, CancellationToken cancellationToken = default)
    {
        await _projects.GetAsync(projectId, cancellationToken);
        await ValidateAsync(projectId, request, Guid.Empty, cancellationToken);
        var unit = new Unit(Guid.CreateVersion7(), projectId, request.Type, request.Number, request.Floor, request.Area,
            Checks.Price(request.Price), request.Note);
        _units.Add(unit);
        await _units.SaveChangesAsync(cancellationToken);
        return UnitFigures.One(unit, null);
    }

    public async Task<UnitResponse> UpdateAsync(Guid id, UnitRequest request, CancellationToken cancellationToken = default)
    {
        var unit = await FindAsync(id, cancellationToken);
        await ValidateAsync(unit.ProjectId, request, id, cancellationToken);
        unit.Edit(request.Type, request.Number, request.Floor, request.Area, Checks.Price(request.Price), request.Note);
        await _units.SaveChangesAsync(cancellationToken);
        return UnitFigures.One(unit, await _deals.FindByUnitAsync(id, cancellationToken));
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var unit = await FindAsync(id, cancellationToken);
        if (await _deals.FindByUnitAsync(id, cancellationToken) is not null)
        {
            throw new InvalidRequestException(ErrorCode.UnitHasDeal, "The unit has a deal; delete the deal first.");
        }

        unit.Delete();
        await _units.SaveChangesAsync(cancellationToken);
    }

    public async Task<RepriceResponse> RepriceAsync(Guid projectId, RepriceRequest request, CancellationToken cancellationToken = default)
    {
        Checks.Known(request.Type);
        if (Checks.Price(request.PricePerM2) is not > 0)
        {
            throw new InvalidRequestException(ErrorCode.PriceInvalid, "A price per square metre above 0 is required.");
        }

        var withDeal = (await _deals.GetAllAsync(projectId, cancellationToken)).Select(d => d.UnitId).ToHashSet();
        var units = (await _units.GetAllAsync(projectId, cancellationToken))
            .Where(u => u.Type == request.Type && u.Area is > 0 && !withDeal.Contains(u.Id))
            .Where(u => request.Floor is null || u.Floor == request.Floor)
            .ToList();
        var response = new RepriceResponse
        {
            Count = units.Count,
            Area = units.Sum(u => u.Area!.Value),
            ValueBefore = units.Sum(u => u.Price ?? 0),
            ValueAfter = units.Sum(u => NewPrice(u, request.PricePerM2)),
        };

        if (!request.Preview && units.Count > 0)
        {
            foreach (var unit in units)
            {
                unit.ChangePrice(NewPrice(unit, request.PricePerM2));
            }

            await _units.SaveChangesAsync(cancellationToken);
        }

        return response;
    }

    private static decimal NewPrice(Unit unit, decimal pricePerM2)
    {
        return Checks.Cents(unit.Area!.Value * pricePerM2);
    }

    private async Task ValidateAsync(Guid projectId, UnitRequest request, Guid exceptId, CancellationToken cancellationToken)
    {
        Checks.Known(request.Type);
        Checks.Price(request.Price);
        Checks.Length(request.Note, Unit.MaxNoteLength);
        if (request.Number is < 1 or > LargestNumber || request.Floor is < LowestFloor or > HighestFloor)
        {
            throw new InvalidRequestException(ErrorCode.NumberInvalid, "The unit needs a number from 1, and a real floor.");
        }

        if (request.Area is <= 0 or > LargestArea)
        {
            throw new InvalidRequestException(ErrorCode.AreaInvalid, "The area has to be above 0.");
        }

        if (await _units.IsNumberTakenAsync(projectId, request.Type, request.Number, exceptId, cancellationToken))
        {
            throw new InvalidRequestException(ErrorCode.UnitNumberTaken, $"{Unit.Label(request.Type, request.Number)} already exists.");
        }
    }

    private async Task<Unit> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _units.FindAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Unit {id} does not exist.");
    }
}
