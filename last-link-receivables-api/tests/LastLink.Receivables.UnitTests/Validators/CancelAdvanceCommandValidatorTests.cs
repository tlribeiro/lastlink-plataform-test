using FluentAssertions;
using LastLink.Receivables.Application.Commands.CancelAdvance;

namespace LastLink.Receivables.UnitTests.Validators;

public class CancelAdvanceCommandValidatorTests
{
    private readonly CancelAdvanceCommandValidator _validator = new();

    [Fact]
    public async Task Validate_ComDadosValidos_DevePassar()
    {
        var command = new CancelAdvanceCommand(Guid.NewGuid(), "Não quero mais");
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_MotivoVazio_DeveFalhar()
    {
        var command = new CancelAdvanceCommand(Guid.NewGuid(), "");
        var result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Reason" &&
            e.ErrorMessage.Contains("obrigatório"));
    }

    [Fact]
    public async Task Validate_MotivoComMaisDe50Caracteres_DeveFalhar()
    {
        var motivo = new string('A', 51);
        var command = new CancelAdvanceCommand(Guid.NewGuid(), motivo);
        var result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Reason" &&
            e.ErrorMessage.Contains("50 caracteres"));
    }

    [Fact]
    public async Task Validate_MotivoCom50Caracteres_DevePassar()
    {
        var motivo = new string('A', 50);
        var command = new CancelAdvanceCommand(Guid.NewGuid(), motivo);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_AdvanceIdVazio_DeveFalhar()
    {
        var command = new CancelAdvanceCommand(Guid.Empty, "Motivo válido");
        var result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(e =>
            e.PropertyName == "AdvanceId" &&
            e.ErrorMessage.Contains("obrigatório"));
    }
}
