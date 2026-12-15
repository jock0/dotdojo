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
}
