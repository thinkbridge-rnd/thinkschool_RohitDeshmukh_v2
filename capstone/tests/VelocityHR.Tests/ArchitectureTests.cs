using System.Reflection;
using NetArchTest.Rules;
using VelocityHR.Hiring;
using VelocityHR.Jobs;
using VelocityHR.Notifications;

namespace VelocityHR.Tests;

/// <summary>Keeps the modules apart, as the design says.</summary>
public class ArchitectureTests
{
    private static readonly Assembly[] Modules =
        [typeof(JobsModule).Assembly, typeof(HiringModule).Assembly, typeof(NotificationsModule).Assembly];

    [Fact]
    public void AModule_DoesNotUseAnotherModule()
    {
        foreach (var module in Modules)
        {
            var others = Modules.Where(m => m != module).Select(m => m.GetName().Name).ToArray();

            var result = Types.InAssembly(module).ShouldNot().HaveDependencyOnAny(others).GetResult();

            (result.FailingTypeNames ?? []).Should().BeEmpty();
        }
    }
}
