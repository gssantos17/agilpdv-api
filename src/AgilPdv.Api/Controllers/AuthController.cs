using System;
using System.Security.Claims;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Auth;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace AgilPdv.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ApiController
{
    private readonly IAuthService _authService;
    private readonly IAntiforgery _antiforgery;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public AuthController(
        IAuthService authService,
        IAntiforgery antiforgery,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _authService = authService;
        _antiforgery = antiforgery;
        _configuration = configuration;
        _environment = environment;
    }

    [AllowAnonymous]
    [HttpGet("csrf-token")]
    [ProducesResponseType(typeof(ApiResponse<CsrfTokenResponseDto>), StatusCodes.Status200OK)]
    public IActionResult ObterTokenCsrf()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(ApiResponse<CsrfTokenResponseDto>.Ok(
            new CsrfTokenResponseDto(tokens.RequestToken!)));
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioSessaoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    [EnableRateLimiting("PoliticaLoginBruteForce")]
    public async Task<IActionResult> Entrar([FromBody] LoginRequestDto dto)
    {
        var tokenResponse = await _authService.AutenticarAsync(dto);
        return CriarRespostaDeSessao(tokenResponse);
    }

    [AllowAnonymous]
    [HttpPost("refresh-token")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioSessaoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RenovarToken()
    {
        var refreshToken = Request.Cookies[AuthenticationCookies.RefreshToken];
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return Unauthorized(new ApiErrorResponse(
                StatusCodes.Status401Unauthorized,
                "SESSAO_EXPIRADA",
                "A sessão não possui um refresh token válido.",
                HttpContext.TraceIdentifier));
        }

        try
        {
            var tokenResponse = await _authService.RenovarTokenAsync(
                new RefreshTokenRequestDto(refreshToken));
            return CriarRespostaDeSessao(tokenResponse);
        }
        catch (RegraDeNegocioException)
        {
            LimparCookiesDeAutenticacao();
            throw;
        }
    }

    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Sair()
    {
        var refreshToken = Request.Cookies[AuthenticationCookies.RefreshToken];
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            await _authService.RevogarTokenAsync(refreshToken);
        }

        LimparCookiesDeAutenticacao();
        return NoContent();
    }

    [Authorize]
    [HttpGet("session")]
    [ProducesResponseType(typeof(ApiResponse<UsuarioSessaoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    public IActionResult ObterSessao()
    {
        var id = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var login = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
        var nome = User.FindFirstValue("Nome") ?? login;
        var perfil = Enum.Parse<PerfilUsuario>(
            User.FindFirstValue(ClaimTypes.Role)!);

        return Ok(ApiResponse<UsuarioSessaoDto>.Ok(
            new UsuarioSessaoDto(id, nome, login, (int)perfil)));
    }

    private IActionResult CriarRespostaDeSessao(TokenResponseDto tokens)
    {
        Response.Cookies.Append(
            AuthenticationCookies.AccessToken,
            tokens.AccessToken,
            CriarCookieOptions(
                AuthenticationCookies.AccessTokenPath,
                tokens.Expiracao));

        Response.Cookies.Append(
            AuthenticationCookies.RefreshToken,
            tokens.RefreshToken,
            CriarCookieOptions(
                AuthenticationCookies.RefreshTokenPath,
                tokens.RefreshTokenExpiracao));

        return Ok(ApiResponse<UsuarioSessaoDto>.Ok(tokens.Usuario));
    }

    private CookieOptions CriarCookieOptions(string path, DateTime expiracao)
    {
        var sameSite = Enum.Parse<SameSiteMode>(
            _configuration["Cookies:SameSite"] ?? "Lax",
            ignoreCase: true);

        return new CookieOptions
        {
            HttpOnly = true,
            Secure = _environment.IsProduction() || Request.IsHttps || sameSite == SameSiteMode.None,
            SameSite = sameSite,
            Path = path,
            Expires = new DateTimeOffset(DateTime.SpecifyKind(expiracao, DateTimeKind.Utc)),
            IsEssential = true
        };
    }

    private void LimparCookiesDeAutenticacao()
    {
        Response.Cookies.Delete(
            AuthenticationCookies.AccessToken,
            CriarCookieOptions(AuthenticationCookies.AccessTokenPath, DateTime.UnixEpoch));
        Response.Cookies.Delete(
            AuthenticationCookies.RefreshToken,
            CriarCookieOptions(AuthenticationCookies.RefreshTokenPath, DateTime.UnixEpoch));
    }
}
