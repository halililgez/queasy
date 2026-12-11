using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Queasy.Domain.Quizzes;
using Queasy.Infrastructure.Identity;

namespace Queasy.Infrastructure.Persistence.Configurations;

internal sealed class GameRecordConfiguration : IEntityTypeConfiguration<GameRecord>
{
    public void Configure(EntityTypeBuilder<GameRecord> builder)
    {
        builder.ToTable("Games");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();
        builder.Property(g => g.QuizTitle).HasMaxLength(QuizRules.MaxTitleLength).IsRequired();

        builder.HasOne<HostUser>()
            .WithMany()
            .HasForeignKey(g => g.HostId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(g => new { g.HostId, g.FinishedAt });

        builder.OwnsMany(g => g.Standings, standings => standings.ToJson());
        builder.OwnsMany(g => g.Questions, questions => questions.ToJson());
    }
}
