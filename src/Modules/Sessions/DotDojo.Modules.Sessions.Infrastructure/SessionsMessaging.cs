using System.Reflection;
using DotDojo.Common.Infrastructure.Messaging;
using DotDojo.Modules.Sessions.Infrastructure.Database;

namespace DotDojo.Modules.Sessions.Infrastructure;

/// <summary>The Sessions module as seen by the shared outbox and inbox.</summary>
internal sealed class SessionsMessaging : IModuleMessaging
{
    public static string Name => "Sessions";

    public static string Schema => Schemas.Sessions;

    public static Assembly ApplicationAssembly => Application.AssemblyReference.Assembly;

    public static Assembly PresentationAssembly => Presentation.AssemblyReference.Assembly;
}
