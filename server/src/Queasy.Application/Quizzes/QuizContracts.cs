namespace Queasy.Application.Quizzes;

/// <summary>What a host sends to create or replace a quiz.</summary>
public sealed record QuizInput(string Title, IReadOnlyList<QuestionInput> Questions);

public sealed record QuestionInput(
    string Text,
    IReadOnlyList<string> Options,
    int CorrectOptionIndex,
    int TimeLimitSeconds);

public sealed record QuizSummary(Guid Id, string Title, int QuestionCount, DateTimeOffset UpdatedAt);

public sealed record QuizDetails(
    Guid Id,
    string Title,
    IReadOnlyList<QuestionInput> Questions,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
