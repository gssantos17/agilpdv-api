using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Caixas;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

/// <summary>
/// Controladora responsável pelo gerenciamento e fluxo de caixa.
/// </summary>
public class CaixasController : ApiController
{
    private readonly ICaixaService _caixaService;

    public CaixasController(ICaixaService caixaService)
    {
        _caixaService = caixaService;
    }

    /// <summary>
    /// Realiza a abertura de um novo caixa para o operador.
    /// </summary>
    [HttpPost("abrir")]
    [ProducesResponseType(typeof(ApiResponse<CaixaResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Abrir([FromBody] AbrirCaixaDto dto)
    {
        var caixa = await _caixaService.AbrirCaixaAsync(UsuarioId, dto);
        return TratarCriado(Result.Success(caixa), nameof(ObterPorId), new { id = caixa.Id }, "Caixa aberto com sucesso.");
    }

    /// <summary>
    /// Obtém um caixa pelo seu ID.
    /// </summary>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<CaixaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId([FromRoute] long id)
    {
        var caixa = await _caixaService.ObterPorIdAsync(id);
        return TratarResultado(Result.Success(caixa));
    }

    /// <summary>
    /// Obtém o caixa atualmente aberto para o usuário logado.
    /// </summary>
    [HttpGet("aberto")]
    [ProducesResponseType(typeof(ApiResponse<CaixaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterAberto()
    {
        var caixa = await _caixaService.ObterAbertoPorUsuarioAsync(UsuarioId);
        return TratarResultado(Result.Success(caixa));
    }

    /// <summary>
    /// Realiza o fechamento de um caixa aberto.
    /// </summary>
    [HttpPost("{id:long}/fechar")]
    [ProducesResponseType(typeof(ApiResponse<CaixaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Fechar([FromRoute] long id, [FromBody] FecharCaixaDto dto)
    {
        var caixa = await _caixaService.FecharCaixaAsync(id, dto);
        return TratarResultado(Result.Success(caixa));
    }

    /// <summary>
    /// Obtém o resumo completo de um caixa para conferência antes do fechamento.
    /// </summary>
    [HttpGet("{id:long}/fechamento")]
    [ProducesResponseType(typeof(ApiResponse<ResumoFechamentoCaixaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObterResumoFechamento([FromRoute] long id)
    {
        var resumo = await _caixaService.ObterResumoFechamentoAsync(id);
        return TratarResultado(Result.Success(resumo));
    }

    /// <summary>
    /// Obtém o resumo do caixa aberto do usuário logado para conferência antes do fechamento.
    /// </summary>
    [HttpGet("fechamento")]
    [ProducesResponseType(typeof(ApiResponse<ResumoFechamentoCaixaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObterResumoFechamento()
    {
        var resumo = await _caixaService.ObterResumoFechamentoAsync(UsuarioId);
        return TratarResultado(Result.Success(resumo));
    }

    /// <summary>
    /// Registra uma movimentação no caixa.
    /// </summary>
    [HttpPost("{id:long}/movimentacoes")]
    [ProducesResponseType(typeof(ApiResponse<MovimentacaoCaixaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AdicionarMovimentacao([FromRoute] long id, [FromBody] MovimentarCaixaDto dto)
    {
        var movimentacao = await _caixaService.AdicionarMovimentacaoAsync(id, UsuarioId, dto);
        return TratarResultado(Result.Success(movimentacao));
    }

    /// <summary>
    /// Obtém o histórico de movimentações registradas para um caixa.
    /// </summary>
    [HttpGet("{id:long}/movimentacoes")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<MovimentacaoCaixaResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObterMovimentacoes([FromRoute] long id)
    {
        var movimentacoes = await _caixaService.ObterMovimentacoesPorCaixaIdAsync(id);
        return TratarResultado(Result.Success(movimentacoes));
    }
}