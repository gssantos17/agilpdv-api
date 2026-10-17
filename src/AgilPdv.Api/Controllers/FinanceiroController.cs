using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Api.Controllers;
using AgilPdv.Api.Extensions;
using AgilPdv.Application.DTOs.Financeiro;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;




[ApiController]
[Route("api/v1/[controller]")]
public class FinanceiroController : ApiController
{
    private readonly IFinanceiroService _financeiroService;

    public FinanceiroController(IFinanceiroService financeiroService)
    {
        _financeiroService = financeiroService;
    }

    #region Contas a Receber






    [Authorize(Roles = "Administrador")]
    [HttpPost("contas-a-receber")]
    [ProducesResponseType(typeof(ApiResponse<ContaReceberResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CriarContaReceber([FromBody] CriarContaReceberDto dto)
    {
        var usuarioId = User.ObterUsuarioId();
        var contaCriada = await _financeiroService.CriarContaReceberAsync(dto, usuarioId);

        return TratarCriado(
            Result.Success(contaCriada),
            nameof(ObterContaReceberPorId),
            new { id = contaCriada.Id },
            "Conta a receber cadastrada com sucesso."
        );
    }




    [HttpGet("contas-a-receber")]
    [ProducesResponseType(typeof(RespostaPaginada<ContaReceberResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterContasReceber([FromQuery] FinanceiroQueryParams queryParams)
    {
        var resultado = await _financeiroService.ObterContasReceberAsync(queryParams);
        return TratarResultadoPaginado(Result.Success(resultado));
    }






    [HttpGet("contas-a-receber/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<ContaReceberResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterContaReceberPorId([FromRoute] long id)
    {
        var conta = await _financeiroService.ObterContaReceberPorIdAsync(id);
        return TratarResultado(Result.Success(conta));
    }






    [HttpGet("contas-a-receber/cliente/{clienteId:long}")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<ContaReceberResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObterContasReceberPorCliente([FromRoute] long clienteId)
    {
        var contas = await _financeiroService.ObterContasReceberPorClienteAsync(clienteId);
        return TratarResultado(Result.Success(contas));
    }







    [HttpPost("contas-a-receber/{id:long}/pagamento")]
    [ProducesResponseType(typeof(ApiResponse<ContaReceberResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RegistrarPagamentoContaReceber([FromRoute] long id, [FromBody] RegistrarPagamentoContaReceberDto dto)
    {
        var usuarioId = User.ObterUsuarioId();
        var contaAtualizada = await _financeiroService.RegistrarPagamentoContaReceberAsync(id, dto, usuarioId);
        return TratarResultado(Result.Success(contaAtualizada));
    }

    [Authorize(Roles = "Administrador")]
    [HttpGet("contas-a-receber/{id:long}/historico")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<MovimentacaoFinanceiraResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterHistoricoContaReceber([FromRoute] long id)
    {
        var historico = await _financeiroService.ObterHistoricoContaReceberAsync(id);
        return TratarResultado(Result.Success(historico));
    }

    #endregion

    #region Contas a Pagar






    [Authorize(Roles = "Administrador")]
    [HttpPost("contas-a-pagar")]
    [ProducesResponseType(typeof(ApiResponse<ContaPagarResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CriarContaPagar([FromBody] CriarContaPagarDto dto)
    {
        var usuarioId = User.ObterUsuarioId();
        var contaCriada = await _financeiroService.CriarContaPagarAsync(dto, usuarioId);

        return TratarCriado(
            Result.Success(contaCriada),
            nameof(ObterContaPagarPorId),
            new { id = contaCriada.Id },
            "Conta a pagar cadastrada com sucesso."
        );
    }




    [Authorize(Roles = "Administrador")]
    [HttpGet("contas-a-pagar")]
    [ProducesResponseType(typeof(RespostaPaginada<ContaPagarResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterContasPagar([FromQuery] FinanceiroQueryParams queryParams)
    {
        var resultado = await _financeiroService.ObterContasPagarAsync(queryParams);
        return TratarResultadoPaginado(Result.Success(resultado));
    }






    [Authorize(Roles = "Administrador")]
    [HttpGet("contas-a-pagar/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<ContaPagarResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterContaPagarPorId([FromRoute] long id)
    {
        var conta = await _financeiroService.ObterContaPagarPorIdAsync(id);
        return TratarResultado(Result.Success(conta));
    }





    [Authorize(Roles = "Administrador")]
    [HttpGet("contas-a-pagar/pendentes")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<ContaPagarResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObterContasPagarPendentes()
    {
        var contas = await _financeiroService.ObterContasPagarPendentesAsync();
        return TratarResultado(Result.Success(contas));
    }







    [Authorize(Roles = "Administrador")]
    [HttpPost("contas-a-pagar/{id:long}/baixar")]
    [ProducesResponseType(typeof(ApiResponse<ContaPagarResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> BaixarContaPagar([FromRoute] long id, [FromBody] BaixarContaPagarDto dto)
    {
        var usuarioId = User.ObterUsuarioId();
        var contaQuitada = await _financeiroService.BaixarContaPagarAsync(id, dto, usuarioId);
        return TratarResultado(Result.Success(contaQuitada));
    }

    [Authorize(Roles = "Administrador")]
    [HttpGet("contas-a-pagar/{id:long}/historico")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<MovimentacaoFinanceiraResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterHistoricoContaPagar([FromRoute] long id)
    {
        var historico = await _financeiroService.ObterHistoricoContaPagarAsync(id);
        return TratarResultado(Result.Success(historico));
    }

    #endregion
}
