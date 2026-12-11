using Queasy.Domain.Common;
using Queasy.Domain.Quizzes;

namespace Queasy.Application.Quizzes;

/// <summary>
/// Quiz use cases for a host. Input is expected to be validated already
/// (<see cref="QuizInputValidator"/>); this class owns the ownership rule.
/// </summary>
public sealed class QuizService(IQuizRepository quizzes, TimeProvider clock)
{
    public async Task<IReadOnlyList<QuizSummary>> ListAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var owned = await quizzes.ListByOwnerAsync(ownerId, cancellationToken);

        return [.. owned
            .OrderByDescending(q => q.UpdatedAt)
            .Select(q => new QuizSummary(q.Id, q.Title, q.Questions.Count, q.UpdatedAt))];
    }

    public async Task<Result<QuizDetails>> GetAsync(Guid ownerId, Guid quizId, CancellationToken cancellationToken)
    {
        var quiz = await FindOwnedAsync(ownerId, quizId, cancellationToken);

        return quiz is null ? QuizErrors.NotFound : ToDetails(quiz);
    }

    public async Task<QuizDetails> CreateAsync(Guid ownerId, QuizInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);

        var quiz = new Quiz(ownerId, input.Title.Trim(), ToQuestions(input), clock.GetUtcNow());
        quizzes.Add(quiz);
        await quizzes.SaveChangesAsync(cancellationToken);

        return ToDetails(quiz);
    }

    public async Task<Result<QuizDetails>> UpdateAsync(
        Guid ownerId, Guid quizId, QuizInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);

        var quiz = await FindOwnedAsync(ownerId, quizId, cancellationToken);
        if (quiz is null)
        {
            return QuizErrors.NotFound;
        }

        quiz.Update(input.Title.Trim(), ToQuestions(input), clock.GetUtcNow());
        await quizzes.SaveChangesAsync(cancellationToken);

        return ToDetails(quiz);
    }

    public async Task<Result> DeleteAsync(Guid ownerId, Guid quizId, CancellationToken cancellationToken)
    {
        var quiz = await FindOwnedAsync(ownerId, quizId, cancellationToken);
        if (quiz is null)
        {
            return QuizErrors.NotFound;
        }

        quizzes.Remove(quiz);
        await quizzes.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private async Task<Quiz?> FindOwnedAsync(Guid ownerId, Guid quizId, CancellationToken cancellationToken)
    {
        var quiz = await quizzes.FindAsync(quizId, cancellationToken);

        return quiz?.OwnerId == ownerId ? quiz : null;
    }

    private static IEnumerable<QuizQuestion> ToQuestions(QuizInput input) =>
        input.Questions.Select(q => new QuizQuestion(
            q.Text.Trim(),
            [.. q.Options.Select(o => o.Trim())],
            q.CorrectOptionIndex,
            q.TimeLimitSeconds));

    private static QuizDetails ToDetails(Quiz quiz) => new(
        quiz.Id,
        quiz.Title,
        [.. quiz.Questions.Select(q => new QuestionInput(q.Text, q.Options, q.CorrectOptionIndex, q.TimeLimitSeconds))],
        quiz.CreatedAt,
        quiz.UpdatedAt);
}
