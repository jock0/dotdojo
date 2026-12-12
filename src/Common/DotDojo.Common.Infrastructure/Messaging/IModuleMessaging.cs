using System.Reflection;

namespace DotDojo.Common.Infrastructure.Messaging;

/// <summary>
/// What the shared outbox and inbox need to know about a module. Each module declares one implementation
/// (for example <c>QuestionsMessaging</c>) and passes it as a type argument: the jobs, decorators and consumers
/// of this namespace are then closed over that module, with its own schema, tables and handlers.
/// </summary>
public interface IModuleMessaging
{
    /// <summary>Module name, used in logs, Quartz job names and configuration sections ("Questions").</summary>
    static abstract string Name { get; }

    /// <summary>SQL schema holding the module's outbox and inbox tables ("questions").</summary>
    static abstract string Schema { get; }

    /// <summary>Assembly holding the module's domain event handlers.</summary>
    static abstract Assembly ApplicationAssembly { get; }

    /// <summary>Assembly holding the module's integration event handlers.</summary>
    static abstract Assembly PresentationAssembly { get; }
}
