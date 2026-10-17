using System;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Relatorios;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Application.Interfaces;

public interface IRelatorioFinanceiroService
{
    Task<RelatorioFluxoFinanceiroDto> ObterFluxoAsync(
        DateOnly dataInicio,
        DateOnly dataFim);

    Task<ListaPaginada<MovimentoFluxoDto>> ObterMovimentosFluxoAsync(
        DateOnly dataInicio,
        DateOnly dataFim,
        int pagina,
        int limite);

    Task<RelatorioContasFinanceirasDto> ObterContasAsync(
        DateOnly dataInicio,
        DateOnly dataFim,
        int pagina,
        int limite);
}
