using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Auth;
using Microsoft.AspNetCore.RateLimiting;
using AgilPdv.Application.Interfaces;
using AgilPdv.Api.Controllers;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

/// <summary>
/// Controladora responsável pela autenticação e gestão de sessões dos usuários.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ApiController
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Realiza a autenticação do usuário e gera os tokens de acesso.
    /// </summary>
    /// <param name="dto">Credenciais de acesso do usuário (E-mail e Senha).</param>
    /// <returns>Token de acesso JWT e Refresh Token.</returns>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<TokenResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    [EnableRateLimiting("PoliticaLoginBruteForce")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
    {
        var tokenResponse = await _authService.AutenticarAsync(dto);
        return TratarResultado(Result.Success(tokenResponse));
    }

    /// <summary>
    /// Renova o token de acesso (JWT) expirado utilizando um Refresh Token válido.
    /// </summary>
    /// <param name="dto">Dados para renovação do token.</param>
    /// <returns>Novo token JWT e novo Refresh Token.</returns>
    [AllowAnonymous]
    [HttpPost("refresh-token")]
    [ProducesResponseType(typeof(ApiResponse<TokenResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto dto)
    {
        var tokenResponse = await _authService.RenovarTokenAsync(dto);
        return TratarResultado(Result.Success(tokenResponse));
    }

    /// <summary>
    /// Encerra a sessão do usuário revogando o seu Refresh Token.
    /// </summary>
    /// <param name="dto">Objeto contendo o Refresh Token a ser revogado.</param>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestDto dto)
    {
        await _authService.RevogarTokenAsync(dto.RefreshToken);
        return NoContent();
    }
}