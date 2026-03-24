using FluentValidation;

namespace LastLink.Receivables.Application.Commands.CreateAdvance;

public class CreateAdvanceCommandValidator : AbstractValidator<CreateAdvanceCommand>
{
    public CreateAdvanceCommandValidator()
    {
        RuleFor(x => x.CreatorId)
            .NotEmpty()
            .WithMessage("CreatorId é obrigatório.");

        RuleFor(x => x.Amount)
            .GreaterThanOrEqualTo(100m)
            .WithMessage("O valor mínimo para antecipação é R$ 100,00.");
    }
}
