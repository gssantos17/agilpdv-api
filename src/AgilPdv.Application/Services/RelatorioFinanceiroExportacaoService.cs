using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Relatorios;
using AgilPdv.Application.Exportacao;
using AgilPdv.Application.Interfaces;

namespace AgilPdv.Application.Services;

public sealed class RelatorioFinanceiroExportacaoService
    : IRelatorioFinanceiroExportacaoService
{
    private const int TamanhoPaginaExportacao = 100;
    private readonly IRelatorioFinanceiroService _relatorioService;

    public RelatorioFinanceiroExportacaoService(
        IRelatorioFinanceiroService relatorioService)
    {
        _relatorioService = relatorioService;
    }

    public async Task<byte[]> ExportarFluxoExcelAsync(
        DateOnly dataInicio,
        DateOnly dataFim)
    {
        var fluxo = await _relatorioService.ObterFluxoAsync(dataInicio, dataFim);
        var movimentos = await ObterTodosMovimentosAsync(dataInicio, dataFim);

        return GeradorPlanilhaExcel.Gerar(
        [
            new AbaExcel(
                "Resumo",
                [
                    new ColunaExcel("Indicador", 28),
                    new ColunaExcel("Valor", 20, "#,##0.00")
                ],
                new IReadOnlyList<object?>[]
                {
                    new object?[] { "Período", $"{dataInicio:dd/MM/yyyy} a {dataFim:dd/MM/yyyy}" },
                    new object?[] { "Total de entradas", fluxo.Resumo.TotalEntradas },
                    new object?[] { "Total de saídas", fluxo.Resumo.TotalSaidas },
                    new object?[] { "Saldo do período", fluxo.Resumo.SaldoPeriodo },
                    new object?[] { "Quantidade de entradas", fluxo.Resumo.QuantidadeEntradas },
                    new object?[] { "Quantidade de saídas", fluxo.Resumo.QuantidadeSaidas }
                }),
            new AbaExcel(
                "Por dia",
                [
                    new ColunaExcel("Data", 16, "dd/mm/yyyy"),
                    new ColunaExcel("Entradas", 20, "#,##0.00"),
                    new ColunaExcel("Saídas", 20, "#,##0.00"),
                    new ColunaExcel("Saldo", 20, "#,##0.00")
                ],
                fluxo.PorDia.Select(item => (IReadOnlyList<object?>)new object?[]
                {
                    item.Data,
                    item.Entradas,
                    item.Saidas,
                    item.Saldo
                }).ToArray()),
            new AbaExcel(
                "Por categoria",
                [
                    new ColunaExcel("Categoria", 32),
                    new ColunaExcel("Tipo", 16),
                    new ColunaExcel("Quantidade", 18, "#,##0"),
                    new ColunaExcel("Valor", 20, "#,##0.00")
                ],
                fluxo.PorCategoria.Select(item => (IReadOnlyList<object?>)new object?[]
                {
                    item.Categoria,
                    item.Tipo,
                    item.Quantidade,
                    item.Valor
                }).ToArray()),
            new AbaExcel(
                "Movimentações",
                [
                    new ColunaExcel("Data e hora", 22, "dd/mm/yyyy hh:mm"),
                    new ColunaExcel("Tipo", 14),
                    new ColunaExcel("Descrição", 48),
                    new ColunaExcel("Categoria", 28),
                    new ColunaExcel("Origem", 20),
                    new ColunaExcel("Entrada", 20, "#,##0.00"),
                    new ColunaExcel("Saída", 20, "#,##0.00")
                ],
                movimentos.Select(item => (IReadOnlyList<object?>)new object?[]
                {
                    item.DataHora,
                    item.Tipo,
                    item.Descricao,
                    item.Categoria,
                    item.Origem,
                    item.Entrada,
                    item.Saida
                }).ToArray())
        ]);
    }

    public async Task<byte[]> ExportarContasExcelAsync(
        DateOnly dataInicio,
        DateOnly dataFim)
    {
        var contas = await ObterTodasContasAsync(dataInicio, dataFim);
        var primeiroRelatorio = await _relatorioService.ObterContasAsync(
            dataInicio,
            dataFim,
            1,
            TamanhoPaginaExportacao);
        var resumo = primeiroRelatorio.Resumo;

        return GeradorPlanilhaExcel.Gerar(
        [
            new AbaExcel(
                "Resumo",
                [
                    new ColunaExcel("Indicador", 32),
                    new ColunaExcel("Valor", 22, "#,##0.00")
                ],
                new IReadOnlyList<object?>[]
                {
                    new object?[] { "Período", $"{dataInicio:dd/MM/yyyy} a {dataFim:dd/MM/yyyy}" },
                    new object?[] { "Contas a receber com vencimento no período", resumo.TotalReceberVencimentos },
                    new object?[] { "Recebido no período", resumo.TotalRecebidoNoPeriodo },
                    new object?[] { "Contas a pagar com vencimento no período", resumo.TotalPagarVencimentos },
                    new object?[] { "Pago no período", resumo.TotalPagoNoPeriodo },
                    new object?[] { "Saldo a receber em aberto", resumo.SaldoReceberAberto },
                    new object?[] { "Saldo a pagar em aberto", resumo.SaldoPagarAberto },
                    new object?[] { "Recebíveis vencidos em aberto", resumo.ReceberVencido },
                    new object?[] { "Pagáveis vencidos em aberto", resumo.PagarVencido }
                }),
            new AbaExcel(
                "Contas",
                [
                    new ColunaExcel("Tipo", 16),
                    new ColunaExcel("Descrição", 38),
                    new ColunaExcel("Cliente / fornecedor", 32),
                    new ColunaExcel("Vencimento", 16, "dd/mm/yyyy"),
                    new ColunaExcel("Valor previsto", 20, "#,##0.00"),
                    new ColunaExcel("Liquidado no período", 24, "#,##0.00"),
                    new ColunaExcel("Saldo em aberto", 20, "#,##0.00"),
                    new ColunaExcel("Status", 16)
                ],
                contas.Select(item => (IReadOnlyList<object?>)new object?[]
                {
                    item.Tipo == "receber" ? "A receber" : "A pagar",
                    item.Descricao,
                    item.NomeRelacionado,
                    item.DataVencimento,
                    item.ValorPrevisto,
                    item.ValorRealizado,
                    item.SaldoAberto,
                    ObterDescricaoStatus(item.Tipo, item.Status)
                }).ToArray())
        ]);
    }

    private async Task<List<MovimentoFluxoDto>> ObterTodosMovimentosAsync(
        DateOnly dataInicio,
        DateOnly dataFim)
    {
        var primeiraPagina = await _relatorioService.ObterMovimentosFluxoAsync(
            dataInicio,
            dataFim,
            1,
            TamanhoPaginaExportacao);
        var todos = primeiraPagina.Itens.ToList();

        for (var pagina = 2; pagina <= primeiraPagina.TotalPaginas; pagina++)
        {
            var resultado = await _relatorioService.ObterMovimentosFluxoAsync(
                dataInicio,
                dataFim,
                pagina,
                TamanhoPaginaExportacao);
            todos.AddRange(resultado.Itens);
        }

        return todos;
    }

    private async Task<List<ContaFinanceiraAnaliticaDto>> ObterTodasContasAsync(
        DateOnly dataInicio,
        DateOnly dataFim)
    {
        var primeiraPagina = await _relatorioService.ObterContasAsync(
            dataInicio,
            dataFim,
            1,
            TamanhoPaginaExportacao);
        var todas = primeiraPagina.Contas.Itens.ToList();

        for (var pagina = 2; pagina <= primeiraPagina.Contas.TotalPaginas; pagina++)
        {
            var resultado = await _relatorioService.ObterContasAsync(
                dataInicio,
                dataFim,
                pagina,
                TamanhoPaginaExportacao);
            todas.AddRange(resultado.Contas.Itens);
        }

        return todas;
    }

    private static string ObterDescricaoStatus(string tipo, short status) =>
        tipo == "receber"
            ? status switch
            {
                1 => "Pendente",
                2 => "Parcial",
                3 => "Quitada",
                4 => "Cancelada",
                _ => "Desconhecido"
            }
            : status switch
            {
                1 => "Pendente",
                2 => "Quitada",
                _ => "Desconhecido"
            };
}
