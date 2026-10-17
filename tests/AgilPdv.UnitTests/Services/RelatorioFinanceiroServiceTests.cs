using AgilPdv.Application.Services;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.Relatorios;
using FluentAssertions;
using Moq;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.UnitTests.Services;

public class RelatorioFinanceiroServiceTests
{
    private readonly Mock<IRelatorioFinanceiroRepository> _repositoryMock = new();
    private readonly RelatorioFinanceiroService _sut;

    public RelatorioFinanceiroServiceTests()
    {
        _sut = new RelatorioFinanceiroService(_repositoryMock.Object, TimeZoneInfo.Utc);
    }

    [Fact]
    public async Task ObterFluxoAsync_DeveCalcularSaldoDoPeriodo()
    {
        _repositoryMock
            .Setup(repository => repository.ObterFluxoAsync(
                new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 4, 3, 0, 0, 0, DateTimeKind.Utc),
                new DateOnly(2026, 4, 1),
                new DateOnly(2026, 4, 2),
                TimeZoneInfo.Utc.Id))
            .ReturnsAsync(new DadosFluxoFinanceiro(
                new ResumoFluxoFinanceiroRelatorio(500m, 175m, 2, 1),
                [new FluxoPorDiaRelatorio(new DateTime(2026, 4, 1), 500m, 175m)],
                [new FluxoPorCategoriaRelatorio("PIX", "Entrada", 2, 500m)]));

        var resultado = await _sut.ObterFluxoAsync(
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 4, 2));

        resultado.Resumo.SaldoPeriodo.Should().Be(325m);
        resultado.PorDia.Should().ContainSingle()
            .Which.Saldo.Should().Be(325m);
    }

    [Fact]
    public async Task ObterContasAsync_DeveManterMetadadosDePaginacao()
    {
        _repositoryMock
            .Setup(repository => repository.ObterContasAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                new DateOnly(2026, 4, 1),
                new DateOnly(2026, 4, 30),
                It.IsAny<DateOnly>(),
                TimeZoneInfo.Utc.Id,
                2,
                10))
            .ReturnsAsync(new DadosContasFinanceiras(
                new ResumoContasFinanceirasRelatorio(
                    1000m, 300m, 500m, 200m, 700m, 300m, 100m, 50m),
                new ListaPaginada<ContaFinanceiraAnaliticaRelatorio>(
                    [
                        new ContaFinanceiraAnaliticaRelatorio(
                            9,
                            "receber",
                            "Conta cliente",
                            "Cliente A",
                            100m,
                            25m,
                            75m,
                            new DateTime(2026, 4, 10),
                            null,
                            2)
                    ],
                    11,
                    2,
                    10)));

        var resultado = await _sut.ObterContasAsync(
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 4, 30),
            2,
            10);

        resultado.Contas.PaginaAtual.Should().Be(2);
        resultado.Contas.TotalRegistros.Should().Be(11);
        resultado.Contas.Itens.Should().ContainSingle()
            .Which.Id.Should().Be("receber-9");
        resultado.Resumo.TotalRecebidoNoPeriodo.Should().Be(300m);
    }

    [Fact]
    public async Task ObterMovimentosFluxoAsync_QuandoLimiteExcedeMaximo_DeveRejeitarConsulta()
    {
        var acao = () => _sut.ObterMovimentosFluxoAsync(
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 4, 30),
            1,
            101);

        await acao.Should().ThrowAsync<RegraDeNegocioException>();
        _repositoryMock.Verify(
            repository => repository.ObterMovimentosFluxoAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<int>()),
            Times.Never);
    }
}
