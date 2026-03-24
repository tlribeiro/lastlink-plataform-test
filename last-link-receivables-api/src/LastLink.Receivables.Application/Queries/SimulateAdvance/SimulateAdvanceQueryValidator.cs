using FluentValidation;

namespace LastLink.Receivables.Application.Queries.SimulateAdvance;

public class SimulateAdvanceQueryValidator : AbstractValidator<SimulateAdvanceQuery>
{
    public SimulateAdvanceQueryValidator()
    {
        RuleFor(x => x.CreatorId)
            .NotEmpty().WithMessage("CreatorId é obrigatório.");

        RuleFor(x => x.Amount)
            .GreaterThanOrEqualTo(100m).WithMessage("Valor mínimo para antecipação é R$ 100,00.");
    }
}
