using FluentValidation;
using Queasy.Domain.Quizzes;

namespace Queasy.Application.Quizzes;

/// <summary>
/// Checks quiz input against <see cref="QuizRules"/> before it reaches the domain,
/// so the host gets every problem at once, each with a stable error code.
/// </summary>
public sealed class QuizInputValidator : AbstractValidator<QuizInput>
{
    public QuizInputValidator()
    {
        RuleFor(q => q.Title)
            .NotEmpty().WithErrorCode("quiz.title_required")
            .MaximumLength(QuizRules.MaxTitleLength).WithErrorCode("quiz.title_too_long");

        RuleFor(q => q.Questions)
            .NotEmpty().WithErrorCode("quiz.questions_required")
            .Must(q => q is null || q.Count <= QuizRules.MaxQuestions).WithErrorCode("quiz.too_many_questions")
            .WithMessage($"A quiz can have at most {QuizRules.MaxQuestions} questions.");

        RuleForEach(q => q.Questions).SetValidator(new QuestionInputValidator());
    }
}

public sealed class QuestionInputValidator : AbstractValidator<QuestionInput>
{
    public QuestionInputValidator()
    {
        RuleFor(q => q.Text)
            .NotEmpty().WithErrorCode("quiz.question_text_required")
            .MaximumLength(QuizRules.MaxQuestionTextLength).WithErrorCode("quiz.question_text_too_long");

        RuleFor(q => q.Options)
            .NotNull().WithErrorCode("quiz.options_count")
            .Must(o => o is null || o.Count is >= QuizRules.MinOptions and <= QuizRules.MaxOptions)
            .WithErrorCode("quiz.options_count")
            .WithMessage($"A question needs {QuizRules.MinOptions}-{QuizRules.MaxOptions} options.");

        RuleForEach(q => q.Options)
            .NotEmpty().WithErrorCode("quiz.option_required")
            .MaximumLength(QuizRules.MaxOptionLength).WithErrorCode("quiz.option_too_long");

        RuleFor(q => q.CorrectOptionIndex)
            .Must((q, index) => q.Options is null || (index >= 0 && index < q.Options.Count))
            .WithErrorCode("quiz.correct_option_invalid")
            .WithMessage("The correct option must be one of the options.");

        RuleFor(q => q.TimeLimitSeconds)
            .InclusiveBetween(QuizRules.MinTimeLimitSeconds, QuizRules.MaxTimeLimitSeconds)
            .WithErrorCode("quiz.time_limit_out_of_range");
    }
}
