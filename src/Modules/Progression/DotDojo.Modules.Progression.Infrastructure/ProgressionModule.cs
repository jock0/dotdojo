using DotDojo.Common.Infrastructure.Configuration;
using DotDojo.Common.Infrastructure.Inbox;
using DotDojo.Common.Infrastructure.Messaging;
using DotDojo.Common.Infrastructure.Outbox;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Modules.Progression.Application.Abstractions.Data;
using DotDojo.Modules.Progression.Domain.Answers;
using DotDojo.Modules.Progression.Domain.Grades;
using DotDojo.Modules.Progression.Domain.Katas;
using DotDojo.Modules.Progression.Domain.Questions;
using DotDojo.Modules.Progression.Infrastructure.Answers;
using DotDojo.Modules.Progression.Infrastructure.Database;
using DotDojo.Modules.Progression.Infrastructure.Grades;
using DotDojo.Modules.Progression.Infrastructure.Katas;
using DotDojo.Modules.Progression.Infrastructure.Questions;
using DotDojo.Modules.Questions.IntegrationEvents;
using DotDojo.Modules.Sessions.IntegrationEvents;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Modules.Progression.Infrastructure;

/// <summary>Scores per theme, questions to review, readiness score, then belts (V1).</summary>
public static class ProgressionModule
{
    public static IServiceCollection AddProgressionModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddModuleMessaging<ProgressionMessaging>(configuration);

        services.AddInfrastructure(configuration);

        services.AddEndpoints(Presentation.AssemblyReference.Assembly);

        return services;
    }

    /// <summary>The integration events of other modules that Progression stores in its inbox.</summary>
    public static void ConfigureConsumers(IRegistrationConfigurator registrationConfigurator)
    {
        registrationConfigurator.AddConsumer<IntegrationEventConsumer<ProgressionMessaging, QuestionAnsweredIntegrationEvent>>();
        registrationConfigurator.AddConsumer<IntegrationEventConsumer<ProgressionMessaging, QuizCompletedIntegrationEvent>>();
        registrationConfigurator.AddConsumer<IntegrationEventConsumer<ProgressionMessaging, GradeExamCompletedIntegrationEvent>>();

        // Sessions consumes the same two events: one process, so MassTransit puts both consumers on the same endpoint
        // and each of them receives every message (ProgressionFlowTests.Bank_Should_ReachSessionsAndProgression).
        registrationConfigurator.AddConsumer<IntegrationEventConsumer<ProgressionMessaging, QuestionPublishedIntegrationEvent>>();
        registrationConfigurator.AddConsumer<IntegrationEventConsumer<ProgressionMessaging, QuestionRetiredIntegrationEvent>>();
    }

    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string databaseConnectionString = configuration.GetConnectionStringOrThrow("Database");

        services.AddDbContext<ProgressionDbContext>((sp, options) =>
            options
                .UseSqlServer(
                    databaseConnectionString,
                    sqlServerOptions => sqlServerOptions
                        .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Progression))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>()));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ProgressionDbContext>());

        services.AddScoped<ILearnerAnswerRepository, LearnerAnswerRepository>();
        services.AddScoped<ICompletedKataRepository, CompletedKataRepository>();
        services.AddScoped<IProgressionQuestionRepository, ProgressionQuestionRepository>();
        services.AddScoped<IGradeResultRepository, GradeResultRepository>();
    }
}
