using FluentAssertions;
using LastLink.Receivables.Application.Commands.CreateAdvance;

namespace LastLink.Receivables.UnitTests.Validators;

public class CreateAdvanceCommandValidatorTests
{
    private readonly CreateAdvanceCommandValidator _validator = new();

    [Fact]
    public async Task Validate_ComDadosValidos_DevePassar()
    {
        var command = new CreateAdvanceCommand(Guid.NewGuid(), 100m);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_ValorAbaixoDoMinimo_DeveFalhar()
    {
        var command = new CreateAdvanceCommand(Guid.NewGuid(), 99.99m);
        var result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(e =>
            e.PropertyName == "Amount" &&
            e.ErrorMessage.Contains("R$ 100,00"));
    }

    [Fact]
    public async Task Validate_ValorZero_DeveFalhar()
    {
        var command = new CreateAdvanceCommand(Guid.NewGuid(), 0m);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_ValorNegativo_DeveFalhar()
    {
        var command = new CreateAdvanceCommand(Guid.NewGuid(), -500m);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_CreatorIdVazio_DeveFalhar()
    {
        var command = new CreateAdvanceCommand(Guid.Empty, 500m);
        var result = await _validator.ValidateAsync(command);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().ContainSingle(e =>
            e.PropertyName == "CreatorId" &&
            e.ErrorMessage.Contains("obrigatório"));
    }

    [Theory]
    [InlineData(100)]
    [InlineData(100.01)]
    [InlineData(50000)]
    public async Task Validate_ValorIgualOuAcimaDoMinimo_DevePassar(decimal amount)
    {
        var command = new CreateAdvanceCommand(Guid.NewGuid(), amount);
        var result = await _validator.ValidateAsync(command);
        result.IsValid.Should().BeTrue();
    }
}
