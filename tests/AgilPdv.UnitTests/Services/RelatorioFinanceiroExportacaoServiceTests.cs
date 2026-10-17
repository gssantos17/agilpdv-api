using System.IO;
using AgilPdv.Application.DTOs.Relatorios;
using AgilPdv.Application.Interfaces;
using AgilPdv.Application.Services;
using AgilPdv.Platform.Abstractions.Paginacao;
using ClosedXML.Excel;
using FluentAssertions;
using Moq;

namespace AgilPdv.UnitTests.Services;

public class RelatorioFinanceiroExportacaoServiceTests
{
    [Fact]
    public async Task ExportarFluxoExcelAsync_DeveGerarResumoEDetalhamento()
    {
        var serviceMock = new Mock<IRelatorioFinanceiroService>();
        serviceMock
            .Setup(service => service.ObterFluxoAsync(
                new DateOnly(2026, 5, 1),
                new DateOnly(2026, 5, 2)))
            .ReturnsAsync(new RelatorioFluxoFinanceiroDto(
                new DateTime(2026, 5, 1),
                new DateTime(2026, 5, 2),
                new ResumoFluxoFinanceiroDto(500m, 125m, 375m, 3, 1),
                [new FluxoPorDiaDto(new DateTime(2026, 5, 1), 500m, 125m, 375m)],
                [new FluxoPorCategoriaDto("PIX", "Entrada", 3, 500m)]));
        serviceMock
            .Setup(service => service.ObterMovimentosFluxoAsync(
                new DateOnly(2026, 5, 1),
                new DateOnly(2026, 5, 2),
                1,
                100))
            .ReturnsAsync(new ListaPaginada<MovimentoFluxoDto>(
                [
                    new MovimentoFluxoDto(
                        "v-1",
                        new DateTime(2026, 5, 1, 10, 0, 0),
                        "Entrada",
                        "Venda #1",
                        "PIX",
                        "PDV",
                        500m,
                        0m)
                ],
                1,
                1,
                100));
        var sut = new RelatorioFinanceiroExportacaoService(serviceMock.Object);

        var arquivo = await sut.ExportarFluxoExcelAsync(
            new DateOnly(2026, 5, 1),
            new DateOnly(2026, 5, 2));

        using var stream = new MemoryStream(arquivo);
        using var workbook = new XLWorkbook(stream);
        workbook.Worksheets.Select(sheet => sheet.Name)
            .Should()
            .ContainInOrder("Resumo", "Por dia", "Por categoria", "Movimentações");
        workbook.Worksheet("Resumo").Cell(5, 2).GetValue<decimal>().Should().Be(375m);
        workbook.Worksheet("Movimentações").Cell(2, 6).GetValue<decimal>().Should().Be(500m);
    }

    [Fact]
    public async Task ExportarContasExcelAsync_DeveExportarAbaDeContasSemDetalharEventos()
    {
        var serviceMock = new Mock<IRelatorioFinanceiroService>();
        serviceMock
            .Setup(service => service.ObterContasAsync(
                new DateOnly(2026, 5, 1),
                new DateOnly(2026, 5, 31),
                1,
                100))
            .ReturnsAsync(new RelatorioContasFinanceirasDto(
                new DateTime(2026, 5, 1),
                new DateTime(2026, 5, 31),
                new ResumoContasFinanceirasDto(
                    1000m, 200m, 500m, 100m, 800m, 400m, 100m, 50m),
                new PaginacaoContasFinanceirasDto(
                    [
                        new ContaFinanceiraAnaliticaDto(
                            "receber-1",
                            "receber",
                            "Compra fiado",
                            "Cliente Teste",
                            250m,
                            100m,
                            150m,
                            new DateTime(2026, 5, 15),
                            new DateTime(2026, 5, 10),
                            2)
                    ],
                    1,
                    1,
                    100,
                    1,
                    false,
                    false)));
        var sut = new RelatorioFinanceiroExportacaoService(serviceMock.Object);

        var arquivo = await sut.ExportarContasExcelAsync(
            new DateOnly(2026, 5, 1),
            new DateOnly(2026, 5, 31));

        using var stream = new MemoryStream(arquivo);
        using var workbook = new XLWorkbook(stream);
        workbook.Worksheet("Contas").RowsUsed().Should().HaveCount(2);
        workbook.Worksheet("Contas").Cell(2, 1).GetString().Should().Be("A receber");
        workbook.Worksheet("Contas").Cell(2, 6).GetValue<decimal>().Should().Be(100m);
    }
}
