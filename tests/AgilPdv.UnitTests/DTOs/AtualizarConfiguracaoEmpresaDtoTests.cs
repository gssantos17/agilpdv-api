using System.ComponentModel.DataAnnotations;
using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;

namespace AgilPdv.UnitTests.DTOs;

public class AtualizarConfiguracaoEmpresaDtoTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("contato@empresa.com")]
    [InlineData(" contato@empresa.com ")]
    public void Validar_DeveAceitarEmailOpcionalVazioOuValido(string email)
    {
        var dto = new AtualizarConfiguracaoEmpresaDto { Email = email };
        var resultados = new List<ValidationResult>();

        var valido = Validator.TryValidateObject(
            dto,
            new ValidationContext(dto),
            resultados,
            validateAllProperties: true);

        Assert.True(valido);
    }

    [Fact]
    public void Validar_DeveRejeitarEmailPreenchidoInvalido()
    {
        var dto = new AtualizarConfiguracaoEmpresaDto { Email = "email-invalido" };
        var resultados = new List<ValidationResult>();

        var valido = Validator.TryValidateObject(
            dto,
            new ValidationContext(dto),
            resultados,
            validateAllProperties: true);

        Assert.False(valido);
        Assert.Contains(resultados, resultado =>
            resultado.MemberNames.Contains(nameof(dto.Email)));
    }
}
