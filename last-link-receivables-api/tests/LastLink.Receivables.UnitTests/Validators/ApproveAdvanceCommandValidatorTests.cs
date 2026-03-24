using FluentAssertions;
using LastLink.Receivables.Application.Commands.ApproveAdvance;

namespace LastLink.Receivables.UnitTests.Validators;

public class ApproveAdvanceCommandValidatorTests
{
    private readonly ApproveAdvanceCommandValidator _validator = new();

    [Fact]
    public async Task Validate_ComDadosValidos_DevePassar()
    {
        var command = new ApproveAdvanceCommand(Guid.NewGuid(), "admin-001");
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_SemAdvanceId_DeveFalhar()
    {
        var command = new ApproveAdvanceCommand(Guid.Empty, "admin-001");
        var result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.PropertyName == "AdvanceId");
    }

    [Fact]
    public async Task Validate_SemAdminUserId_DeveFalhar()
    {
        var command = new ApproveAdvanceCommand(Guid.NewGuid(), "");
        var result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.PropertyName == "AdminUserId");
    }
}
