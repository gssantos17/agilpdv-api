using System;
using System.Threading.Tasks;
using AgilPdv.Domain.Relatorios;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Domain.Interfaces;

public interface IRelatorioFinanceiroRepository
{
    Task<DadosFluxoFinanceiro> ObterFluxoAsync(
        DateTime inicioUtc,
        DateTime fimUtc,
        DateOnly dataInicio,
        DateOnly dataFim,
        string fusoHorario);

    Task<ListaPaginada<MovimentoFluxoRelatorio>> ObterMovimentosFluxoAsync(
        DateTime inicioUtc,
        DateTime fimUtc,
        string fusoHorario,
        int pagina,
        int limite);

    Task<DadosContasFinanceiras> ObterContasAsync(
        DateTime inicioUtc,
        DateTime fimUtc,
        DateOnly dataInicio,
        DateOnly dataFim,
        DateOnly dataReferencia,
        string fusoHorario,
        int pagina,
        int limite);
}
