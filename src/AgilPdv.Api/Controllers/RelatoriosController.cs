using System;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Relatorios;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Paginacao;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

[Authorize(Roles = "Administrador")]
public sealed class RelatoriosController : ApiController
{
    private readonly IRelatorioService _relatorioService;
    private readonly IRelatorioExportacaoService _relatorioExportacaoService;
    private readonly IRelatorioFinanceiroService _relatorioFinanceiroService;
    private readonly IRelatorioFinanceiroExportacaoService _relatorioFinanceiroExportacaoService;

    public RelatoriosController(
        IRelatorioService relatorioService,
        IRelatorioExportacaoService relatorioExportacaoService,
        IRelatorioFinanceiroService relatorioFinanceiroService,
        IRelatorioFinanceiroExportacaoService relatorioFinanceiroExportacaoService)
    {
        _relatorioService = relatorioService;
        _relatorioExportacaoService = relatorioExportacaoService;
        _relatorioFinanceiroService = relatorioFinanceiroService;
        _relatorioFinanceiroExportacaoService = relatorioFinanceiroExportacaoService;
    }

    [HttpGet("vendas")]
    [ProducesResponseType(typeof(ApiResponse<RelatorioVendasDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObterRelatorioVendas(
        [FromQuery] DateOnly dataInicio,
        [FromQuery] DateOnly dataFim)
    {
        var relatorio = await _relatorioService.ObterVendasAsync(dataInicio, dataFim);
        return TratarResultado(Result.Success(relatorio));
    }

    [HttpGet("vendas/analitico")]
    [ProducesResponseType(typeof(RespostaPaginada<VendaAnaliticaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObterVendasAnaliticas(
        [FromQuery] DateOnly dataInicio,
        [FromQuery] DateOnly dataFim,
        [FromQuery] int pagina = 1,
        [FromQuery] int limite = 10)
    {
        var vendas = await _relatorioService.ObterVendasAnaliticasAsync(
            dataInicio,
            dataFim,
            pagina,
            limite);
        return TratarResultadoPaginado(Result.Success(vendas));
    }

    [HttpGet("vendas/excel")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ExportarRelatorioVendasExcel(
        [FromQuery] DateOnly dataInicio,
        [FromQuery] DateOnly dataFim)
    {
        var arquivo = await _relatorioExportacaoService.ExportarVendasExcelAsync(
            dataInicio,
            dataFim);
        var nomeArquivo =
            $"relatorio-vendas-{dataInicio:yyyy-MM-dd}-{dataFim:yyyy-MM-dd}.xlsx";

        return File(
            arquivo,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            nomeArquivo);
    }

    [HttpGet("fluxo-financeiro")]
    [ProducesResponseType(typeof(ApiResponse<RelatorioFluxoFinanceiroDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObterFluxoFinanceiro(
        [FromQuery] DateOnly dataInicio,
        [FromQuery] DateOnly dataFim)
    {
        var relatorio = await _relatorioFinanceiroService.ObterFluxoAsync(dataInicio, dataFim);
        return TratarResultado(Result.Success(relatorio));
    }

    [HttpGet("fluxo-financeiro/movimentacoes")]
    [ProducesResponseType(typeof(RespostaPaginada<MovimentoFluxoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObterMovimentosFluxoFinanceiro(
        [FromQuery] DateOnly dataInicio,
        [FromQuery] DateOnly dataFim,
        [FromQuery] int pagina = 1,
        [FromQuery] int limite = 10)
    {
        var movimentos = await _relatorioFinanceiroService.ObterMovimentosFluxoAsync(
            dataInicio,
            dataFim,
            pagina,
            limite);
        return TratarResultadoPaginado(Result.Success(movimentos));
    }

    [HttpGet("fluxo-financeiro/excel")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportarFluxoFinanceiroExcel(
        [FromQuery] DateOnly dataInicio,
        [FromQuery] DateOnly dataFim)
    {
        var arquivo = await _relatorioFinanceiroExportacaoService.ExportarFluxoExcelAsync(
            dataInicio,
            dataFim);
        return File(
            arquivo,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"relatorio-fluxo-financeiro-{dataInicio:yyyy-MM-dd}-{dataFim:yyyy-MM-dd}.xlsx");
    }

    [HttpGet("contas-financeiras")]
    [ProducesResponseType(typeof(ApiResponse<RelatorioContasFinanceirasDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObterContasFinanceiras(
        [FromQuery] DateOnly dataInicio,
        [FromQuery] DateOnly dataFim,
        [FromQuery] int pagina = 1,
        [FromQuery] int limite = 10)
    {
        var relatorio = await _relatorioFinanceiroService.ObterContasAsync(
            dataInicio,
            dataFim,
            pagina,
            limite);
        return TratarResultado(Result.Success(relatorio));
    }

    [HttpGet("contas-financeiras/excel")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportarContasFinanceirasExcel(
        [FromQuery] DateOnly dataInicio,
        [FromQuery] DateOnly dataFim)
    {
        var arquivo = await _relatorioFinanceiroExportacaoService.ExportarContasExcelAsync(
            dataInicio,
            dataFim);
        return File(
            arquivo,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"relatorio-contas-financeiras-{dataInicio:yyyy-MM-dd}-{dataFim:yyyy-MM-dd}.xlsx");
    }
}
