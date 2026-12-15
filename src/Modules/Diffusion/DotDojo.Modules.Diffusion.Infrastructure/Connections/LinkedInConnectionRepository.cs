using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Diffusion.Infrastructure.Connections;

internal sealed class LinkedInConnectionRepository(DiffusionDbContext context) : ILinkedInConnectionRepository
{
    public async Task<LinkedInConnection?> GetAsync(string channel, CancellationToken cancellationToken = default) =>
        await context.Connections.SingleOrDefaultAsync(c => c.Channel == channel, cancellationToken);

    public void Add(LinkedInConnection connection)
    {
        context.Connections.Add(connection);
    }
}
