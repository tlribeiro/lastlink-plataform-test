using FluentAssertions;
using LastLink.Receivables.Application.Commands.RejectAdvance;

namespace LastLink.Receivables.UnitTests.Validators;

public class RejectAdvanceCommandValidatorTests
{
    private readonly RejectAdvanceCommandValidator _validator = new();

    [Fact]
    public async Task Validate_ComDadosValidos_DevePassar()
    {
        var command = new RejectAdvanceCommand(Guid.NewGuid(), "admin-001", "Documentação insuficiente");
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_SemAdvanceId_DeveFalhar()
    {
        var command = new RejectAdvanceCommand(Guid.Empty, "admin-001", "Motivo");
        var result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "AdvanceId");
    }

    [Fact]
    public async Task Validate_SemAdminUserId_DeveFalhar()
    {
        var command = new RejectAdvanceCommand(Guid.NewGuid(), "", "Motivo");
        var result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "AdminUserId");
    }

    [Fact]
    public async Task Validate_SemMotivo_DeveFalhar()
    {
        var command = new RejectAdvanceCommand(Guid.NewGuid(), "admin-001", "");
        var result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Reason");
    }

    [Fact]
    public async Task Validate_MotivoMuitoLongo_DeveFalhar()
    {
        var command = new RejectAdvanceCommand(Guid.NewGuid(), "admin-001", new string('A', 501));
        var result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Reason" &&
            e.ErrorMessage.Contains("500 caracteres"));
    }
}
