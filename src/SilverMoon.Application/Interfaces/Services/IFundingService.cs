using SilverMoon.Application.Contracts;

namespace SilverMoon.Application.Interfaces.Services;

public interface IFundingService
{
    Task<FundingOverviewResponse> GetAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<FundingSourceResponse> AddAsync(Guid projectId, FundingSourceRequest request, CancellationToken cancellationToken = default);

    Task<FundingSourceResponse> UpdateAsync(Guid id, FundingSourceRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes a partner, bank or lender with its entries.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<FundingSourceResponse> AddEntryAsync(Guid sourceId, FundingEntryRequest request, CancellationToken cancellationToken = default);

    Task<FundingSourceResponse> UpdateEntryAsync(Guid entryId, FundingEntryRequest request, CancellationToken cancellationToken = default);

    Task DeleteEntryAsync(Guid entryId, CancellationToken cancellationToken = default);

    /// <summary>The expected profit; the free units count at the given price per square metre, or at their list prices.</summary>
    Task<ProfitResponse> GetProfitAsync(Guid projectId, decimal? pricePerM2, CancellationToken cancellationToken = default);
}
