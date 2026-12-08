using Dgroup.Application.Interfaces;
using Dgroup.Domain.Common;
using Dgroup.Domain.Projects;

namespace Dgroup.Application.Services;

internal static class RatesLookup
{
    public static async Task<UsdRates> ForAsync(this IExchangeRateStore rates, Project project, CancellationToken cancellationToken)
    {
        return new UsdRates(await rates.GetAllAsync(cancellationToken), project.UsdRate);
    }
}
