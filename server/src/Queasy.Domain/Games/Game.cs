using Queasy.Domain.Common;
using Queasy.Domain.Quizzes;

namespace Queasy.Domain.Games;

/// <summary>
/// A live game and the single owner of its rules: who may join, when answers count,
/// how they are scored and which phase may follow which.
/// </summary>
/// <remarks>
/// The game never reads a clock: every time-dependent operation receives <c>now</c>,
/// taken on the server, so timing is authoritative and tests are deterministic.
/// The class is not thread-safe; callers process one command per game at a time.
/// </remarks>
public sealed class Game
{
    private readonly List<Player> _players = [];
    private readonly List<Answer> _answers = [];

    public Game(RoomCode roomCode, QuizSnapshot quiz)
    {
        ArgumentNullException.ThrowIfNull(quiz);

        RoomCode = roomCode;
        Quiz = quiz;
    }

    public RoomCode RoomCode { get; }

    public QuizSnapshot Quiz { get; }

    public GamePhase Phase { get; private set; } = GamePhase.Lobby;

    /// <summary>Zero-based index of the current question, or -1 before the game starts.</summary>
    public int CurrentQuestionIndex { get; private set; } = -1;

    public QuestionSnapshot? CurrentQuestion =>
        CurrentQuestionIndex >= 0 ? Quiz.Questions[CurrentQuestionIndex] : null;

    public DateTimeOffset? QuestionStartedAt { get; private set; }

    public DateTimeOffset? QuestionDeadline { get; private set; }

    public bool IsLastQuestion => CurrentQuestionIndex == Quiz.Questions.Count - 1;

    public bool IsOver => Phase is GamePhase.Finished or GamePhase.Cancelled;

    public IReadOnlyList<Player> Players => _players;

    public IReadOnlyList<Answer> Answers => _answers;

    public bool HaveAllPlayersAnswered =>
        Phase == GamePhase.Question && CurrentAnswers().Count() == _players.Count;

    public Result<Player> Join(string nickname)
    {
        ArgumentNullException.ThrowIfNull(nickname);

        if (Phase != GamePhase.Lobby)
        {
            return GameErrors.WrongPhase(Phase, "join");
        }

        var trimmed = nickname.Trim();

        if (trimmed.Length is < GameRules.MinNicknameLength or > GameRules.MaxNicknameLength
            || trimmed.Any(char.IsControl))
        {
            return GameErrors.NicknameInvalid;
        }

        if (_players.Any(p => string.Equals(p.Nickname, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            return GameErrors.NicknameTaken;
        }

        var player = new Player(PlayerId.New(), trimmed);
        _players.Add(player);
        return player;
    }

    public Player? FindPlayer(PlayerId playerId) => _players.Find(p => p.Id == playerId);

    public Result Start(DateTimeOffset now)
    {
        if (Phase != GamePhase.Lobby)
        {
            return GameErrors.WrongPhase(Phase, "start the game");
        }

        if (_players.Count == 0)
        {
            return GameErrors.NoPlayers;
        }

        OpenQuestion(0, now);
        return Result.Success();
    }

    public Result<Answer> SubmitAnswer(PlayerId playerId, int optionIndex, DateTimeOffset now)
    {
        if (Phase != GamePhase.Question)
        {
            return GameErrors.WrongPhase(Phase, "answer");
        }

        if (FindPlayer(playerId) is not { } player)
        {
            return GameErrors.PlayerNotFound;
        }

        if (CurrentAnswers().Any(a => a.PlayerId == playerId))
        {
            return GameErrors.AlreadyAnswered;
        }

        if (now > QuestionDeadline)
        {
            return GameErrors.AnswerTooLate;
        }

        var question = CurrentQuestion!;

        if (optionIndex < 0 || optionIndex >= question.Options.Count)
        {
            return GameErrors.OptionOutOfRange;
        }

        var responseTime = now - QuestionStartedAt!.Value;
        var isCorrect = optionIndex == question.CorrectOptionIndex;
        var points = ScoreCalculator.Calculate(isCorrect, responseTime, question.TimeLimit);

        var answer = new Answer(playerId, CurrentQuestionIndex, optionIndex, responseTime, isCorrect, points);
        _answers.Add(answer);
        player.AddPoints(points);

        return answer;
    }

    /// <summary>Question → Reveal, once time is up or every player has answered.</summary>
    public Result CloseQuestion(DateTimeOffset now)
    {
        if (Phase != GamePhase.Question)
        {
            return GameErrors.WrongPhase(Phase, "close the question");
        }

        if (now < QuestionDeadline && !HaveAllPlayersAnswered)
        {
            return GameErrors.QuestionStillOpen;
        }

        Phase = GamePhase.Reveal;
        return Result.Success();
    }

    public Result ShowLeaderboard()
    {
        if (Phase != GamePhase.Reveal)
        {
            return GameErrors.WrongPhase(Phase, "show the leaderboard");
        }

        Phase = GamePhase.Leaderboard;
        return Result.Success();
    }

    /// <summary>Leaderboard → the next question, or Finished after the last one.</summary>
    public Result Advance(DateTimeOffset now)
    {
        if (Phase != GamePhase.Leaderboard)
        {
            return GameErrors.WrongPhase(Phase, "advance");
        }

        if (IsLastQuestion)
        {
            Phase = GamePhase.Finished;
        }
        else
        {
            OpenQuestion(CurrentQuestionIndex + 1, now);
        }

        return Result.Success();
    }

    public Result Cancel()
    {
        if (IsOver)
        {
            return GameErrors.WrongPhase(Phase, "cancel the game");
        }

        Phase = GamePhase.Cancelled;
        return Result.Success();
    }

    /// <summary>Players by score, highest first; ties share a rank and keep join order.</summary>
    public IReadOnlyList<LeaderboardEntry> GetLeaderboard()
    {
        var ordered = _players.OrderByDescending(p => p.Score).ToList();
        var entries = new List<LeaderboardEntry>(ordered.Count);

        for (var i = 0; i < ordered.Count; i++)
        {
            var rank = i > 0 && ordered[i].Score == ordered[i - 1].Score ? entries[i - 1].Rank : i + 1;
            entries.Add(new LeaderboardEntry(rank, ordered[i].Id, ordered[i].Nickname, ordered[i].Score));
        }

        return entries;
    }

    /// <summary>How many players chose each option of the current question.</summary>
    public IReadOnlyList<int> GetAnswerDistribution()
    {
        if (CurrentQuestion is not { } question)
        {
            return [];
        }

        var counts = new int[question.Options.Count];

        foreach (var answer in CurrentAnswers())
        {
            counts[answer.OptionIndex]++;
        }

        return counts;
    }

    private IEnumerable<Answer> CurrentAnswers() =>
        _answers.Where(a => a.QuestionIndex == CurrentQuestionIndex);

    private void OpenQuestion(int index, DateTimeOffset now)
    {
        CurrentQuestionIndex = index;
        QuestionStartedAt = now;
        QuestionDeadline = now + Quiz.Questions[index].TimeLimit;
        Phase = GamePhase.Question;
    }
}
