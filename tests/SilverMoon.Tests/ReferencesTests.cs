using System.Reflection;
using SilverMoon.Application.Contracts;
using SilverMoon.Domain.Activity;

namespace SilverMoon.Tests;

public class ReferencesTests
{
    [Fact]
    public void Domain_And_Application_UseNothingButTheFramework()
    {
        var foreign = new[] { typeof(FieldChange).Assembly, typeof(ExpenseResponse).Assembly }
            .SelectMany(a => a.GetReferencedAssemblies().Select(r => $"{a.GetName().Name} -> {r.Name}"))
            .Where(r => !r.Contains("-> System", StringComparison.Ordinal) && !r.EndsWith("-> SilverMoon.Domain", StringComparison.Ordinal))
            .ToArray();

        Assert.Empty(foreign);
    }

    [Fact]
    public void Domain_KnowsNothingAboutTheOtherProjects()
    {
        var references = typeof(FieldChange).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(references, r => r.Name!.StartsWith("SilverMoon", StringComparison.Ordinal));
    }
}
