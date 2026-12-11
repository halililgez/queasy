using Queasy.Domain.Common;

namespace Queasy.Application.Quizzes;

public static class QuizErrors
{
    /// <summary>Also returned for another host's quiz, so ids do not reveal what exists.</summary>
    public static readonly DomainError NotFound = new("quiz.not_found", "The quiz does not exist.");
}
