using DotDojo.Modules.Progression.Domain.Katas;
using DotDojo.Modules.Progression.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Progression.Infrastructure.Katas;

internal sealed class CompletedKataRepository(ProgressionDbContext context) : ICompletedKataRepository
{
    public async Task<bool> ExistsAsync(Guid sessionId, CancellationToken cancellationToken = default) =>
        await context.CompletedKatas.AnyAsync(k => k.SessionId == sessionId, cancellationToken);

    public void Insert(CompletedKata kata)
    {
        context.CompletedKatas.Add(kata);
    }
}
