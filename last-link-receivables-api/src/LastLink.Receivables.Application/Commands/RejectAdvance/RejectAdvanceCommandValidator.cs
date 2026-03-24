using FluentValidation;

namespace LastLink.Receivables.Application.Commands.RejectAdvance;

public class RejectAdvanceCommandValidator : AbstractValidator<RejectAdvanceCommand>
{
    public RejectAdvanceCommandValidator()
    {
        RuleFor(x => x.AdvanceId)
            .NotEmpty()
            .WithMessage("O id da solicitação é obrigatório.");

        RuleFor(x => x.AdminUserId)
            .NotEmpty()
            .WithMessage("O id do administrador é obrigatório.");

        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("O motivo da recusa é obrigatório.")
            .MaximumLength(500)
            .WithMessage("O motivo da recusa deve ter no máximo 500 caracteres.");
    }
}
