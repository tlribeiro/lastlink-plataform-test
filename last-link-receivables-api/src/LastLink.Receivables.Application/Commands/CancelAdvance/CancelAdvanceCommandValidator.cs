using FluentValidation;

namespace LastLink.Receivables.Application.Commands.CancelAdvance;

public class CancelAdvanceCommandValidator : AbstractValidator<CancelAdvanceCommand>
{
    public CancelAdvanceCommandValidator()
    {
        RuleFor(x => x.AdvanceId)
            .NotEmpty()
            .WithMessage("O id da solicitação é obrigatório.");

        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("O motivo do cancelamento é obrigatório.")
            .MaximumLength(50)
            .WithMessage("O motivo do cancelamento deve ter no máximo 50 caracteres.");
    }
}
