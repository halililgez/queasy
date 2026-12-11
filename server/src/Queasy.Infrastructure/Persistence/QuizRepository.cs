using Microsoft.EntityFrameworkCore;
using Queasy.Application.Quizzes;
using Queasy.Domain.Quizzes;

namespace Queasy.Infrastructure.Persistence;

internal sealed class QuizRepository(QueasyDbContext db) : IQuizRepository
{
    public async Task<IReadOnlyList<Quiz>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await db.Quizzes.Where(q => q.OwnerId == ownerId).ToListAsync(cancellationToken);

    public Task<Quiz?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.Quizzes.FirstOrDefaultAsync(q => q.Id == id, cancellationToken);

    public void Add(Quiz quiz) => db.Quizzes.Add(quiz);

    public void Remove(Quiz quiz) => db.Quizzes.Remove(quiz);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
