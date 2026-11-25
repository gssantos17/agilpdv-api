using System.IO;
using AgilPdv.Application.DTOs.Relatorios;
using AgilPdv.Application.Interfaces;
using AgilPdv.Application.Services;
using AgilPdv.Platform.Abstractions.Paginacao;
using ClosedXML.Excel;
using FluentAssertions;
using Moq;

namespace AgilPdv.UnitTests.Services;

public class RelatorioExportacaoServiceTests
{
    [Fact]
    public async Task ExportarVendasExcelAsync_DeveGerarArquivoComAbasEDados()
    {
        var relatorioServiceMock = new Mock<IRelatorioService>();
        relatorioServiceMock
            .Setup(service => service.ObterVendasAsync(
                new DateOnly(2026, 4, 1),
                new DateOnly(2026, 4, 2)))
            .ReturnsAsync(new RelatorioVendasDto(
                new DateTime(2026, 4, 1),
                new DateTime(2026, 4, 2),
                new ResumoVendasDto(1, 0, 100m, 100m),
                [new VendaPorFormaPagamentoDto(17, "PIX", 1, 100m)],
                [new ProdutoMaisVendidoDto(7, "Café", 2, 100m)],
                [new VendaPorDiaDto(new DateTime(2026, 4, 1), 1, 100m)]));
        relatorioServiceMock
            .Setup(service => service.ObterVendasAnaliticasAsync(
                new DateOnly(2026, 4, 1),
                new DateOnly(2026, 4, 2),
                1,
                100,
                true))
            .ReturnsAsync(new ListaPaginada<VendaAnaliticaDto>(
                [
                    new VendaAnaliticaDto(
                        55,
                        123,
                        new DateTime(2026, 4, 1, 12, 30, 0),
                        "Operador",
                        "Cliente",
                        100m,
                        1,
                        "PIX: R$ 100,00")
                ],
                1,
                1,
                100));
        var sut = new RelatorioExportacaoService(relatorioServiceMock.Object);

        var arquivo = await sut.ExportarVendasExcelAsync(
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 4, 2));

        using var stream = new MemoryStream(arquivo);
        using var workbook = new XLWorkbook(stream);
        workbook.Worksheets.Select(sheet => sheet.Name)
            .Should()
            .ContainInOrder("Resumo", "Pagamentos", "Vendas", "Produtos", "Vendas por dia");
        workbook.Worksheet("Resumo").Cell(5, 2).GetValue<decimal>().Should().Be(100m);
        workbook.Worksheet("Pagamentos").Cell(2, 1).GetString().Should().Be("PIX");
        workbook.Worksheet("Produtos").Cell(2, 1).GetString().Should().Be("Café");
        workbook.Worksheet("Vendas por dia").Cell(2, 3).GetValue<decimal>().Should().Be(100m);
        var vendas = workbook.Worksheet("Vendas");
        vendas.RowsUsed().Should().HaveCount(2);
        vendas.Cell(2, 1).GetValue<long>().Should().Be(123);
        vendas.Cell(2, 6).GetValue<decimal>().Should().Be(100m);
        vendas.Cell(2, 7).GetString().Should().Be("PIX: R$ 100,00");
    }
}
