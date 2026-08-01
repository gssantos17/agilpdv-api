using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Clientes;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

/// <summary>
/// Controladora responsável pelo gerenciamento de clientes.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class ClientesController : ApiController
{
    private readonly IClienteService _clienteService;

    public ClientesController(IClienteService clienteService)
    {
        _clienteService = clienteService;
    }

    /// <summary>
    /// Cadastra um novo cliente no sistema.
    /// </summary>
    /// <param name="dto">Dados para criação do cliente.</param>
    /// <returns>O cliente cadastrado com seu identificador gerado.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ClienteResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Criar([FromBody] CriarClienteDto dto)
    {
        var clienteCriado = await _clienteService.CriarAsync(dto);

        return TratarCriado(
            Result.Success(clienteCriado),
            nameof(ObterPorId),
            new { id = clienteCriado.Id },
            "Cliente cadastrado com sucesso."
        );
    }

    /// <summary>
    /// Cadastra um novo cliente de forma simplificada no sistema.
    /// </summary>
    /// <param name="dto">Dados simplificados para criação do cliente.</param>
    /// <returns>O cliente cadastrado com seu identificador gerado.</returns>
    [HttpPost("simplificado")]
    [ProducesResponseType(typeof(ApiResponse<ClienteResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CriarSimplificado([FromBody] CriarClienteSimplificadoDto dto)
    {
        var clienteCriado = await _clienteService.CriarSimplificadoAsync(dto);

        return TratarCriado(
            Result.Success(clienteCriado),
            nameof(ObterPorId),
            new { id = clienteCriado.Id },
            "Cliente cadastrado com sucesso."
        );
    }

    /// <summary>
    /// Obtém um cliente pelo seu ID.
    /// </summary>
    /// <param name="id">Identificador único do cliente.</param>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<ClienteResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId([FromRoute] long id)
    {
        var cliente = await _clienteService.ObterPorIdAsync(id);
        return TratarResultado(Result.Success(cliente));
    }

    /// <summary>
    /// Obtém um cliente pelo seu CPF ou CNPJ.
    /// </summary>
    /// <param name="cpfCnpj">CPF ou CNPJ do cliente.</param>
    [HttpGet("cpf-cnpj/{cpfCnpj}")]
    [ProducesResponseType(typeof(ApiResponse<ClienteResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorCpfCnpj([FromRoute] string cpfCnpj)
    {
        var cliente = await _clienteService.ObterPorCpfCnpjAsync(cpfCnpj);
        return TratarResultado(Result.Success(cliente));
    }

    /// <summary>
    /// Busca clientes filtrando por um termo (nome, apelido, telefone ou CPF/CNPJ).
    /// </summary>
    /// <param name="termo">Termo para busca.</param>
    [HttpGet("buscar")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<ClienteResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> BuscarPorTermo([FromQuery] string termo)
    {
        var clientes = await _clienteService.BuscarPorTermoAsync(termo);
        return TratarResultado(Result.Success(clientes));
    }

    /// <summary>
    /// Atualiza os dados de um cliente existente.
    /// </summary>
    /// <param name="id">ID do cliente a ser atualizado.</param>
    /// <param name="dto">Dados atualizados do cliente.</param>
    [HttpPut("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Atualizar([FromRoute] long id, [FromBody] AtualizarClienteDto dto)
    {
        await _clienteService.AtualizarAsync(id, dto);
        return NoContent();
    }

    /// <summary>
    /// Movimentar o saldo devedor do cliente (débito para compras fiadas ou crédito para pagamentos/abatimentos).
    /// </summary>
    /// <param name="id">Identificador do cliente.</param>
    /// <param name="dto">Valor e tipo da movimentação (Debito = 1, Credito = 2).</param>
    [HttpPost("{id:long}/saldo-devedor/movimentar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MovimentarSaldoDevedor([FromRoute] long id, [FromBody] MovimentarSaldoClienteDto dto)
    {
        await _clienteService.MovimentarSaldoDevedorAsync(id, dto);
        return NoContent();
    }

    /// <summary>
    /// Atualiza o limite de crédito total concedido ao cliente.
    /// </summary>
    /// <param name="id">Identificador do cliente.</param>
    /// <param name="dto">Novo limite de crédito.</param>
    [HttpPatch("{id:long}/limite-credito")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AtualizarLimiteCredito([FromRoute] long id, [FromBody] AtualizarLimiteCreditoDto dto)
    {
        await _clienteService.AtualizarLimiteCreditoAsync(id, dto.NovoLimite);
        return NoContent();
    }
}