using DotDojo.Common.Infrastructure.Configuration;
using DotDojo.Common.Infrastructure.Messaging;
using DotDojo.Common.Infrastructure.Outbox;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Modules.Questions.Application.Abstractions.Data;
using DotDojo.Modules.Questions.Domain.Answers;
using DotDojo.Modules.Questions.Infrastructure.Answers;
using DotDojo.Modules.Questions.Presentation.Widget;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Modules.Questions.Domain.Questions;
using DotDojo.Modules.Questions.Domain.Themes;
using DotDojo.Modules.Questions.Infrastructure.Database;
using DotDojo.Modules.Questions.Infrastructure.Import;
using DotDojo.Modules.Questions.Infrastructure.Questions;
using DotDojo.Modules.Questions.Infrastructure.Themes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Modules.Questions.Infrastructure;

public static class QuestionsModule
{
    public static IServiceCollection AddQuestionsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddModuleMessaging<QuestionsMessaging>(configuration);

        services.AddInfrastructure(configuration);

        services.AddEndpoints(Presentation.AssemblyReference.Assembly);

        // The sites allowed to show the widget: the same list as the CORS of the host, read to name the source of an answer.
        services.Configure<WidgetOptions>(configuration.GetSection(WidgetOptions.Section));

        return services;
    }

    private static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string databaseConnectionString = configuration.GetConnectionStringOrThrow("Database");

        services.AddDbContext<QuestionsDbContext>((sp, options) =>
            options
                .UseSqlServer(
                    databaseConnectionString,
                    sqlServerOptions => sqlServerOptions
                        .MigrationsHistoryTable(HistoryRepository.DefaultTableName, Schemas.Questions))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(sp.GetRequiredService<InsertOutboxMessagesInterceptor>()));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<QuestionsDbContext>());

        services.AddScoped<IQuestionRepository, QuestionRepository>();
        services.AddScoped<IDailyAnswerCountRepository, DailyAnswerCountRepository>();
        services.AddScoped<IThemeRepository, ThemeRepository>();
        services.AddSingleton<IQuestionContentSource, JsonQuestionContentSource>();
    }
}
