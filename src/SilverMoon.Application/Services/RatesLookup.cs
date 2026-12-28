using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Projects;

namespace SilverMoon.Application.Services;

internal static class RatesLookup
{
    public static async Task<UsdRates> ForAsync(this IExchangeRateStore rates, Project project, CancellationToken cancellationToken)
    {
        return new UsdRates(await rates.GetAllAsync(cancellationToken), project.UsdRate);
    }
}
