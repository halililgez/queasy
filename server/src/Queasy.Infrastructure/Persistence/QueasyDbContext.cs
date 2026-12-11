using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Queasy.Domain.Quizzes;
using Queasy.Infrastructure.Identity;

namespace Queasy.Infrastructure.Persistence;

public sealed class QueasyDbContext(DbContextOptions<QueasyDbContext> options)
    : IdentityDbContext<HostUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Quiz> Quizzes => Set<Quiz>();

    internal DbSet<GameRecord> Games => Set<GameRecord>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(QueasyDbContext).Assembly);
    }
}
