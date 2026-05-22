using FluentValidation;
using Orientir.Application.Sessions.Commands;
using Orientir.Application.Sessions.Queries;

namespace Orientir.Application.Sessions.Validators;

internal sealed class FindTestByCodeValidator : AbstractValidator<FindTestByCodeQuery>
{
    public FindTestByCodeValidator()
    {
        RuleFor(x => x.StudentId)
            .GreaterThan(0);

        RuleFor(x => x.Code)
            .NotEmpty()
            .Length(6);
    }
}

internal sealed class StartSessionValidator : AbstractValidator<StartSessionCommand>
{
    public StartSessionValidator()
    {
        RuleFor(x => x.StudentId)
            .GreaterThan(0);

        RuleFor(x => x.TestId)
            .GreaterThan(0);
    }
}

internal sealed class GetSessionQuestionValidator : AbstractValidator<GetSessionQuestionQuery>
{
    public GetSessionQuestionValidator()
    {
        RuleFor(x => x.SessionId)
            .GreaterThan(0);

        RuleFor(x => x.StudentId)
            .GreaterThan(0);

        RuleFor(x => x.QuestionNumber)
            .GreaterThan(0);
    }
}

internal sealed class SubmitSessionAnswerValidator : AbstractValidator<SubmitSessionAnswerCommand>
{
    public SubmitSessionAnswerValidator()
    {
        RuleFor(x => x.SessionId)
            .GreaterThan(0);

        RuleFor(x => x.StudentId)
            .GreaterThan(0);

        RuleFor(x => x.QuestionNumber)
            .GreaterThan(0);

        RuleFor(x => x.AnswerOptionId)
            .GreaterThan(0);

        RuleFor(x => x.AnsweredInSec)
            .GreaterThanOrEqualTo(0m);
    }
}

internal sealed class FinishSessionValidator : AbstractValidator<FinishSessionCommand>
{
    public FinishSessionValidator()
    {
        RuleFor(x => x.SessionId)
            .GreaterThan(0);

        RuleFor(x => x.StudentId)
            .GreaterThan(0);
    }
}

internal sealed class CancelSessionValidator : AbstractValidator<CancelSessionCommand>
{
    public CancelSessionValidator()
    {
        RuleFor(x => x.SessionId)
            .GreaterThan(0);

        RuleFor(x => x.StudentId)
            .GreaterThan(0);
    }
}
