namespace Queasy.Domain.Quizzes;

/// <summary>
/// A host's quiz. It is always playable: every create and update is checked
/// against the same rules a game enforces, by building a snapshot of it.
/// </summary>
public sealed class Quiz
{
    private List<QuizQuestion> _questions = [];

    public Quiz(Guid ownerId, string title, IEnumerable<QuizQuestion> questions, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7(now);
        OwnerId = ownerId;
        CreatedAt = now;
        Title = title;
        Update(title, questions, now);
    }

    // Used by EF Core to materialize stored quizzes.
    private Quiz() => Title = string.Empty;

    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    public string Title { get; private set; }

    public IReadOnlyList<QuizQuestion> Questions => _questions;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void Update(string title, IEnumerable<QuizQuestion> questions, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(questions);

        var list = questions.ToList();

        // Throws if the quiz would not be playable.
        _ = new QuizSnapshot(title, [.. list.Select(q => q.ToSnapshot())]);

        Title = title;
        _questions = list;
        UpdatedAt = now;
    }

    public QuizSnapshot ToSnapshot() => new(Title, [.. _questions.Select(q => q.ToSnapshot())]);
}
