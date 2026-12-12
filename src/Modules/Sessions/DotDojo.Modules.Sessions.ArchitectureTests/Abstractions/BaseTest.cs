using System.Reflection;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Infrastructure;

namespace DotDojo.Modules.Sessions.ArchitectureTests.Abstractions;

public abstract class BaseTest
{
    protected static readonly Assembly ApplicationAssembly = typeof(Sessions.Application.AssemblyReference).Assembly;

    protected static readonly Assembly DomainAssembly = typeof(QuizSession).Assembly;

    protected static readonly Assembly InfrastructureAssembly = typeof(SessionsModule).Assembly;

    protected static readonly Assembly PresentationAssembly = typeof(Sessions.Presentation.AssemblyReference).Assembly;
}
