using System.Reflection;
using DotDojo.Common.Infrastructure.Messaging;
using DotDojo.Modules.Progression.Infrastructure.Database;

namespace DotDojo.Modules.Progression.Infrastructure;

/// <summary>The Progression module as seen by the shared outbox and inbox.</summary>
internal sealed class ProgressionMessaging : IModuleMessaging
{
    public static string Name => "Progression";

    public static string Schema => Schemas.Progression;

    public static Assembly ApplicationAssembly => Application.AssemblyReference.Assembly;

    public static Assembly PresentationAssembly => Presentation.AssemblyReference.Assembly;
}
