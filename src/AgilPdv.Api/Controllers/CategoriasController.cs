using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Api.Controllers;
using AgilPdv.Application.DTOs.Categorias;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Platform.Abstractions.Results;
using Mapster;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;




[ApiController]
[Route("api/v1/[controller]")]
public class CategoriasController : ApiController
{
    private readonly ICategoriaRepository _categoriaRepository;

    public CategoriasController(ICategoriaRepository categoriaRepository)
    {
        _categoriaRepository = categoriaRepository;
    }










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
