using BuildMore.Application.Interfaces;
using BuildMore.Domain.Common;
using BuildMore.Domain.Projects;

namespace BuildMore.Application.Services;

internal static class RatesLookup
{
    public static async Task<UsdRates> ForAsync(this IExchangeRateStore rates, Project project, CancellationToken cancellationToken)
    {
        return new UsdRates(await rates.GetAllAsync(cancellationToken), project.UsdRate);
    }
}
