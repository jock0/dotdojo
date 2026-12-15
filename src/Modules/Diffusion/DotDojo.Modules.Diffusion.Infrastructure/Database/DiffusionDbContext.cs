using DotDojo.Modules.Diffusion.Application.Abstractions.Data;
using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Domain.Posts;
using DotDojo.Modules.Diffusion.Infrastructure.Connections;
using DotDojo.Modules.Diffusion.Infrastructure.Posts;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Diffusion.Infrastructure.Database;

/// <summary>
/// Write side of Diffusion: the posts of the question of the day, the LinkedIn connection (its token encrypted) and the
/// Data Protection keys that encrypt it. No outbox: the module raises no event.
/// </summary>
public sealed class DiffusionDbContext(DbContextOptions<DiffusionDbContext> options)
    : DbContext(options), IUnitOfWork, IDataProtectionKeyContext
{
    // SQL Server: « Cannot insert duplicate key row » (unique index) and « Violation of UNIQUE KEY constraint ».
    private const int DuplicateKeyRow = 2601;
    private const int DuplicateKeyConstraint = 2627;

    /// <summary>The keys of the Diffusion key ring (<c>diffusion.data_protection_keys</c>), read by Data Protection.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; }

    internal DbSet<DiffusionPost> Posts { get; set; }

    internal DbSet<LinkedInConnection> Connections { get; set; }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: DuplicateKeyRow or DuplicateKeyConstraint })
        {
            throw new PostAlreadyExistsException("Another run already reserved this day on this channel.", exception);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Diffusion);

        modelBuilder.ApplyConfiguration(new DiffusionPostConfiguration());
        modelBuilder.ApplyConfiguration(new LinkedInConnectionConfiguration());
        modelBuilder.Entity<DataProtectionKey>().ToTable("data_protection_keys");
    }
}
