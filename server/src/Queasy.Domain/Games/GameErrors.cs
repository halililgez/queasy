using Queasy.Domain.Common;

namespace Queasy.Domain.Games;

/// <summary>Expected rule violations of a game. Codes are part of the client contract.</summary>
public static class GameErrors
{
    public static DomainError WrongPhase(GamePhase actual, string action) =>
        new("game.wrong_phase", $"Cannot {action} while the game is in the {actual} phase.");

    public static readonly DomainError NoPlayers =
        new("game.no_players", "At least one player must join before the game starts.");

    public static readonly DomainError NicknameInvalid =
        new("game.nickname_invalid",
            $"Nicknames must be {GameRules.MinNicknameLength}-{GameRules.MaxNicknameLength} characters.");

    public static readonly DomainError NicknameTaken =
        new("game.nickname_taken", "Another player already uses this nickname.");

    public static readonly DomainError PlayerNotFound =
        new("game.player_not_found", "The player is not part of this game.");

    public static readonly DomainError OptionOutOfRange =
        new("game.option_out_of_range", "The chosen option does not exist.");

    public static readonly DomainError AnswerTooLate =
        new("game.answer_too_late", "The time for this question is up.");

    public static readonly DomainError AlreadyAnswered =
        new("game.already_answered", "The player has already answered this question.");

    public static readonly DomainError QuestionStillOpen =
        new("game.question_still_open", "The question is still open: time is not up and not everyone has answered.");
}
