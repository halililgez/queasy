namespace Queasy.Domain.Games;

public sealed record Answer(
    PlayerId PlayerId,
    int QuestionIndex,
    int OptionIndex,
    TimeSpan ResponseTime,
    bool IsCorrect,
    int Points);
