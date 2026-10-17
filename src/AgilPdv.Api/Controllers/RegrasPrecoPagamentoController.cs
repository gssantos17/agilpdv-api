using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.RegrasPrecoPagamento;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

public sealed class RegrasPrecoPagamentoController : ApiController
{
    private readonly IRegraPrecoPagamentoService _service;

    public RegrasPrecoPagamentoController(IRegraPrecoPagamentoService service) => _service = service;

    [HttpGet]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RegraPrecoPagamentoResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterTodos() =>
        TratarResultado(Result.Success(await _service.ObterTodosAsync()));

    [HttpGet("ativas")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<RegraPrecoPagamentoResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterAtivas() =>
        TratarResultado(Result.Success(await _service.ObterAtivosAsync()));

    [HttpGet("{id:long}")]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(typeof(ApiResponse<RegraPrecoPagamentoResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterPorId(long id) =>
        TratarResultado(Result.Success(await _service.ObterPorIdAsync(id)));

    [HttpPost]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(typeof(ApiResponse<RegraPrecoPagamentoResponseDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Criar([FromBody] CriarRegraPrecoPagamentoDto dto)
    {
        var regra = await _service.CriarAsync(dto, UsuarioId);
        return TratarCriado(Result.Success(regra), nameof(ObterPorId), new { id = regra.Id }, "Regra de preço cadastrada.");
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Atualizar(long id, [FromBody] AtualizarRegraPrecoPagamentoDto dto)
    {
        await _service.AtualizarAsync(id, dto);
        return NoContent();
    }
}
