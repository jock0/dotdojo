using FluentAssertions;
using NetArchTest.Rules;

namespace DotDojo.Modules.Progression.ArchitectureTests.Abstractions;

internal static class TestResultExtensions
{
    internal static void ShouldBeSuccessful(this TestResult testResult)
    {
        IEnumerable<string> failingTypes = testResult.FailingTypeNames ?? [];

        testResult.IsSuccessful.Should().BeTrue(
            "these types break the rule: {0}",
            string.Join(", ", failingTypes));
    }
}
