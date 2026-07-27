using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Categorias;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Platform.Abstractions.Controllers;
using AgilPdv.Platform.Abstractions.Results;
using Mapster;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

/// <summary>
/// Controladora responsável pelas consultas de categorias de produtos.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class CategoriasController : ApiController
{
    private readonly ICategoriaRepository _categoriaRepository;

    public CategoriasController(ICategoriaRepository categoriaRepository)
    {
        _categoriaRepository = categoriaRepository;
    }

    /// <summary>
    /// Obtém todas as categorias cadastradas no sistema.
    /// </summary>
    /// <remarks>
    /// Retorna uma listagem completa contendo as informações das categorias sem filtros ou paginação.
    /// </remarks>
    /// <returns>Uma lista contendo as categorias encontradas.</returns>
    /// <response code="200">Categorias obtidas com sucesso.</response>
    /// <response code="500">Erro interno no servidor ao tentar recuperar as categorias.</response>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<CategoriaResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObterTodas()
    {
        var categorias = await _categoriaRepository.ObterTodasAsync();
        var resposta = categorias.Adapt<IEnumerable<CategoriaResponseDto>>();

        return TratarResultado(Result.Success(resposta), "Categorias obtidas com sucesso.");
    }
}