using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Caixas;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Controllers;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

/// <summary>
/// Controladora responsável pelo gerenciamento e fluxo de caixa.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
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
    /// <param name="dto">Dados da abertura do caixa.</param>
    /// <returns>O caixa aberto com seu identificador gerado.</returns>
    [HttpPost("abrir")]
    [ProducesResponseType(typeof(ApiResponse<CaixaResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Abrir([FromBody] AbrirCaixaDto dto)
    {
        long usuarioId = 1; // FIXME: Obter via Claim do token JWT

        var caixaCriado = await _caixaService.AbrirCaixaAsync(usuarioId, dto);

        return TratarCriado(
            Result.Success(caixaCriado),
            nameof(ObterPorId),
            new { id = caixaCriado.Id },
            "Caixa aberto com sucesso."
        );
    }

    /// <summary>
    /// Obtém um caixa pelo seu ID.
    /// </summary>
    /// <param name="id">Identificador único do caixa.</param>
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
        long usuarioId = 1; // FIXME: Obter via Claim do token JWT

        var caixa = await _caixaService.ObterAbertoPorUsuarioAsync(usuarioId);
        return TratarResultado(Result.Success(caixa));
    }

    /// <summary>
    /// Realiza o fechamento de um caixa aberto.
    /// </summary>
    /// <param name="id">Identificador único do caixa.</param>
    /// <param name="dto">Dados do fechamento contendo o valor contado pelo operador.</param>
    /// <returns>O caixa com o status atualizado e o cálculo da diferença.</returns>
    [HttpPost("{id:long}/fechar")]
    [ProducesResponseType(typeof(ApiResponse<CaixaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Fechar([FromRoute] long id, [FromBody] FecharCaixaDto dto)
    {
        var caixaFechado = await _caixaService.FecharCaixaAsync(id, dto);
        return TratarResultado(Result.Success(caixaFechado));
    }

    /// <summary>
    /// Registra uma nova movimentação (sangria ou suprimento) em um caixa aberto.
    /// </summary>
    /// <param name="id">Identificador único do caixa.</param>
    /// <param name="dto">Dados do tipo, valor e observação da movimentação.</param>
    /// <returns>A movimentação registrada com seu identificador gerado.</returns>
    [HttpPost("{id:long}/movimentacoes")]
    [ProducesResponseType(typeof(ApiResponse<MovimentacaoCaixaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AdicionarMovimentacao([FromRoute] long id, [FromBody] MovimentarCaixaDto dto)
    {
        long usuarioId = 1; // FIXME: Obter via Claim do token JWT

        var movimentacao = await _caixaService.AdicionarMovimentacaoAsync(id, usuarioId, dto);
        return TratarResultado(Result.Success(movimentacao));
    }

    /// <summary>
    /// Obtém o histórico de movimentações registradas para um caixa.
    /// </summary>
    /// <param name="id">Identificador único do caixa.</param>
    /// <returns>A lista de movimentações pertencentes ao caixa informado.</returns>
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