using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Queasy.Domain.Quizzes;
using Queasy.Infrastructure.Identity;

namespace Queasy.Infrastructure.Persistence.Configurations;

internal sealed class QuizConfiguration : IEntityTypeConfiguration<Quiz>
{
    public void Configure(EntityTypeBuilder<Quiz> builder)
    {
        builder.ToTable("Quizzes");
        builder.HasKey(q => q.Id);
        builder.Property(q => q.Id).ValueGeneratedNever();
        builder.Property(q => q.Title).HasMaxLength(QuizRules.MaxTitleLength).IsRequired();

        builder.HasOne<HostUser>()
            .WithMany()
            .HasForeignKey(q => q.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(q => q.OwnerId);

        // A quiz is edited and loaded as a whole, so its questions live in one jsonb column.
        builder.OwnsMany(q => q.Questions, questions =>
        {
            questions.ToJson();
            questions.Property(q => q.Text);
            questions.Property(q => q.Options);
            questions.Property(q => q.CorrectOptionIndex);
            questions.Property(q => q.TimeLimitSeconds);
        });
        builder.Navigation(q => q.Questions).HasField("_questions");
    }
}
