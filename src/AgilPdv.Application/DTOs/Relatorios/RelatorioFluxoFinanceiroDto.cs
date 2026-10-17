using System;
using System.Collections.Generic;

namespace AgilPdv.Application.DTOs.Relatorios;

public sealed record RelatorioFluxoFinanceiroDto(
    DateTime DataInicio,
    DateTime DataFim,
    ResumoFluxoFinanceiroDto Resumo,
    IReadOnlyList<FluxoPorDiaDto> PorDia,
    IReadOnlyList<FluxoPorCategoriaDto> PorCategoria);

public sealed record ResumoFluxoFinanceiroDto(
    decimal TotalEntradas,
    decimal TotalSaidas,
    decimal SaldoPeriodo,
    long QuantidadeEntradas,
    long QuantidadeSaidas);

public sealed record FluxoPorDiaDto(
    DateTime Data,
    decimal Entradas,
    decimal Saidas,
    decimal Saldo);

public sealed record FluxoPorCategoriaDto(
    string Categoria,
    string Tipo,
    long Quantidade,
    decimal Valor);

public sealed record MovimentoFluxoDto(
    string Id,
    DateTime DataHora,
    string Tipo,
    string Descricao,
    string Categoria,
    string Origem,
    decimal Entrada,
    decimal Saida);
