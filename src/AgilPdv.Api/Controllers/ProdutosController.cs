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

/// <summary>
/// Controladora responsável pelo gerenciamento de produtos.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class ProdutosController : ApiController
{
    private readonly IProdutoService _produtoService;

    public ProdutosController(IProdutoService produtoService)
    {
        _produtoService = produtoService;
    }

    /// <summary>
    /// Cadastra um novo produto no sistema.
    /// </summary>
    /// <param name="dto">Dados para criação do produto.</param>
    /// <returns>O produto cadastrado com seu identificador gerado.</returns>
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

    /// <summary>
    /// Obtém um produto pelo seu ID.
    /// </summary>
    /// <param name="id">Identificador único do produto.</param>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<ProdutoResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId([FromRoute] long id)
    {
        var produto = await _produtoService.ObterPorIdAsync(id);
        return TratarResultado(Result.Success(produto));
    }

    /// <summary>
    /// Obtém um produto pelo seu código de barras.
    /// </summary>
    /// <param name="codigoBarras">Código de barras do produto.</param>
    [HttpGet("codigo-barras/{codigoBarras}")]
    [ProducesResponseType(typeof(ApiResponse<ProdutoResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorCodigoBarras([FromRoute] string codigoBarras)
    {
        var produto = await _produtoService.ObterPorCodigoBarrasAsync(codigoBarras);
        return TratarResultado(Result.Success(produto));
    }

    /// <summary>
    /// Lista todos os produtos de forma paginada com base nos parâmetros informados.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<ProdutoListaResponseDto>),StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterTodos(
        [FromQuery] ProdutoQueryParams queryParams)
    {
        var resultado = await _produtoService.ObterTodosAsync(queryParams);

        return TratarResultado(
            Result.Success(resultado)
        );
    }

    /// <summary>
    /// Busca produtos filtrando pelo nome.
    /// </summary>
    /// <param name="termo">Termo de busca.</param>
    [HttpGet("buscar")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<ProdutoResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> BuscarPorNome([FromQuery] string termo)
    {
        var produtos = await _produtoService.BuscarPorNomeAsync(termo);
        return TratarResultado(Result.Success(produtos));
    }

    /// <summary>
    /// Busca otimizada de produtos para a tela de PDV.
    /// </summary>
    /// <param name="termo">Termo digitado no PDV.</param>
    [HttpGet("pdv")]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<ProdutoPdvDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> BuscarParaPdv([FromQuery] string termo)
    {
        var produtos = await _produtoService.BuscarParaPdvAsync(termo);
        return TratarResultado(Result.Success(produtos));
    }

    /// <summary>
    /// Atualiza os dados de um produto existente.
    /// </summary>
    /// <param name="id">ID do produto a ser atualizado.</param>
    /// <param name="dto">Dados atualizados do produto.</param>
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

    /// <summary>
    /// Altera o status de um produto existente.
    /// </summary>
    /// <param name="id">ID do produto a ter o status alterado.</param>
    /// <param name="dto">Objeto contendo o novo status.</param>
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

    /// <summary>
    /// Registra uma movimentação de entrada de estoque para um produto.
    /// </summary>
    /// <param name="id">Identificador do produto.</param>
    /// <param name="dto">Dados da entrada de estoque.</param>
    /// <returns>O produto atualizado após a movimentação.</returns>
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

    /// <summary>
    /// Registra uma movimentação de saída de estoque para um produto.
    /// </summary>
    /// <param name="id">Identificador do produto.</param>
    /// <param name="dto">Dados da saída de estoque.</param>
    /// <returns>O produto atualizado após a movimentação.</returns>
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