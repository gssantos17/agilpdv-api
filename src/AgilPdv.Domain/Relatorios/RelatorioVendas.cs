using System;
using System.Collections.Generic;

namespace AgilPdv.Domain.Relatorios;

public sealed record ResumoVendasRelatorio(
    long QuantidadeVendas,
    long QuantidadeCanceladas,
    decimal FaturamentoTotal,
    decimal TicketMedio);

public sealed record VendaPorFormaPagamentoRelatorio(
    string CodigoFormaPagamento,
    long QuantidadePagamentos,
    decimal ValorTotal);

public sealed record ProdutoMaisVendidoRelatorio(
    long ProdutoId,
    string NomeProduto,
    decimal QuantidadeVendida,
    decimal ValorVendido);

public sealed record VendaPorDiaRelatorio(
    DateTime Data,
    long QuantidadeVendas,
    decimal Faturamento);

public sealed record VendaAnaliticaRelatorio(
    long VendaId,
    long NumeroSequencial,
    DateTime DataHora,
    string NomeOperador,
    string NomeCliente,
    decimal Total,
    short Status,
    string Pagamentos,
    string? EnderecoEntrega = null);

public sealed record DadosRelatorioVendas(
    ResumoVendasRelatorio Resumo,
    IReadOnlyList<VendaPorFormaPagamentoRelatorio> FormasPagamento,
    IReadOnlyList<ProdutoMaisVendidoRelatorio> ProdutosMaisVendidos,
    IReadOnlyList<VendaPorDiaRelatorio> VendasPorDia);
