using System.Threading.Tasks;
using AgilPdv.Application.DTOs.ConfiguracaoRegrasNegocio;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

[Authorize(Roles = "Administrador")]
[Route("api/v1/configuracoes/regras-negocio")]
public sealed class ConfiguracoesRegrasNegocioController : ApiController
{
    private readonly IConfiguracaoRegrasNegocioService _service;
    public ConfiguracoesRegrasNegocioController(IConfiguracaoRegrasNegocioService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<ConfiguracaoRegrasNegocioDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Obter() => TratarResultado(Result.Success(await _service.ObterAsync()));

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<ConfiguracaoRegrasNegocioDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Atualizar([FromBody] AtualizarConfiguracaoRegrasNegocioDto dto) =>
        TratarResultado(Result.Success(await _service.AtualizarAsync(dto)));
}
