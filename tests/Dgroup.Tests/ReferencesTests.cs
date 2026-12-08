using System.Reflection;
using Dgroup.Application.Contracts;
using Dgroup.Domain.Activity;

namespace Dgroup.Tests;

public class ReferencesTests
{
    [Fact]
    public void Domain_And_Application_UseNothingButTheFramework()
    {
        var foreign = new[] { typeof(FieldChange).Assembly, typeof(ExpenseResponse).Assembly }
            .SelectMany(a => a.GetReferencedAssemblies().Select(r => $"{a.GetName().Name} -> {r.Name}"))
            .Where(r => !r.Contains("-> System", StringComparison.Ordinal) && !r.EndsWith("-> Dgroup.Domain", StringComparison.Ordinal))
            .ToArray();

        Assert.Empty(foreign);
    }

    [Fact]
    public void Domain_KnowsNothingAboutTheOtherProjects()
    {
        var references = typeof(FieldChange).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(references, r => r.Name!.StartsWith("Dgroup", StringComparison.Ordinal));
    }
}
