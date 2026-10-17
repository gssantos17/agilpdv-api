using System;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Relatorios;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.Relatorios;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Application.Services;

public sealed class RelatorioFinanceiroService : IRelatorioFinanceiroService
{
    private const int MaximoDiasRelatorio = 366;
    private const int LimiteMaximo = 100;
    private readonly IRelatorioFinanceiroRepository _repository;
    private readonly TimeZoneInfo _fusoHorario;

    public RelatorioFinanceiroService(
        IRelatorioFinanceiroRepository repository,
        TimeZoneInfo fusoHorario)
    {
        _repository = repository;
        _fusoHorario = fusoHorario;
    }

    public async Task<RelatorioFluxoFinanceiroDto> ObterFluxoAsync(
        DateOnly dataInicio,
        DateOnly dataFim)
    {
        ValidarPeriodo(dataInicio, dataFim);
        var (inicioUtc, fimUtc) = ObterIntervaloUtc(dataInicio, dataFim);
        var dados = await _repository.ObterFluxoAsync(
            inicioUtc,
            fimUtc,
            dataInicio,
            dataFim,
            _fusoHorario.Id);

        return new RelatorioFluxoFinanceiroDto(
            dataInicio.ToDateTime(TimeOnly.MinValue),
            dataFim.ToDateTime(TimeOnly.MinValue),
            new ResumoFluxoFinanceiroDto(
                dados.Resumo.TotalEntradas,
                dados.Resumo.TotalSaidas,
                dados.Resumo.TotalEntradas - dados.Resumo.TotalSaidas,
                dados.Resumo.QuantidadeEntradas,
                dados.Resumo.QuantidadeSaidas),
            dados.PorDia.Select(item => new FluxoPorDiaDto(
                item.Data,
                item.Entradas,
                item.Saidas,
                item.Entradas - item.Saidas)).ToArray(),
            dados.PorCategoria.Select(item => new FluxoPorCategoriaDto(
                item.Categoria,
                item.Tipo,
                item.Quantidade,
                item.Valor)).ToArray());
    }

    public async Task<ListaPaginada<MovimentoFluxoDto>> ObterMovimentosFluxoAsync(
        DateOnly dataInicio,
        DateOnly dataFim,
        int pagina,
        int limite)
    {
        ValidarPeriodo(dataInicio, dataFim);
        ValidarPaginacao(pagina, limite);
        var (inicioUtc, fimUtc) = ObterIntervaloUtc(dataInicio, dataFim);
        var movimentos = await _repository.ObterMovimentosFluxoAsync(
            inicioUtc,
            fimUtc,
            _fusoHorario.Id,
            pagina,
            limite);

        return new ListaPaginada<MovimentoFluxoDto>(
            movimentos.Itens.Select(item => new MovimentoFluxoDto(
                item.Id,
                item.DataHora,
                item.Tipo,
                item.Descricao,
                item.Categoria,
                item.Origem,
                item.Entrada,
                item.Saida)),
            movimentos.TotalRegistros,
            movimentos.PaginaAtual,
            movimentos.TamanhoPagina);
    }

    public async Task<RelatorioContasFinanceirasDto> ObterContasAsync(
        DateOnly dataInicio,
        DateOnly dataFim,
        int pagina,
        int limite)
    {
        ValidarPeriodo(dataInicio, dataFim);
        ValidarPaginacao(pagina, limite);
        var (inicioUtc, fimUtc) = ObterIntervaloUtc(dataInicio, dataFim);
        var dados = await _repository.ObterContasAsync(
            inicioUtc,
            fimUtc,
            dataInicio,
            dataFim,
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _fusoHorario)),
            _fusoHorario.Id,
            pagina,
            limite);

        var contas = new ListaPaginada<ContaFinanceiraAnaliticaDto>(
            dados.Contas.Itens.Select(conta => new ContaFinanceiraAnaliticaDto(
                $"{conta.Tipo}-{conta.Id}",
                conta.Tipo,
                conta.Descricao,
                conta.NomeRelacionado,
                conta.ValorPrevisto,
                conta.ValorRealizado,
                conta.SaldoAberto,
                conta.DataVencimento,
                conta.DataUltimaMovimentacao,
                conta.Status)),
            dados.Contas.TotalRegistros,
            dados.Contas.PaginaAtual,
            dados.Contas.TamanhoPagina);

        return new RelatorioContasFinanceirasDto(
            dataInicio.ToDateTime(TimeOnly.MinValue),
            dataFim.ToDateTime(TimeOnly.MinValue),
            new ResumoContasFinanceirasDto(
                dados.Resumo.TotalReceberVencimentos,
                dados.Resumo.TotalRecebidoNoPeriodo,
                dados.Resumo.TotalPagarVencimentos,
                dados.Resumo.TotalPagoNoPeriodo,
                dados.Resumo.SaldoReceberAberto,
                dados.Resumo.SaldoPagarAberto,
                dados.Resumo.ReceberVencido,
                dados.Resumo.PagarVencido),
            new PaginacaoContasFinanceirasDto(
                contas.Itens.ToArray(),
                contas.PaginaAtual,
                contas.TotalPaginas,
                contas.TamanhoPagina,
                contas.TotalRegistros,
                contas.TemPaginaAnterior,
                contas.TemProximaPagina));
    }

    private static void ValidarPeriodo(DateOnly dataInicio, DateOnly dataFim)
    {
        if (dataFim < dataInicio)
        {
            throw new RegraDeNegocioException(
                "A data final deve ser igual ou posterior à data inicial.");
        }

        if (dataFim == DateOnly.MaxValue)
        {
            throw new RegraDeNegocioException("A data final está fora do intervalo suportado.");
        }

        if (dataFim.DayNumber - dataInicio.DayNumber + 1 > MaximoDiasRelatorio)
        {
            throw new RegraDeNegocioException(
                $"O período do relatório não pode exceder {MaximoDiasRelatorio} dias.");
        }
    }

    private static void ValidarPaginacao(int pagina, int limite)
    {
        if (pagina < 1)
        {
            throw new RegraDeNegocioException("O número da página deve ser maior que zero.");
        }

        if (limite < 1 || limite > LimiteMaximo)
        {
            throw new RegraDeNegocioException(
                $"O limite da página deve estar entre 1 e {LimiteMaximo}.");
        }
    }

    private (DateTime InicioUtc, DateTime FimUtc) ObterIntervaloUtc(
        DateOnly dataInicio,
        DateOnly dataFim)
    {
        var inicioLocal = dataInicio.ToDateTime(TimeOnly.MinValue);
        var fimLocal = dataFim.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return (
            TimeZoneInfo.ConvertTimeToUtc(inicioLocal, _fusoHorario),
            TimeZoneInfo.ConvertTimeToUtc(fimLocal, _fusoHorario));
    }
}
