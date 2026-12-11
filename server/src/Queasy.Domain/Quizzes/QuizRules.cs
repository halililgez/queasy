namespace Queasy.Domain.Quizzes;

/// <summary>Limits a playable quiz must respect. Also used to validate quiz editing input.</summary>
public static class QuizRules
{
    public const int MaxTitleLength = 120;
    public const int MaxQuestions = 50;
    public const int MaxQuestionTextLength = 300;
    public const int MaxOptionLength = 120;

    public const int MinOptions = 2;
    public const int MaxOptions = 4;

    public const int MinTimeLimitSeconds = 5;
    public const int MaxTimeLimitSeconds = 60;

    public static readonly TimeSpan MinTimeLimit = TimeSpan.FromSeconds(MinTimeLimitSeconds);
    public static readonly TimeSpan MaxTimeLimit = TimeSpan.FromSeconds(MaxTimeLimitSeconds);
}
