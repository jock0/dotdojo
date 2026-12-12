using System.Reflection;
using DotDojo.Common.Application.Behaviors;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Common.Application;

/// <summary>
/// Branche les cas d'usage de tous les modules dans MediatR, avec la capture des exceptions, le journal des requêtes et
/// la validation des commandes.
/// </summary>
public static class ApplicationConfiguration
{
    /// <summary>Enregistre MediatR, ses comportements et les validateurs des assemblies de modules données.</summary>
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        Assembly[] moduleAssemblies)
    {
        services.AddMediatR(config =>
        {
            config.RegisterServicesFromAssemblies(moduleAssemblies);

            config.AddOpenBehavior(typeof(ExceptionHandlingPipelineBehavior<,>));
            config.AddOpenBehavior(typeof(RequestLoggingPipelineBehavior<,>));
            config.AddOpenBehavior(typeof(ValidationPipelineBehavior<,>));
        });

        services.AddValidatorsFromAssemblies(moduleAssemblies, includeInternalTypes: true);

        return services;
    }
}
