namespace Queasy.Domain.Quizzes;

/// <summary>A question as it is played: frozen when the game starts.</summary>
public sealed class QuestionSnapshot
{
    public QuestionSnapshot(string text, IReadOnlyList<string> options, int correctOptionIndex, TimeSpan timeLimit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentNullException.ThrowIfNull(options);

        if (options.Count is < QuizRules.MinOptions or > QuizRules.MaxOptions)
        {
            throw new ArgumentException(
                $"A question needs {QuizRules.MinOptions}-{QuizRules.MaxOptions} options, got {options.Count}.",
                nameof(options));
        }

        if (options.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("Options cannot be blank.", nameof(options));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(correctOptionIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(correctOptionIndex, options.Count);
        ArgumentOutOfRangeException.ThrowIfLessThan(timeLimit, QuizRules.MinTimeLimit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(timeLimit, QuizRules.MaxTimeLimit);

        Text = text;
        Options = [.. options];
        CorrectOptionIndex = correctOptionIndex;
        TimeLimit = timeLimit;
    }

    public string Text { get; }

    public IReadOnlyList<string> Options { get; }

    public int CorrectOptionIndex { get; }

    public TimeSpan TimeLimit { get; }
}
