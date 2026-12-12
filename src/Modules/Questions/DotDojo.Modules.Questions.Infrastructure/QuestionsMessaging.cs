using System.Reflection;
using DotDojo.Common.Infrastructure.Messaging;
using DotDojo.Modules.Questions.Infrastructure.Database;

namespace DotDojo.Modules.Questions.Infrastructure;

/// <summary>The Questions module as seen by the shared outbox and inbox.</summary>
internal sealed class QuestionsMessaging : IModuleMessaging
{
    public static string Name => "Questions";

    public static string Schema => Schemas.Questions;

    public static Assembly ApplicationAssembly => Application.AssemblyReference.Assembly;

    public static Assembly PresentationAssembly => Presentation.AssemblyReference.Assembly;
}
