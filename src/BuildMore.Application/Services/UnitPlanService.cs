using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces;
using BuildMore.Application.Interfaces.Services;
using BuildMore.Application.Models;
using BuildMore.Domain.Sales;

namespace BuildMore.Application.Services;

public class UnitPlanService : IUnitPlanService
{
    public const int PreviewSize = 1600;

    private readonly IUnitStore _units;
    private readonly IDealStore _deals;
    private readonly IUnitPlanStore _plans;
    private readonly IPictureReader _reader;
    private readonly TimeProvider _timeProvider;

    public UnitPlanService(IUnitStore units, IDealStore deals, IUnitPlanStore plans, IPictureReader reader, TimeProvider timeProvider)
    {
        _units = units;
        _deals = deals;
        _plans = plans;
        _reader = reader;
        _timeProvider = timeProvider;
    }

    public async Task<PlanFile> GetAsync(Guid unitId, bool original, CancellationToken cancellationToken = default)
    {
        await FindUnitAsync(unitId, cancellationToken);
        var plan = await _plans.FindAsync(unitId, cancellationToken) ?? throw new RecordNotFoundException($"Unit {unitId} has no plan.");
        return original
            ? new PlanFile { Content = plan.Original, ContentType = plan.OriginalType }
            : new PlanFile { Content = plan.Preview, ContentType = plan.PreviewType };
    }

    public async Task<UnitResponse> UploadAsync(Guid unitId, byte[] file, CancellationToken cancellationToken = default)
    {
        var unit = await FindUnitAsync(unitId, cancellationToken);
        if (file.Length == 0)
        {
            throw new InvalidRequestException(ErrorCode.FileMissing, "Choose a picture of the plan.");
        }

        var picture = _reader.Read(file, PreviewSize)
            ?? throw new InvalidRequestException(ErrorCode.PictureUnreadable, "The file is not a PNG, JPEG or WebP picture.");
        var plan = await _plans.FindAsync(unitId, cancellationToken);
        if (plan is null)
        {
            plan = new UnitPlan(unitId);
            _plans.Add(plan);
        }

        plan.Replace(picture.Original, picture.OriginalType, picture.Preview, picture.PreviewType, picture.Width, picture.Height);
        unit.SetPlan(_timeProvider.GetUtcNow());
        await _units.SaveChangesAsync(cancellationToken);
        return UnitFigures.One(unit, await _deals.FindByUnitAsync(unitId, cancellationToken));
    }

    public async Task<UnitResponse> DeleteAsync(Guid unitId, CancellationToken cancellationToken = default)
    {
        var unit = await FindUnitAsync(unitId, cancellationToken);
        if (await _plans.FindAsync(unitId, cancellationToken) is { } plan)
        {
            _plans.Remove(plan);
            unit.SetPlan(null);
            await _units.SaveChangesAsync(cancellationToken);
        }

        return UnitFigures.One(unit, await _deals.FindByUnitAsync(unitId, cancellationToken));
    }

    private async Task<Unit> FindUnitAsync(Guid unitId, CancellationToken cancellationToken)
    {
        return await _units.FindAsync(unitId, cancellationToken) ?? throw new RecordNotFoundException($"Unit {unitId} does not exist.");
    }
}
