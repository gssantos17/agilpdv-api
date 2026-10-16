using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

/// <summary>
/// Controladora responsável pelo gerenciamento de vendas e PDV.
/// </summary>
public class VendasController : ApiController
{
    private readonly IVendaService _vendaService;

    public VendasController(IVendaService vendaService)
    {
        _vendaService = vendaService;
    }

    /// <summary>
    /// Registra e finaliza uma nova venda no sistema.
    /// </summary>
    /// <param name="dto">
    /// Dados da venda contendo caixa, cliente, itens e formas de pagamento.
    /// </param>
    /// <returns>
    /// A venda criada com seus totais e identificador gerado.
    /// </returns>
    [HttpPost]
    [ProducesResponseType(
        typeof(ApiResponse<VendaResponseDto>),
        StatusCodes.Status201Created)]
    [ProducesResponseType(
        typeof(ApiErrorResponse),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ApiErrorResponse),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ApiErrorResponse),
        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Criar(
        [FromBody] CriarVendaDto dto)
    {
        dto.UsuarioId = UsuarioId;

        var vendaCriada =
            await _vendaService.CriarAsync(dto);

        return TratarCriado(
            Result.Success(vendaCriada),
            nameof(ObterPorId),
            new { id = vendaCriada.Id },
            "Venda realizada com sucesso."
        );
    }

    /// <summary>
    /// Obtém os detalhes completos de uma venda pelo seu ID.
    /// </summary>
    /// <param name="id">
    /// Identificador único da venda.
    /// </param>
    /// <returns>
    /// Dados detalhados da venda, incluindo itens e pagamentos.
    /// </returns>
    [HttpGet("{id:long}")]
    [ProducesResponseType(
        typeof(ApiResponse<VendaResponseDto>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ApiErrorResponse),
        StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId(
        [FromRoute] long id)
    {
        var venda =
            await _vendaService.ObterPorIdAsync(id);

        return TratarResultado(
            Result.Success(venda));
    }

    /// <summary>
    /// Obtém todas as vendas vinculadas a um caixa específico.
    /// </summary>
    /// <param name="caixaId">
    /// Identificador único do caixa.
    /// </param>
    /// <returns>
    /// Lista de vendas do caixa informado.
    /// </returns>
    [HttpGet("caixa/{caixaId:long}")]
    [ProducesResponseType(
        typeof(ApiResponse<IEnumerable<VendaResponseDto>>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ApiErrorResponse),
        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObterPorCaixaId(
        [FromRoute] long caixaId)
    {
        var vendas =
            await _vendaService
                .ObterPorCaixaIdAsync(caixaId);

        return TratarResultado(
            Result.Success(vendas));
    }

    /// <summary>
    /// Realiza o cancelamento de uma venda realizada,
    /// estornando estoque e saldos.
    /// </summary>
    /// <param name="id">
    /// Identificador único da venda.
    /// </param>
    [Authorize(Roles = "Administrador")]
    [HttpPost("{id:long}/cancelar")]
    [ProducesResponseType(
        typeof(ApiResponse<string>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ApiErrorResponse),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ApiErrorResponse),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ApiErrorResponse),
        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Cancelar(
        [FromRoute] long id)
    {
        await _vendaService.CancelarAsync(
            id,
            UsuarioId);

        return TratarResultado(
            Result.Success(
                "Venda cancelada com sucesso."));
    }

    /// <summary>
    /// Envia o comprovante de uma venda específica
    /// para a impressora.
    /// </summary>
    /// <param name="id">
    /// Identificador único da venda.
    /// </param>
    /// <param name="impressora">
    /// Caminho da impressora (nome/porta serial)
    /// ou IP (impressora de rede).
    /// </param>
    /// <returns>
    /// Mensagem de sucesso indicando que o comando foi enviado.
    /// </returns>
    [HttpPost("{id:long}/imprimir")]
    [ProducesResponseType(
        typeof(ApiResponse<string>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ApiErrorResponse),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ApiErrorResponse),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ApiErrorResponse),
        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Imprimir(
        [FromRoute] long id,
        [FromQuery] string impressora)
    {
        if (string.IsNullOrWhiteSpace(impressora))
        {
            return BadRequest(
                new
                {
                    Mensagem =
                        "O caminho ou IP da impressora é obrigatório."
                });
        }

        await _vendaService
            .ImprimirComprovanteAsync(
                id,
                impressora);

        return TratarResultado(
            Result.Success(
                "Comprovante enviado para impressão com sucesso."));
    }

    /// <summary>
    /// Gera o comprovante da venda em formato PDF
    /// para download.
    /// </summary>
    /// <param name="id">
    /// Identificador único da venda.
    /// </param>
    /// <returns>
    /// Arquivo PDF contendo o comprovante da venda.
    /// </returns>
    [HttpGet("{id:long}/imprimir/download")]
    [ProducesResponseType(
        StatusCodes.Status200OK,
        Type = typeof(FileContentResult))]
    [ProducesResponseType(
        typeof(ApiErrorResponse),
        StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadComprovante(
        [FromRoute] long id)
    {
        var bytesPdf =
            await _vendaService
                .GerarComprovantePdfAsync(id);

        var nomeArquivo =
            $"comprovante_venda_{id}.pdf";

        return File(
            bytesPdf,
            "application/pdf",
            nomeArquivo);
    }
}