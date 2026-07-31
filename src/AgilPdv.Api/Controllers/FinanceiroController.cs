using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Financeiro;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Controllers;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

/// <summary>
/// Controladora responsável pelo gerenciamento de contas a receber e contas a pagar.
/// </summary>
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

    /// <summary>
    /// Cadastra um novo título a receber no sistema.
    /// </summary>
    /// <param name="dto">Dados da conta a receber contendo cliente, valor e vencimento.</param>
    /// <returns>A conta a receber criada com seus detalhes e identificador gerado.</returns>
    [HttpPost("contas-a-receber")]
    [ProducesResponseType(typeof(ApiResponse<ContaReceberResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CriarContaReceber([FromBody] CriarContaReceberDto dto)
    {
        var contaCriada = await _financeiroService.CriarContaReceberAsync(dto);

        return TratarCriado(
            Result.Success(contaCriada),
            nameof(ObterContaReceberPorId),
            new { id = contaCriada.Id },
            "Conta a receber cadastrada com sucesso."
        );
    }

    /// <summary>
    /// Obtém os detalhes de uma conta a receber pelo seu ID.
    /// </summary>
    /// <param name="id">Identificador único da conta a receber.</param>
    /// <returns>Dados detalhados da conta a receber.</returns>
    [HttpGet("contas-a-receber/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<ContaReceberResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterContaReceberPorId([FromRoute] long id)
    {
        var conta = await _financeiroService.ObterContaReceberPorIdAsync(id);
        return TratarResultado(Result.Success(conta));
    }

    /// <summary>
    /// Obtém todas as contas a receber vinculadas a um cliente específico.
    /// </summary>
    /// <param name="clienteId">Identificador único do cliente.</param>
    /// <returns>Lista de contas a receber do cliente informado.</returns>
    [HttpGet("contas-a-receber/cliente/{clienteId:long}")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<ContaReceberResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObterContasReceberPorCliente([FromRoute] long clienteId)
    {
        var contas = await _financeiroService.ObterContasReceberPorClienteAsync(clienteId);
        return TratarResultado(Result.Success(contas));
    }

    /// <summary>
    /// Registra o recebimento parcial ou total de uma conta a receber.
    /// </summary>
    /// <param name="id">Identificador único da conta a receber.</param>
    /// <param name="dto">Dados do valor pago a ser registrado.</param>
    /// <returns>Conta a receber com status e valores atualizados.</returns>
    [HttpPost("contas-a-receber/{id:long}/pagamento")]
    [ProducesResponseType(typeof(ApiResponse<ContaReceberResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RegistrarPagamentoContaReceber([FromRoute] long id, [FromBody] RegistrarPagamentoContaReceberDto dto)
    {
        var contaAtualizada = await _financeiroService.RegistrarPagamentoContaReceberAsync(id, dto);
        return TratarResultado(Result.Success(contaAtualizada));
    }

    #endregion

    #region Contas a Pagar

    /// <summary>
    /// Cadastra uma nova obrigação financeira a pagar.
    /// </summary>
    /// <param name="dto">Dados da conta a pagar contendo valor, fornecedor e vencimento.</param>
    /// <returns>A conta a pagar criada com seu identificador gerado.</returns>
    [HttpPost("contas-a-pagar")]
    [ProducesResponseType(typeof(ApiResponse<ContaPagarResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CriarContaPagar([FromBody] CriarContaPagarDto dto)
    {
        var contaCriada = await _financeiroService.CriarContaPagarAsync(dto);

        return TratarCriado(
            Result.Success(contaCriada),
            nameof(ObterContaPagarPorId),
            new { id = contaCriada.Id },
            "Conta a pagar cadastrada com sucesso."
        );
    }

    /// <summary>
    /// Obtém os detalhes de uma conta a pagar pelo seu ID.
    /// </summary>
    /// <param name="id">Identificador único da conta a pagar.</param>
    /// <returns>Dados detalhados da conta a pagar.</returns>
    [HttpGet("contas-a-pagar/{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<ContaPagarResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterContaPagarPorId([FromRoute] long id)
    {
        var conta = await _financeiroService.ObterContaPagarPorIdAsync(id);
        return TratarResultado(Result.Success(conta));
    }

    /// <summary>
    /// Obtém a lista de todas as contas a pagar pendentes de quitação.
    /// </summary>
    /// <returns>Lista com as contas a pagar em aberto.</returns>
    [HttpGet("contas-a-pagar/pendentes")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<ContaPagarResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObterContasPagarPendentes()
    {
        var contas = await _financeiroService.ObterContasPagarPendentesAsync();
        return TratarResultado(Result.Success(contas));
    }

    /// <summary>
    /// Realiza a quitação (baixa) de uma conta a pagar.
    /// </summary>
    /// <param name="id">Identificador único da conta a pagar.</param>
    /// <param name="dto">Dados do caixa utilizado para a quitação, caso necessário.</param>
    /// <returns>Conta a pagar quitada com status atualizado.</returns>
    [HttpPost("contas-a-pagar/{id:long}/baixar")]
    [ProducesResponseType(typeof(ApiResponse<ContaPagarResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> BaixarContaPagar([FromRoute] long id, [FromBody] BaixarContaPagarDto dto)
    {
        var contaQuitada = await _financeiroService.BaixarContaPagarAsync(id, dto);
        return TratarResultado(Result.Success(contaQuitada));
    }

    #endregion
}