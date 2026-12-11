using Queasy.Domain.Quizzes;

namespace Queasy.Application.Quizzes;

public interface IQuizRepository
{
    Task<IReadOnlyList<Quiz>> ListByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<Quiz?> FindAsync(Guid id, CancellationToken cancellationToken);

    void Add(Quiz quiz);

    void Remove(Quiz quiz);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
