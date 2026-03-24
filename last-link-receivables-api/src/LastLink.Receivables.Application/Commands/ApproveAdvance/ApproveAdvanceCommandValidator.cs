using FluentValidation;

namespace LastLink.Receivables.Application.Commands.ApproveAdvance;

public class ApproveAdvanceCommandValidator : AbstractValidator<ApproveAdvanceCommand>
{
    public ApproveAdvanceCommandValidator()
    {
        RuleFor(x => x.AdvanceId)
            .NotEmpty()
            .WithMessage("O id da solicitação é obrigatório.");

        RuleFor(x => x.AdminUserId)
            .NotEmpty()
            .WithMessage("O id do administrador é obrigatório.");
    }
}
