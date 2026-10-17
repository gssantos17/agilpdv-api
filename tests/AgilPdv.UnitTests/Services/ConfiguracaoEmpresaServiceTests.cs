using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;
using AgilPdv.Application.Services;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Interfaces;
using FluentAssertions;
using Moq;

namespace AgilPdv.UnitTests.Services;

public class ConfiguracaoEmpresaServiceTests
{
    private readonly Mock<IConfiguracaoEmpresaRepository> _repositoryMock = new();
    private readonly ConfiguracaoEmpresaService _service;

    public ConfiguracaoEmpresaServiceTests()
    {
        _service = new ConfiguracaoEmpresaService(_repositoryMock.Object);
    }

    [Fact]
    public async Task AtualizarAsync_DeveNormalizarTextoEManterLogoAtual()
    {
        var atual = new ConfiguracaoEmpresa
        {
            NomeAplicacao = "Sistema",
            NomeFantasia = "Loja",
            LogoUrl = "/api/v1/configuracoes/empresa/logo/logo.png"
        };
        _repositoryMock.Setup(repository => repository.ObterAsync())
            .ReturnsAsync(atual);
        _repositoryMock.Setup(repository => repository.AtualizarDadosAsync(
                It.IsAny<ConfiguracaoEmpresa>()))
            .Returns(Task.CompletedTask);

        ConfiguracaoEmpresa? persistida = null;
        _repositoryMock
            .Setup(repository => repository.AtualizarDadosAsync(
                It.IsAny<ConfiguracaoEmpresa>()))
            .Callback<ConfiguracaoEmpresa>(valor => persistida = valor)
            .Returns(Task.CompletedTask);
        _repositoryMock.SetupSequence(repository => repository.ObterAsync())
            .ReturnsAsync(atual)
            .ReturnsAsync(atual);

        var resultado = await _service.AtualizarAsync(new AtualizarConfiguracaoEmpresaDto
        {
            NomeAplicacao = "  Caixa Ágil  ",
            RazaoSocial = " Razão Social ",
            NomeFantasia = " Minha Loja ",
            Uf = " sp ",
            MensagemRodape = " Obrigado! "
        });

        persistida.Should().NotBeNull();
        persistida!.NomeAplicacao.Should().Be("Caixa Ágil");
        persistida.Uf.Should().Be("SP");
        persistida.LogoUrl.Should().Be("/api/v1/configuracoes/empresa/logo/logo.png");
        resultado.NomeFantasia.Should().Be("Minha Loja");
    }
}
