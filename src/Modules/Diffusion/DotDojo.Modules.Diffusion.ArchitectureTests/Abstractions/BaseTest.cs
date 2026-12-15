using System.Reflection;
using DotDojo.Modules.Diffusion.Infrastructure;

namespace DotDojo.Modules.Diffusion.ArchitectureTests.Abstractions;

public abstract class BaseTest
{
    protected static readonly Assembly ApplicationAssembly = Diffusion.Application.AssemblyReference.Assembly;

    protected static readonly Assembly DomainAssembly = Diffusion.Domain.AssemblyReference.Assembly;

    protected static readonly Assembly InfrastructureAssembly = typeof(DiffusionModule).Assembly;

    protected static readonly Assembly PresentationAssembly = Diffusion.Presentation.AssemblyReference.Assembly;

    protected static readonly Assembly IntegrationEventsAssembly = Diffusion.IntegrationEvents.AssemblyReference.Assembly;
}
