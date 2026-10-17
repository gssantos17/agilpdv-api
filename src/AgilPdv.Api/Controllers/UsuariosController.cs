using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Api.Controllers;
using AgilPdv.Application.DTOs.Usuarios;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Errors;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;




[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Roles = "Administrador")]
public class UsuariosController : ApiController
{
    private readonly IUsuarioService _usuarioService;

    public UsuariosController(IUsuarioService usuarioService)
    {
        _usuarioService = usuarioService;
    }




    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<UsuarioResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterTodos()
    {
        var usuarios = await _usuarioService.ObterTodosAsync();
        return TratarResultado(Result.Success(usuarios), "Usuários obtidos com sucesso.");
    }





    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId([FromRoute] long id)
    {
        var usuario = await _usuarioService.ObterPorIdAsync(id);
        return TratarResultado(Result.Success(usuario), "Usuário obtido com sucesso.");
    }






    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<UsuarioResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Criar([FromBody] CriarUsuarioDto dto)
    {
        var usuarioCriado = await _usuarioService.CriarAsync(dto);

        return TratarCriado(
            Result.Success(usuarioCriado),
            nameof(ObterPorId),
            new { id = usuarioCriado.Id },
            "Usuário cadastrado com sucesso."
        );
    }






    [HttpPut("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Atualizar([FromRoute] long id, [FromBody] AtualizarUsuarioDto dto)
    {
        await _usuarioService.AtualizarAsync(id, dto);
        return NoContent();
    }






    [HttpPatch("{id:long}/senha")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AlterarSenha([FromRoute] long id, [FromBody] AlterarSenhaUsuarioDto dto)
    {
        await _usuarioService.AlterarSenhaAsync(id, dto);
        return NoContent();
    }






    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AlterarStatus([FromRoute] long id, [FromBody] AlterarStatusUsuarioDto dto)
    {
        await _usuarioService.AlterarStatusAsync(id, dto);
        return NoContent();
    }
}
