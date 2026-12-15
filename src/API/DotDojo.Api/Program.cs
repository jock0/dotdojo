using System.Reflection;
using DotDojo.Api.Extensions;
using DotDojo.Api.Middleware;
using DotDojo.Api.Web;
using DotDojo.Common.Application;
using DotDojo.Common.Infrastructure;
using DotDojo.Common.Infrastructure.Configuration;
using DotDojo.Common.Infrastructure.EventBus;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.Modules.Progression.Infrastructure;
using DotDojo.Modules.Questions.Infrastructure;
using DotDojo.Modules.Sessions.Infrastructure;
using DotDojo.Web;
using DotDojo.Web.Api;
using DotDojo.Web.Browser;
using DotDojo.Web.QuestionImage;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfig) => loggerConfig.ReadFrom.Configuration(context.Configuration));

builder.Configuration.AddModuleConfiguration(["questions", "sessions", "progression"]);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddOpenApi();

Assembly[] moduleApplicationAssemblies = [
    DotDojo.Modules.Questions.Application.AssemblyReference.Assembly,
    DotDojo.Modules.Sessions.Application.AssemblyReference.Assembly,
    DotDojo.Modules.Progression.Application.AssemblyReference.Assembly];

builder.Services.AddApplication(moduleApplicationAssemblies);

string databaseConnectionString = builder.Configuration.GetConnectionStringOrThrow("Database");

MessagingOptions messaging =
    builder.Configuration.GetSection(MessagingOptions.SectionName).Get<MessagingOptions>() ?? new MessagingOptions();

builder.Services.AddInfrastructure(
    [SessionsModule.ConfigureConsumers, ProgressionModule.ConfigureConsumers],
    databaseConnectionString,
    messaging);

builder.Services.AddHealthChecks()
    .AddSqlServer(databaseConnectionString);

builder.Services.AddQuestionsModule(builder.Configuration);

builder.Services.AddSessionsModule(builder.Configuration);

builder.Services.AddProgressionModule(builder.Configuration);

// User interface: static rendering for public pages, Interactive Server for katas and progress.
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

builder.Services.AddPublicWidgetPolicies(builder.Configuration);
builder.Services.AddDojoWeb(builder.Configuration);
builder.Services.AddScoped<IDojoApi, DojoApiAdapter>();

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Development only. Production runs the migrate-database verb before starting the site.
    app.ApplyMigrations();
}

// Deployment: the same image applies the migrations of every module schema, then stops (README, Déployer).
if (args is ["migrate-database"])
{
    app.ApplyMigrations();
    return 0;
}

if (QuestionCommandLine.IsRequested(args))
{
    return await QuestionCommandLine.RunAsync(app, args);
}

app.MapHealthChecks("health", new HealthCheckOptions
{
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.UseSerilogRequestLogging();

app.UseExceptionHandler();

// An unknown address gets the not-found page of the site, still with status 404.
app.UseNotFoundPage();

app.UseContentSecurityPolicy();

app.UsePublicWidgetPolicies();

// The root address, reached from outside the site, follows the language last chosen in the header (dotdojo.lang).
app.UseLanguageChoice();

app.UseAntiforgery();

app.MapStaticAssets();

// The HTTP API lives under /api; the pages of the user interface take the other paths.
app.MapEndpoints(app.MapGroup("api"));

// The colour theme, the mode and the language chosen in the header, each kept a year in a cookie (no script: the CSP).
app.MapThemeChoice();
app.MapModeChoice();
app.MapLanguageChoice();

// The image of the question of the day for LinkedIn posts (ADR 0013): drawing costs, so calls are limited per address.
app.MapQuestionOfTheDayImage().RequireRateLimiting(EndpointPolicies.PublicWidget);

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

await app.RunAsync();

return 0;

public partial class Program;
