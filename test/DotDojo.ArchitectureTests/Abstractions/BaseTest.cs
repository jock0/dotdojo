using System.Reflection;
using DotDojo.Modules.Diffusion.Infrastructure;
using DotDojo.Modules.Progression.Infrastructure;
using DotDojo.Modules.Questions.Infrastructure;
using DotDojo.Modules.Sessions.Infrastructure;

namespace DotDojo.ArchitectureTests.Abstractions;

public abstract class BaseTest
{
    /// <summary>The layers another module may never depend on. IntegrationEvents is deliberately absent.</summary>
    protected static readonly string[] InternalLayers = ["Domain", "Application", "Infrastructure", "Presentation"];

    /// <summary>Every module, with the assemblies that make it up (its IntegrationEvents included).</summary>
    protected static readonly IReadOnlyDictionary<string, Assembly[]> Modules = new Dictionary<string, Assembly[]>
    {
        ["Questions"] =
        [
            typeof(DotDojo.Modules.Questions.Domain.Questions.Question).Assembly,
            DotDojo.Modules.Questions.Application.AssemblyReference.Assembly,
            DotDojo.Modules.Questions.Presentation.AssemblyReference.Assembly,
            typeof(DotDojo.Modules.Questions.IntegrationEvents.QuestionPublishedIntegrationEvent).Assembly,
            typeof(QuestionsModule).Assembly
        ],
        ["Sessions"] =
        [
            DotDojo.Modules.Sessions.Domain.AssemblyReference.Assembly,
            DotDojo.Modules.Sessions.Application.AssemblyReference.Assembly,
            DotDojo.Modules.Sessions.Presentation.AssemblyReference.Assembly,
            DotDojo.Modules.Sessions.IntegrationEvents.AssemblyReference.Assembly,
            typeof(SessionsModule).Assembly
        ],
        ["Progression"] =
        [
            DotDojo.Modules.Progression.Domain.AssemblyReference.Assembly,
            DotDojo.Modules.Progression.Application.AssemblyReference.Assembly,
            DotDojo.Modules.Progression.Presentation.AssemblyReference.Assembly,
            DotDojo.Modules.Progression.IntegrationEvents.AssemblyReference.Assembly,
            typeof(ProgressionModule).Assembly
        ],
        ["Diffusion"] =
        [
            DotDojo.Modules.Diffusion.Domain.AssemblyReference.Assembly,
            DotDojo.Modules.Diffusion.Application.AssemblyReference.Assembly,
            DotDojo.Modules.Diffusion.Presentation.AssemblyReference.Assembly,
            DotDojo.Modules.Diffusion.IntegrationEvents.AssemblyReference.Assembly,
            typeof(DiffusionModule).Assembly
        ]
    };

    protected static string[] InternalNamespacesOf(string module) =>
        [.. InternalLayers.Select(layer => $"DotDojo.Modules.{module}.{layer}")];
}
