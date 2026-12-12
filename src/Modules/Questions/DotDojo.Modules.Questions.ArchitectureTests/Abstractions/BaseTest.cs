using System.Reflection;
using DotDojo.Modules.Questions.Domain.Questions;
using DotDojo.Modules.Questions.Infrastructure;

namespace DotDojo.Modules.Questions.ArchitectureTests.Abstractions;

public abstract class BaseTest
{
    protected static readonly Assembly ApplicationAssembly = typeof(Questions.Application.AssemblyReference).Assembly;

    protected static readonly Assembly DomainAssembly = typeof(Question).Assembly;

    protected static readonly Assembly InfrastructureAssembly = typeof(QuestionsModule).Assembly;

    protected static readonly Assembly PresentationAssembly = typeof(Questions.Presentation.AssemblyReference).Assembly;
}
