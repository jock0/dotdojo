using DotDojo.Common.Infrastructure.Configuration;
using DotDojo.Modules.Diffusion.Application.Abstractions.Data;
using DotDojo.Modules.Diffusion.Application.Abstractions.Publishing;
using DotDojo.Modules.Diffusion.Domain.Posts;
using DotDojo.Modules.Diffusion.Infrastructure.Database;
using DotDojo.Modules.Diffusion.Infrastructure.LinkedIn;
using DotDojo.Modules.Diffusion.Infrastructure.Posts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DotDojo.Modules.Diffusion.Infrastructure;

/// <summary>
/// Posts the question of the day on LinkedIn twice a week, once per day (a unique index), or rehearses it in a dry
/// run. The image comes from the host, through <c>IQuestionOfTheDayCardSource</c>: Diffusion references no other
/// module and not the user interface.
/// </summary>
public static class DiffusionModule
{
    public static IServiceCollection AddDiffusionModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddInfrastructure(configuration);

        services.AddOptions<LinkedInOptions>()
            .Bind(configuration.GetSection(LinkedInOptions.Section))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<LinkedInOptions>, LinkedInOptionsValidator>();

        services.AddScoped<IDryRunPublisher, DryRunPublisher>();

        services.ConfigureOptions<ConfigurePublishQuestionOfTheDayJob>();

        return services;
    }

    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string databaseConnectionString = configuration.GetConnectionStringOrThrow("Database");

        services.AddDbContext<DiffusionDbContext>(options =>
            options
                .UseSqlServer(
                    databaseConnectionString,
                    sqlServerOptions => sqlServerOptions
                        .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Diffusion))
                .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<DiffusionDbContext>());

        services.AddScoped<IDiffusionPostRepository, DiffusionPostRepository>();
    }
}
