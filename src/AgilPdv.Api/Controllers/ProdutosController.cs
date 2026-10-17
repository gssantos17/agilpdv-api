using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Estoques;
using AgilPdv.Application.DTOs.Produtos;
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
public class ProdutosController : ApiController
{
    private readonly IProdutoService _produtoService;

    public ProdutosController(IProdutoService produtoService)
    {
        _produtoService = produtoService;
    }






    [Authorize(Roles = "Administrador")]
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ProdutoResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Criar([FromBody] CriarProdutoDto dto)
    {
        var produtoCriado = await _produtoService.CriarAsync(dto);

        return TratarCriado(
            Result.Success(produtoCriado),
            nameof(ObterPorId),
            new { id = produtoCriado.Id },
            "Produto cadastrado com sucesso.");
    }





    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<ProdutoResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId([FromRoute] long id)
    {
        var produto = await _produtoService.ObterPorIdAsync(id);
        return TratarResultado(Result.Success(produto));
    }





    [HttpGet("codigo-barras/{codigoBarras}")]
    [ProducesResponseType(typeof(ApiResponse<ProdutoResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorCodigoBarras([FromRoute] string codigoBarras)
    {
        var produto = await _produtoService.ObterPorCodigoBarrasAsync(codigoBarras);
        return TratarResultado(Result.Success(produto));
    }




    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<ProdutoListaResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterTodos(
        [FromQuery] ProdutoQueryParams queryParams)
    {
        var resultado = await _produtoService.ObterTodosAsync(queryParams);

        return TratarResultado(
            Result.Success(resultado)
        );
    }





    [HttpGet("buscar")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<ProdutoResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> BuscarPorNome([FromQuery] string termo)
    {
        var produtos = await _produtoService.BuscarPorNomeAsync(termo);
        return TratarResultado(Result.Success(produtos));
    }





    [HttpGet("pdv")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<ProdutoPdvDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> BuscarParaPdv([FromQuery] string termo)
    {
        var produtos = await _produtoService.BuscarParaPdvAsync(termo);
        return TratarResultado(Result.Success(produtos));
    }






    [Authorize(Roles = "Administrador")]
    [HttpPut("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Atualizar(
        [FromRoute] long id,
        [FromBody] AtualizarProdutoDto dto)
    {
        await _produtoService.AtualizarAsync(id, dto);
        return NoContent();
    }






    [Authorize(Roles = "Administrador")]
    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AlterarStatus(
        [FromRoute] long id,
        [FromBody] AlterarStatusProdutoDto dto)
    {
        await _produtoService.AlterarStatusAsync(id, dto);
        return NoContent();
    }







    [Authorize(Roles = "Administrador")]
    [HttpPost("{id:long}/estoque/entrada")]
    [ProducesResponseType(typeof(ApiResponse<ProdutoResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegistrarEntradaEstoque(
        [FromRoute] long id,
        [FromBody] EntradaEstoqueDto dto)
    {
        var produtoAtualizado =
            await _produtoService.RegistrarEntradaEstoqueAsync(
                id,
                UsuarioId,
                dto);

        return TratarResultado(Result.Success(produtoAtualizado));
    }







    [Authorize(Roles = "Administrador")]
    [HttpPost("{id:long}/estoque/saida")]
    [ProducesResponseType(typeof(ApiResponse<ProdutoResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RegistrarSaidaEstoque(
        [FromRoute] long id,
        [FromBody] SaidaEstoqueDto dto)
    {
        var produtoAtualizado =
            await _produtoService.RegistrarSaidaEstoqueAsync(
                id,
                UsuarioId,
                dto);

        return TratarResultado(Result.Success(produtoAtualizado));
    }
}
