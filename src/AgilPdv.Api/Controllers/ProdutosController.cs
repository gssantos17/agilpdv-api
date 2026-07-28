using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Produtos;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Controllers;
using AgilPdv.Platform.Abstractions.Results;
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
    /// <response code="201">Produto criado com sucesso.</response>
    /// <response code="400">Dados inválidos fornecidos no corpo da requisição.</response>
    /// <response code="500">Erro interno no servidor ao tentar cadastrar o produto.</response>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ProdutoResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Criar([FromBody] CriarProdutoDto dto)
    {
        var produtoCriado = await _produtoService.CriarAsync(dto);

        // Usa TratarCriado para gerar HTTP 201 Created com codigoStatus 201
        return TratarCriado(
            Result.Success(produtoCriado),
            null!,
            new { id = produtoCriado.Id },
            "Produto cadastrado com sucesso."
        );
    }
}