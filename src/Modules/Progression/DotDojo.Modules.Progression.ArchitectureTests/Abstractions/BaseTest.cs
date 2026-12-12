using System.Reflection;
using DotDojo.Modules.Progression.Domain.Answers;
using DotDojo.Modules.Progression.Infrastructure;

namespace DotDojo.Modules.Progression.ArchitectureTests.Abstractions;

public abstract class BaseTest
{
    protected static readonly Assembly ApplicationAssembly = typeof(Progression.Application.AssemblyReference).Assembly;

    protected static readonly Assembly DomainAssembly = typeof(LearnerAnswer).Assembly;

    protected static readonly Assembly InfrastructureAssembly = typeof(ProgressionModule).Assembly;

    protected static readonly Assembly PresentationAssembly = typeof(Progression.Presentation.AssemblyReference).Assembly;
}
