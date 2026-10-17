using System;
using System.Collections.Generic;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Domain.Relatorios;

public sealed record ResumoFluxoFinanceiroRelatorio(
    decimal TotalEntradas,
    decimal TotalSaidas,
    long QuantidadeEntradas,
    long QuantidadeSaidas);

public sealed record FluxoPorDiaRelatorio(
    DateTime Data,
    decimal Entradas,
    decimal Saidas);

public sealed record FluxoPorCategoriaRelatorio(
    string Categoria,
    string Tipo,
    long Quantidade,
    decimal Valor);

public sealed record MovimentoFluxoRelatorio(
    string Id,
    DateTime DataHora,
    string Tipo,
    string Descricao,
    string Categoria,
    string Origem,
    decimal Entrada,
    decimal Saida);

public sealed record DadosFluxoFinanceiro(
    ResumoFluxoFinanceiroRelatorio Resumo,
    IReadOnlyList<FluxoPorDiaRelatorio> PorDia,
    IReadOnlyList<FluxoPorCategoriaRelatorio> PorCategoria);

public sealed record ResumoContasFinanceirasRelatorio(
    decimal TotalReceberVencimentos,
    decimal TotalRecebidoNoPeriodo,
    decimal TotalPagarVencimentos,
    decimal TotalPagoNoPeriodo,
    decimal SaldoReceberAberto,
    decimal SaldoPagarAberto,
    decimal ReceberVencido,
    decimal PagarVencido);

public sealed record ContaFinanceiraAnaliticaRelatorio(
    long Id,
    string Tipo,
    string Descricao,
    string NomeRelacionado,
    decimal ValorPrevisto,
    decimal ValorRealizado,
    decimal SaldoAberto,
    DateTime DataVencimento,
    DateTime? DataUltimaMovimentacao,
    short Status);

public sealed record DadosContasFinanceiras(
    ResumoContasFinanceirasRelatorio Resumo,
    ListaPaginada<ContaFinanceiraAnaliticaRelatorio> Contas);
