namespace Queasy.Domain.Quizzes;

/// <summary>A question as the host edits and stores it.</summary>
public sealed class QuizQuestion
{
    public QuizQuestion(string text, List<string> options, int correctOptionIndex, int timeLimitSeconds)
    {
        Text = text;
        Options = options;
        CorrectOptionIndex = correctOptionIndex;
        TimeLimitSeconds = timeLimitSeconds;
    }

    public string Text { get; private set; }

    public List<string> Options { get; private set; }

    public int CorrectOptionIndex { get; private set; }

    public int TimeLimitSeconds { get; private set; }

    internal QuestionSnapshot ToSnapshot() =>
        new(Text, Options, CorrectOptionIndex, TimeSpan.FromSeconds(TimeLimitSeconds));
}
