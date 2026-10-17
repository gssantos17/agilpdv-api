using System;

namespace AgilPdv.Application.DTOs.Relatorios;

public sealed record RelatorioContasFinanceirasDto(
    DateTime DataInicio,
    DateTime DataFim,
    ResumoContasFinanceirasDto Resumo,
    PaginacaoContasFinanceirasDto Contas);

public sealed record ResumoContasFinanceirasDto(
    decimal TotalReceberVencimentos,
    decimal TotalRecebidoNoPeriodo,
    decimal TotalPagarVencimentos,
    decimal TotalPagoNoPeriodo,
    decimal SaldoReceberAberto,
    decimal SaldoPagarAberto,
    decimal ReceberVencido,
    decimal PagarVencido);

public sealed record PaginacaoContasFinanceirasDto(
    System.Collections.Generic.IReadOnlyList<ContaFinanceiraAnaliticaDto> Itens,
    int PaginaAtual,
    int TotalPaginas,
    int TamanhoPagina,
    int TotalRegistros,
    bool TemPaginaAnterior,
    bool TemProximaPagina);

public sealed record ContaFinanceiraAnaliticaDto(
    string Id,
    string Tipo,
    string Descricao,
    string NomeRelacionado,
    decimal ValorPrevisto,
    decimal ValorRealizado,
    decimal SaldoAberto,
    DateTime DataVencimento,
    DateTime? DataUltimaMovimentacao,
    short Status);
