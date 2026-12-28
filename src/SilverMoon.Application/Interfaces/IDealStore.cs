using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Interfaces;

/// <summary>Deals always come with their unit and payments.</summary>
public interface IDealStore
{
    /// <summary>The project's deals not deleted, by the unit's type and number.</summary>
    Task<IReadOnlyList<Deal>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<Deal?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Deal?> FindByUnitAsync(Guid unitId, CancellationToken cancellationToken = default);

    /// <summary>The payment with its deal.</summary>
    Task<Payment?> FindPaymentAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(Deal deal);

    void Add(Payment payment);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
