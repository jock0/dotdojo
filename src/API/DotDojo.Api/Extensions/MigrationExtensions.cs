using DotDojo.Modules.Diffusion.Infrastructure.Database;
using DotDojo.Modules.Progression.Infrastructure.Database;
using DotDojo.Modules.Questions.Infrastructure.Database;
using DotDojo.Modules.Sessions.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Api.Extensions;

internal static class MigrationExtensions
{
    public static void ApplyMigrations(this IApplicationBuilder app)
    {
        using IServiceScope scope = app.ApplicationServices.CreateScope();

        ApplyMigration<QuestionsDbContext>(scope);
        ApplyMigration<SessionsDbContext>(scope);
        ApplyMigration<ProgressionDbContext>(scope);
        ApplyMigration<DiffusionDbContext>(scope);
    }

    private static void ApplyMigration<TDbContext>(IServiceScope scope)
        where TDbContext : DbContext
    {
        using TDbContext context = scope.ServiceProvider.GetRequiredService<TDbContext>();

        context.Database.Migrate();
    }
}
