using AgilPdv.Application.DTOs.RegrasDescontoProduto;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

[Route("api/v1/regras-desconto-produto")]
public sealed class RegrasDescontoProdutoController : ApiController
{
    private readonly IRegraDescontoProdutoService _service;
    public RegrasDescontoProdutoController(IRegraDescontoProdutoService service) => _service = service;

    [HttpGet, Authorize(Roles = "Administrador")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RegraDescontoProdutoResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterTodos() => TratarResultado(Result.Success(await _service.ObterTodosAsync()));

    [HttpGet("ativas")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RegraDescontoProdutoResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterAtivas() => TratarResultado(Result.Success(await _service.ObterAtivosAsync()));

    [HttpPost, Authorize(Roles = "Administrador")]
    [ProducesResponseType(typeof(ApiResponse<RegraDescontoProdutoResponseDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Criar([FromBody] SalvarRegraDescontoProdutoDto dto)
    {
        var regra = await _service.CriarAsync(dto, UsuarioId);
        return TratarCriado(Result.Success(regra), nameof(ObterTodos), new { }, "Promoção cadastrada.");
    }

    [HttpPut("{id:long}"), Authorize(Roles = "Administrador")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Atualizar(long id, [FromBody] SalvarRegraDescontoProdutoDto dto)
    { await _service.AtualizarAsync(id, dto); return NoContent(); }
}
