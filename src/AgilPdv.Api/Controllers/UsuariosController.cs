using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Usuarios;
using AgilPdv.Application.Interfaces;
using AgilPdv.Api.Controllers;
using AgilPdv.Platform.Abstractions.Errors;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

/// <summary>
/// Controladora responsável pelo gerenciamento de usuários.
/// </summary>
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

    /// <summary>
    /// Lista todos os usuários cadastrados.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<UsuarioResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterTodos()
    {
        var usuarios = await _usuarioService.ObterTodosAsync();
        return TratarResultado(Result.Success(usuarios), "Usuários obtidos com sucesso.");
    }

    /// <summary>
    /// Obtém um usuário pelo seu ID.
    /// </summary>
    /// <param name="id">Identificador único do usuário.</param>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId([FromRoute] long id)
    {
        var usuario = await _usuarioService.ObterPorIdAsync(id);
        return TratarResultado(Result.Success(usuario), "Usuário obtido com sucesso.");
    }

    /// <summary>
    /// Cadastra um novo usuário no sistema.
    /// </summary>
    /// <param name="dto">Dados para criação do usuário.</param>
    /// <returns>O usuário cadastrado com seu identificador gerado.</returns>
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

    /// <summary>
    /// Atualiza os dados de um usuário existente.
    /// </summary>
    /// <param name="id">ID do usuário a ser atualizado.</param>
    /// <param name="dto">Dados atualizados do usuário.</param>
    [HttpPut("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Atualizar([FromRoute] long id, [FromBody] AtualizarUsuarioDto dto)
    {
        await _usuarioService.AtualizarAsync(id, dto);
        return NoContent();
    }

    /// <summary>
    /// Altera a senha de um usuário existente.
    /// </summary>
    /// <param name="id">ID do usuário que terá a senha alterada.</param>
    /// <param name="dto">Dados contendo a nova senha.</param>
    [HttpPatch("{id:long}/senha")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AlterarSenha([FromRoute] long id, [FromBody] AlterarSenhaUsuarioDto dto)
    {
        await _usuarioService.AlterarSenhaAsync(id, dto);
        return NoContent();
    }

    /// <summary>
    /// Altera o status (Ativo/Inativo) de um usuário existente.
    /// </summary>
    /// <param name="id">ID do usuário que terá o status alterado.</param>
    /// <param name="dto">Dados contendo o novo status do usuário.</param>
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