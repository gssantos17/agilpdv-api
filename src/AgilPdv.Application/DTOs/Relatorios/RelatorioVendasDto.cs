using System;
using System.Collections.Generic;

namespace AgilPdv.Application.DTOs.Relatorios;

public sealed record RelatorioVendasDto(
    DateTime DataInicio,
    DateTime DataFim,
    ResumoVendasDto Resumo,
    IReadOnlyList<VendaPorFormaPagamentoDto> FormasPagamento,
    IReadOnlyList<ProdutoMaisVendidoDto> ProdutosMaisVendidos,
    IReadOnlyList<VendaPorDiaDto> VendasPorDia);

public sealed record ResumoVendasDto(
    long QuantidadeVendas,
    long QuantidadeCanceladas,
    decimal FaturamentoTotal,
    decimal TicketMedio);

public sealed record VendaPorFormaPagamentoDto(
    short FormaPagamento,
    string Descricao,
    long QuantidadePagamentos,
    decimal ValorTotal);

public sealed record ProdutoMaisVendidoDto(
    long ProdutoId,
    string NomeProduto,
    decimal QuantidadeVendida,
    decimal ValorVendido);

public sealed record VendaPorDiaDto(
    DateTime Data,
    long QuantidadeVendas,
    decimal Faturamento);
