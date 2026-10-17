using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Categorias;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Errors;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class CategoriasController : ApiController
{
    private readonly ICategoriaService _categoriaService;

    public CategoriasController(ICategoriaService categoriaService)
    {
        _categoriaService = categoriaService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<CategoriaResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterTodas()
    {
        var categorias = await _categoriaService.ObterTodasAsync();
        return TratarResultado(Result.Success(categorias), "Categorias obtidas com sucesso.");
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<CategoriaResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId([FromRoute] long id)
    {
        var categoria = await _categoriaService.ObterPorIdAsync(id);
        return TratarResultado(Result.Success(categoria), "Categoria obtida com sucesso.");
    }

    [HttpPost]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(typeof(ApiResponse<CategoriaResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Criar([FromBody] CategoriaRequestDto dto)
    {
        var categoria = await _categoriaService.CriarAsync(dto);
        return TratarCriado(Result.Success(categoria), nameof(ObterPorId), new { id = categoria.Id }, "Categoria cadastrada com sucesso.");
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Atualizar([FromRoute] long id, [FromBody] CategoriaRequestDto dto)
    {
        await _categoriaService.AtualizarAsync(id, dto);
        return NoContent();
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Excluir([FromRoute] long id)
    {
        await _categoriaService.ExcluirAsync(id);
        return NoContent();
    }
}
