namespace Queasy.Domain.Quizzes;

/// <summary>Limits a playable quiz must respect. Also used to validate quiz editing input.</summary>
public static class QuizRules
{
    public const int MinOptions = 2;
    public const int MaxOptions = 4;

    public static readonly TimeSpan MinTimeLimit = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan MaxTimeLimit = TimeSpan.FromSeconds(60);
}
