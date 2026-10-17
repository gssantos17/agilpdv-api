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




[ApiController]
[Route("api/v1/[controller]")]
public class ClientesController : ApiController
{
    private readonly IClienteService _clienteService;

    public ClientesController(IClienteService clienteService)
    {
        _clienteService = clienteService;
    }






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





    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<ClienteResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId([FromRoute] long id)
    {
        var cliente = await _clienteService.ObterPorIdAsync(id);
        return TratarResultado(Result.Success(cliente));
    }





    [HttpGet("cpf-cnpj/{cpfCnpj}")]
    [ProducesResponseType(typeof(ApiResponse<ClienteResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorCpfCnpj([FromRoute] string cpfCnpj)
    {
        var cliente = await _clienteService.ObterPorCpfCnpjAsync(cpfCnpj);
        return TratarResultado(Result.Success(cliente));
    }




    [HttpGet]
    [ProducesResponseType(typeof(RespostaPaginada<ClienteResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterTodos([FromQuery] ClienteQueryParams queryParams)
    {
        var resultadoPaginado = await _clienteService.ObterTodosAsync(queryParams);
        return TratarResultadoPaginado(Result.Success(resultadoPaginado));
    }





    [HttpGet("buscar")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<ClienteResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> BuscarPorTermo([FromQuery] string termo)
    {
        var clientes = await _clienteService.BuscarPorTermoAsync(termo);
        return TratarResultado(Result.Success(clientes));
    }




    [Authorize(Roles = "Administrador")]
    [HttpGet("{id:long}/saldo-devedor/historico")]
    [ProducesResponseType(typeof(RespostaPaginada<MovimentacaoSaldoClienteResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterHistoricoSaldo([FromRoute] long id, [FromQuery] int pagina = 1, [FromQuery] int limite = 20)
    {
        var historico = await _clienteService.ObterHistoricoSaldoAsync(id, pagina, limite);
        return TratarResultadoPaginado(Result.Success(historico));
    }




    [Authorize(Roles = "Administrador")]
    [HttpGet("movimentacoes")]
    [ProducesResponseType(typeof(RespostaPaginada<MovimentacaoSaldoClienteResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterMovimentacoes([FromQuery] AgilPdv.Domain.QueryParams.MovimentacaoQueryParams queryParams)
    {
        var resultado = await _clienteService.ObterMovimentacoesAsync(queryParams);
        return TratarResultadoPaginado(Result.Success(resultado));
    }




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
