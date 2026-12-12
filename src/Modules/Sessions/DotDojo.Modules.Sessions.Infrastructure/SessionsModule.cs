using DotDojo.Common.Infrastructure.Configuration;
using DotDojo.Common.Infrastructure.Inbox;
using DotDojo.Common.Infrastructure.Messaging;
using DotDojo.Common.Infrastructure.Outbox;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Modules.Questions.IntegrationEvents;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;
using DotDojo.Modules.Sessions.Infrastructure.Database;
using DotDojo.Modules.Sessions.Infrastructure.Exams;
using DotDojo.Modules.Sessions.Infrastructure.Katas;
using DotDojo.Modules.Sessions.Infrastructure.Questions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Modules.Sessions.Infrastructure;

/// <summary>Draws questions, runs katas and timed exams, scores the answers.</summary>
public static class SessionsModule
{
    public static IServiceCollection AddSessionsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddModuleMessaging<SessionsMessaging>(configuration);

        services.AddInfrastructure(configuration);

        services.AddEndpoints(Presentation.AssemblyReference.Assembly);

        services.ConfigureOptions<ConfigureCloseExpiredExamsJob>();

        return services;
    }

    /// <summary>The integration events of other modules that Sessions stores in its inbox.</summary>
    public static void ConfigureConsumers(IRegistrationConfigurator registrationConfigurator)
    {
        registrationConfigurator.AddConsumer<IntegrationEventConsumer<SessionsMessaging, QuestionPublishedIntegrationEvent>>();
        registrationConfigurator.AddConsumer<IntegrationEventConsumer<SessionsMessaging, QuestionRetiredIntegrationEvent>>();
    }

    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string databaseConnectionString = configuration.GetConnectionStringOrThrow("Database");

        services.AddDbContext<SessionsDbContext>((sp, options) =>
            options
                .UseSqlServer(
                    databaseConnectionString,
                    sqlServerOptions => sqlServerOptions
                        .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Sessions))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>()));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<SessionsDbContext>());

        services.AddScoped<ISessionQuestionRepository, SessionQuestionRepository>();
        services.AddScoped<IQuizSessionRepository, QuizSessionRepository>();
    }
}
