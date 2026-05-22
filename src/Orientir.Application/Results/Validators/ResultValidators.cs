using FluentValidation;
using Orientir.Application.Results.DTOs;
using Orientir.Application.Results.Commands;
using Orientir.Application.Results.Queries;

namespace Orientir.Application.Results.Validators;

internal sealed class GetResultByIdQueryValidator : AbstractValidator<GetResultByIdQuery>
{
    public GetResultByIdQueryValidator()
    {
        RuleFor(x => x.SessionId).GreaterThan(0);
        RuleFor(x => x.OwnerId).GreaterThan(0);
    }
}

internal sealed class SetResultCheckedCommandValidator : AbstractValidator<SetResultCheckedCommand>
{
    public SetResultCheckedCommandValidator()
    {
        RuleFor(x => x.SessionId).GreaterThan(0);
        RuleFor(x => x.OwnerId).GreaterThan(0);
    }
}

internal sealed class GetResultsQueryValidator : AbstractValidator<GetResultsQuery>
{
    public GetResultsQueryValidator()
    {
        RuleFor(x => x.OwnerId).GreaterThan(0);

        RuleFor(x => x.Filter.AgeFrom)
            .GreaterThanOrEqualTo(0)
            .When(x => x.Filter.AgeFrom.HasValue);

        RuleFor(x => x.Filter.AgeTo)
            .GreaterThanOrEqualTo(0)
            .When(x => x.Filter.AgeTo.HasValue);

        RuleFor(x => x.Filter)
            .Must(filter => !filter.AgeFrom.HasValue || !filter.AgeTo.HasValue || filter.AgeFrom.Value <= filter.AgeTo.Value)
            .WithMessage("Минимальный возраст не может быть больше максимального.");
    }
}

internal sealed class GetUnreviewedResultCountQueryValidator : AbstractValidator<GetUnreviewedResultCountQuery>
{
    public GetUnreviewedResultCountQueryValidator()
    {
        RuleFor(x => x.OwnerId).GreaterThan(0);
    }
}

internal sealed class GetSupportNeededResultsQueryValidator : AbstractValidator<GetSupportNeededResultsQuery>
{
    public GetSupportNeededResultsQueryValidator()
    {
        RuleFor(x => x.OwnerId).GreaterThan(0);
    }
}
