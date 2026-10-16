using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Clientes;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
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
    /// <param name="dto">Dados para cria��o do cliente.</param>
    /// <returns>O cliente cadastrado com seu identificador gerado.</returns>
    [Authorize(Roles = "Administrador")]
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
    /// <param name="dto">Dados simplificados para cria��o do cliente.</param>
    /// <returns>O cliente cadastrado com seu identificador gerado.</returns>
    [Authorize(Roles = "Administrador")]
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
    /// Obt�m um cliente pelo seu ID.
    /// </summary>
    /// <param name="id">Identificador �nico do cliente.</param>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<ClienteResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId([FromRoute] long id)
    {
        var cliente = await _clienteService.ObterPorIdAsync(id);
        return TratarResultado(Result.Success(cliente));
    }

    /// <summary>
    /// Obt�m um cliente pelo seu CPF ou CNPJ.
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
    /// Lista clientes de forma paginada com base nos parâmetros informados.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(RespostaPaginada<ClienteResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterTodos([FromQuery] ClienteQueryParams queryParams)
    {
        var resultadoPaginado = await _clienteService.ObterTodosAsync(queryParams);
        return TratarResultadoPaginado(Result.Success(resultadoPaginado));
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
    /// Obtém o histórico paginado de movimentações do saldo devedor de um cliente.
    /// </summary>
    [Authorize(Roles = "Administrador")]
    [HttpGet("{id:long}/saldo-devedor/historico")]
    [ProducesResponseType(typeof(RespostaPaginada<MovimentacaoSaldoClienteResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterHistoricoSaldo([FromRoute] long id, [FromQuery] int pagina = 1, [FromQuery] int limite = 20)
    {
        var historico = await _clienteService.ObterHistoricoSaldoAsync(id, pagina, limite);
        return TratarResultadoPaginado(Result.Success(historico));
    }

    /// <summary>
    /// Obtém as movimentações do saldo de clientes com filtros genéricos (usuário, cliente, tipo, período) e paginação.
    /// </summary>
    [Authorize(Roles = "Administrador")]
    [HttpGet("movimentacoes")]
    [ProducesResponseType(typeof(RespostaPaginada<MovimentacaoSaldoClienteResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterMovimentacoes([FromQuery] AgilPdv.Domain.QueryParams.MovimentacaoQueryParams queryParams)
    {
        var resultado = await _clienteService.ObterMovimentacoesAsync(queryParams);
        return TratarResultadoPaginado(Result.Success(resultado));
    }

    /// <summary>
    /// Obtém as movimentações filtradas por usuário (paginação via query string).
    /// </summary>
    [Authorize(Roles = "Administrador")]
    [HttpGet("movimentacoes/usuario/{usuarioId:long}")]
    [ProducesResponseType(typeof(RespostaPaginada<MovimentacaoSaldoClienteResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterMovimentacoesPorUsuario([FromRoute] long usuarioId, [FromQuery] int pagina = 1, [FromQuery] int limite = 20)
    {
        var queryParams = new AgilPdv.Domain.QueryParams.MovimentacaoQueryParams
        {
            UsuarioId = usuarioId,
            Pagina = pagina,
            Limite = limite
        };

        var resultado = await _clienteService.ObterMovimentacoesAsync(queryParams);
        return TratarResultadoPaginado(Result.Success(resultado));
    }

    /// <summary>
    /// Atualiza os dados de um cliente existente.
    /// </summary>
    /// <param name="id">ID do cliente a ser atualizado.</param>
    /// <param name="dto">Dados atualizados do cliente.</param>
    [Authorize(Roles = "Administrador")]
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
    /// Movimentar o saldo devedor do cliente (d�bito para compras fiadas ou cr�dito para pagamentos/abatimentos).
    /// </summary>
    /// <param name="id">Identificador do cliente.</param>
    /// <param name="dto">Valor e tipo da movimenta��o (Debito = 1, Credito = 2).</param>
    [Authorize(Roles = "Administrador")]
    [HttpPost("{id:long}/saldo-devedor/movimentar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MovimentarSaldoDevedor([FromRoute] long id, [FromBody] MovimentarSaldoClienteDto dto)
    {
        await _clienteService.MovimentarSaldoDevedorAsync(id, UsuarioId, dto);
        return NoContent();
    }

    /// <summary>
    /// Atualiza o limite de cr�dito total concedido ao cliente.
    /// </summary>
    /// <param name="id">Identificador do cliente.</param>
    /// <param name="dto">Novo limite de cr�dito.</param>
    [Authorize(Roles = "Administrador")]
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