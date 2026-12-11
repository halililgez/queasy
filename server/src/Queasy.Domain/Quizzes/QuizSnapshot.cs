namespace Queasy.Domain.Quizzes;

/// <summary>
/// An immutable copy of a quiz taken when a game starts, so editing the quiz
/// afterwards never changes a game in progress.
/// </summary>
public sealed class QuizSnapshot
{
    public QuizSnapshot(string title, IReadOnlyList<QuestionSnapshot> questions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(questions);

        if (questions.Count == 0)
        {
            throw new ArgumentException("A quiz needs at least one question.", nameof(questions));
        }

        Title = title;
        Questions = [.. questions];
    }

    public string Title { get; }

    public IReadOnlyList<QuestionSnapshot> Questions { get; }
}
