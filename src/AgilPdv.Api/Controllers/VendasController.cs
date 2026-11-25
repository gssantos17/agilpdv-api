using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;




public class VendasController : ApiController
{
    private readonly IVendaService _vendaService;
    private readonly IVendaConsultaService _vendaConsultaService;

    public VendasController(
        IVendaService vendaService,
        IVendaConsultaService vendaConsultaService)
    {
        _vendaService = vendaService;
        _vendaConsultaService = vendaConsultaService;
    }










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
            await _vendaConsultaService.ObterPorIdAsync(id);

        return TratarResultado(
            Result.Success(venda));
    }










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
            await _vendaConsultaService
                .ObterPorCaixaIdAsync(caixaId);

        return TratarResultado(
            Result.Success(vendas));
    }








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
