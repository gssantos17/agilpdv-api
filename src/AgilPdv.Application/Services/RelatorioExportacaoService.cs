using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Application.Exportacao;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.Services;

public sealed class RelatorioExportacaoService : IRelatorioExportacaoService
{
    private static readonly CultureInfo CulturaPtBr = CultureInfo.GetCultureInfo("pt-BR");
    private readonly IRelatorioService _relatorioService;

    public RelatorioExportacaoService(IRelatorioService relatorioService)
    {
        _relatorioService = relatorioService;
    }

    public async Task<byte[]> ExportarVendasExcelAsync(
        DateOnly dataInicio,
        DateOnly dataFim)
    {
        var relatorio = await _relatorioService.ObterVendasAsync(dataInicio, dataFim);
        var vendasAnaliticas = await _relatorioService.ObterVendasAnaliticasAsync(
            dataInicio,
            dataFim,
            1,
            100,
            incluirTodas: true);

        return GeradorPlanilhaExcel.Gerar(
        [
            new AbaExcel(
                "Resumo",
                [
                    new ColunaExcel("Indicador", 28),
                    new ColunaExcel("Valor", 24)
                ],
                new IReadOnlyList<object?>[]
                {
                    new object?[] { "Período", $"{FormatarData(relatorio.DataInicio)} a {FormatarData(relatorio.DataFim)}" },
                    new object?[] { "Vendas concluídas", relatorio.Resumo.QuantidadeVendas },
                    new object?[] { "Vendas canceladas", relatorio.Resumo.QuantidadeCanceladas },
                    new object?[] { "Faturamento", relatorio.Resumo.FaturamentoTotal },
                    new object?[] { "Ticket médio", relatorio.Resumo.TicketMedio }
                }),
            new AbaExcel(
                "Pagamentos",
                [
                    new ColunaExcel("Forma de pagamento", 28),
                    new ColunaExcel("Quantidade", 16, "#,##0"),
                    new ColunaExcel("Valor total", 20, "#,##0.00")
                ],
                relatorio.FormasPagamento
                    .Select(forma => (IReadOnlyList<object?>)new object?[]
                    {
                        forma.Descricao,
                        forma.QuantidadePagamentos,
                        forma.ValorTotal
                    })
                    .ToArray()),
            new AbaExcel(
                "Vendas",
                [
                    new ColunaExcel("Número", 14, "#,##0"),
                    new ColunaExcel("Data e hora", 22, "dd/mm/yyyy hh:mm"),
                    new ColunaExcel("Operador", 28),
                    new ColunaExcel("Cliente", 32),
                    new ColunaExcel("Endereço de entrega", 40),
                    new ColunaExcel("Total", 18, "#,##0.00"),
                    new ColunaExcel("Pagamento", 48),
                    new ColunaExcel("Status", 16)
                ],
                vendasAnaliticas.Itens
                    .Select(venda => (IReadOnlyList<object?>)new object?[]
                    {
                        venda.NumeroSequencial,
                        venda.DataHora,
                        venda.NomeOperador,
                        venda.NomeCliente,
                        venda.EnderecoEntrega ?? "Retirada",
                        venda.Total,
                        venda.Pagamentos,
                        venda.Status == (short)StatusVenda.Cancelada ? "Cancelada" : "Concluída"
                    })
                    .ToArray()),
            new AbaExcel(
                "Produtos",
                [
                    new ColunaExcel("Produto", 36),
                    new ColunaExcel("Quantidade vendida", 22, "#,##0.###"),
                    new ColunaExcel("Valor vendido", 20, "#,##0.00")
                ],
                relatorio.ProdutosMaisVendidos
                    .Select(produto => (IReadOnlyList<object?>)new object?[]
                    {
                        produto.NomeProduto,
                        produto.QuantidadeVendida,
                        produto.ValorVendido
                    })
                    .ToArray()),
            new AbaExcel(
                "Vendas por dia",
                [
                    new ColunaExcel("Data", 16, "dd/mm/yyyy"),
                    new ColunaExcel("Quantidade de vendas", 24, "#,##0"),
                    new ColunaExcel("Faturamento", 20, "#,##0.00")
                ],
                relatorio.VendasPorDia
                    .Select(venda => (IReadOnlyList<object?>)new object?[]
                    {
                        venda.Data,
                        venda.QuantidadeVendas,
                        venda.Faturamento
                    })
                    .ToArray())
        ]);
    }

    private static string FormatarData(DateTime data) =>
        data.ToString("dd/MM/yyyy", CulturaPtBr);
}
