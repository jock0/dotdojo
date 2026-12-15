using DotDojo.Modules.Diffusion.Domain.Posts;
using DotDojo.Modules.Diffusion.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Diffusion.Infrastructure.Posts;

internal sealed class DiffusionPostRepository(DiffusionDbContext context) : IDiffusionPostRepository
{
    public async Task<DiffusionPost?> GetAsync(
        DateOnly questionDay,
        string channel,
        CancellationToken cancellationToken = default) =>
        await context.Posts.SingleOrDefaultAsync(p => p.QuestionDay == questionDay && p.Channel == channel, cancellationToken);

    public void Add(DiffusionPost post)
    {
        context.Posts.Add(post);
    }

    // UPDATE ... WHERE status = 'DryRun': SQL Server applies it to one run only; the other sees no row left to take.
    public async Task<bool> TryResumeDryRunAsync(
        DateOnly questionDay,
        string channel,
        DateTime utcNow,
        CancellationToken cancellationToken = default) =>
        await context.Posts
            .Where(p => p.QuestionDay == questionDay && p.Channel == channel && p.Status == PostStatus.DryRun)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(p => p.Status, PostStatus.Planned)
                    .SetProperty(p => p.UpdatedOnUtc, utcNow),
                cancellationToken) == 1;
}
