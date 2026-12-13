using DotDojo.Modules.Progression.Domain.Grades;
using DotDojo.Modules.Progression.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Progression.Infrastructure.Grades;

internal sealed class GradeResultRepository(ProgressionDbContext context) : IGradeResultRepository
{
    public async Task<bool> ExistsAsync(Guid sessionId, CancellationToken cancellationToken = default) =>
        await context.GradeResults.AnyAsync(r => r.SessionId == sessionId, cancellationToken);

    public void Insert(GradeResult result)
    {
        context.GradeResults.Add(result);
    }
}
