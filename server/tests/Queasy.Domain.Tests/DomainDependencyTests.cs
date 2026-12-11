using System.Reflection;

namespace Queasy.Domain.Tests;

public class DomainDependencyTests
{
    [Fact]
    public void Domain_references_only_the_base_class_library()
    {
        var domain = Assembly.Load("Queasy.Domain");

        var references = domain.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => name is not ("System.Runtime" or "netstandard")
                && !name.StartsWith("System.", StringComparison.Ordinal));

        Assert.Empty(references);
    }
}
