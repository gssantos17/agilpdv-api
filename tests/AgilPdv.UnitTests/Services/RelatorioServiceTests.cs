using AgilPdv.Application.Services;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.Relatorios;
using AgilPdv.Platform.Abstractions.Paginacao;
using FluentAssertions;
using Moq;

namespace AgilPdv.UnitTests.Services;

public class RelatorioServiceTests
{
    private readonly Mock<IRelatorioRepository> _relatorioRepositoryMock = new();
    private readonly RelatorioService _sut;

    public RelatorioServiceTests()
    {
        _sut = new RelatorioService(_relatorioRepositoryMock.Object, TimeZoneInfo.Utc);
    }

    [Fact]
    public async Task ObterVendasAsync_QuandoDataFimAnteriorAoInicio_DeveRejeitarPeriodo()
    {
        var acao = () => _sut.ObterVendasAsync(
            new DateOnly(2026, 3, 2),
            new DateOnly(2026, 3, 1));

        await acao.Should().ThrowAsync<RegraDeNegocioException>();
        _relatorioRepositoryMock.Verify(
            repository => repository.ObterVendasAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task ObterVendasAsync_QuandoPeriodoExcedeLimite_DeveRejeitarPeriodo()
    {
        var acao = () => _sut.ObterVendasAsync(
            new DateOnly(2025, 1, 1),
            new DateOnly(2026, 1, 2));

        await acao.Should().ThrowAsync<RegraDeNegocioException>();
        _relatorioRepositoryMock.Verify(
            repository => repository.ObterVendasAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task ObterVendasAsync_QuandoPeriodoValido_DeveUsarFimExclusivoEMapearResultado()
    {
        var inicio = new DateOnly(2026, 3, 1);
        var fim = new DateOnly(2026, 3, 2);
        var dados = new DadosRelatorioVendas(
            new ResumoVendasRelatorio(2, 1, 150m, 75m),
            [new VendaPorFormaPagamentoRelatorio("17", 2, 150m)],
            [],
            []);
        _relatorioRepositoryMock
            .Setup(repository => repository.ObterVendasAsync(
                new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc),
                TimeZoneInfo.Utc.Id))
            .ReturnsAsync(dados);

        var resultado = await _sut.ObterVendasAsync(inicio, fim);

        resultado.Resumo.FaturamentoTotal.Should().Be(150m);
        resultado.FormasPagamento.Should().ContainSingle()
            .Which.Descricao.Should().Be("Pagamento Instantâneo (PIX)");
        _relatorioRepositoryMock.Verify(
            repository => repository.ObterVendasAsync(
                new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc),
                TimeZoneInfo.Utc.Id),
            Times.Once);
    }

    [Fact]
    public async Task ObterVendasAnaliticasAsync_QuandoPeriodoValido_DeveMapearVendasPaginadas()
    {
        var inicio = new DateOnly(2026, 3, 1);
        var fim = new DateOnly(2026, 3, 2);
        _relatorioRepositoryMock
            .Setup(repository => repository.ObterVendasAnaliticasAsync(
                new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc),
                TimeZoneInfo.Utc.Id,
                1,
                10,
                false))
            .ReturnsAsync(new ListaPaginada<VendaAnaliticaRelatorio>(
                [
                    new VendaAnaliticaRelatorio(
                        77,
                        123,
                        new DateTime(2026, 3, 2, 12, 0, 0),
                        "Operador",
                        "Cliente",
                        80m,
                        1,
                        "17:80")
                ],
                24,
                1,
                10));

        var resultado = await _sut.ObterVendasAnaliticasAsync(inicio, fim, 1, 10);

        resultado.TotalRegistros.Should().Be(24);
        resultado.Itens.Should().ContainSingle()
            .Which.Pagamentos.Should().Be("Pagamento Instantâneo (PIX): R$ 80,00");
    }

    [Fact]
    public async Task ObterVendasAnaliticasAsync_QuandoLimiteInvalido_DeveRejeitarConsulta()
    {
        var acao = () => _sut.ObterVendasAnaliticasAsync(
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 2),
            1,
            101);

        await acao.Should().ThrowAsync<RegraDeNegocioException>();
        _relatorioRepositoryMock.Verify(
            repository => repository.ObterVendasAnaliticasAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<bool>()),
            Times.Never);
    }
}
