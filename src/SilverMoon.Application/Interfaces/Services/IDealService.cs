using SilverMoon.Application.Contracts;

namespace SilverMoon.Application.Interfaces.Services;

public interface IDealService
{
    Task<DealListResponse> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<DealAnalyticsResponse> GetAnalyticsAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Sells, reserves or barters a free unit.</summary>
    Task<DealResponse> AddAsync(Guid unitId, DealRequest request, CancellationToken cancellationToken = default);

    Task<DealResponse> UpdateAsync(Guid id, DealRequest request, CancellationToken cancellationToken = default);

    /// <summary>Changes the bank, utility and VAT figures of a deal.</summary>
    Task<DealResponse> UpdateAccountingAsync(Guid id, DealAccountingRequest request, CancellationToken cancellationToken = default);

    /// <summary>Deletes a deal with its payments; the unit is free again.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<DealResponse> AddPaymentAsync(Guid dealId, PaymentRequest request, CancellationToken cancellationToken = default);

    Task<DealResponse> UpdatePaymentAsync(Guid paymentId, PaymentRequest request, CancellationToken cancellationToken = default);

    Task DeletePaymentAsync(Guid paymentId, CancellationToken cancellationToken = default);
}
