namespace AgilPdv.Application.Services;

using System;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Auth;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

public class AuthService : IAuthService
{
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly ITokenService _tokenService;

    public AuthService(
        IUsuarioRepository usuarioRepository,
        IRefreshTokenRepository refreshTokenRepository,
        ITokenService tokenService)
    {
        _usuarioRepository = usuarioRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _tokenService = tokenService;
    }

    public async Task<TokenResponseDto> AutenticarAsync(LoginRequestDto dto)
    {
        var usuario = await _usuarioRepository.ObterPorLoginAsync(dto.Login);


        if (usuario == null || !usuario.Ativo)
        {
            throw new RegraDeNegocioException("Login ou senha inválidos.");
        }


        if (!BCrypt.Net.BCrypt.Verify(dto.Senha, usuario.SenhaHash))
        {
            throw new RegraDeNegocioException("Login ou senha inválidos.");
        }


        var accessToken = _tokenService.GerarAccessToken(usuario.Id, usuario.Login, usuario.Nome, usuario.Perfil);
        var refreshTokenValor = _tokenService.GerarRefreshToken();

        var refreshTokenExpiracao = DateTime.UtcNow.AddDays(7);
        var refreshToken = new RefreshToken
        {
            UsuarioId = usuario.Id,
            Token = refreshTokenValor,
            DataExpiracao = refreshTokenExpiracao,
            Revogado = false,
            CriadoEm = DateTime.UtcNow
        };

        await _refreshTokenRepository.CriarAsync(refreshToken);


        var expiracao = DateTime.UtcNow.AddHours(8);

        return new TokenResponseDto(
            accessToken,
            refreshTokenValor,
            expiracao,
            refreshTokenExpiracao,
            new UsuarioSessaoDto(usuario.Id, usuario.Nome, usuario.Login, (int)usuario.Perfil));
    }

    public async Task<TokenResponseDto> RenovarTokenAsync(RefreshTokenRequestDto dto)
    {
        var refreshTokenExistente = await _refreshTokenRepository.ObterPorTokenAsync(dto.RefreshToken);

        if (refreshTokenExistente == null || !refreshTokenExistente.EstaAtivo)
        {
            throw new RegraDeNegocioException("Refresh token inválido ou expirado.");
        }

        var usuario = await _usuarioRepository.ObterPorIdAsync(refreshTokenExistente.UsuarioId);

        if (usuario == null || !usuario.Ativo)
        {
            throw new RegraDeNegocioException("Usuário não encontrado ou inativo.");
        }


        refreshTokenExistente.Revogado = true;
        await _refreshTokenRepository.AtualizarAsync(refreshTokenExistente);


        var novoAccessToken = _tokenService.GerarAccessToken(usuario.Id, usuario.Login, usuario.Nome, usuario.Perfil);
        var novoRefreshTokenValor = _tokenService.GerarRefreshToken();

        var novoRefreshTokenExpiracao = DateTime.UtcNow.AddDays(7);
        var novoRefreshToken = new RefreshToken
        {
            UsuarioId = usuario.Id,
            Token = novoRefreshTokenValor,
            DataExpiracao = novoRefreshTokenExpiracao,
            Revogado = false,
            CriadoEm = DateTime.UtcNow
        };

        await _refreshTokenRepository.CriarAsync(novoRefreshToken);

        var expiracao = DateTime.UtcNow.AddHours(8);

        return new TokenResponseDto(
            novoAccessToken,
            novoRefreshTokenValor,
            expiracao,
            novoRefreshTokenExpiracao,
            new UsuarioSessaoDto(usuario.Id, usuario.Nome, usuario.Login, (int)usuario.Perfil));
    }

    public async Task RevogarTokenAsync(string refreshToken)
    {
        var tokenExistente = await _refreshTokenRepository.ObterPorTokenAsync(refreshToken);

        if (tokenExistente != null && !tokenExistente.Revogado)
        {
            tokenExistente.Revogado = true;
            await _refreshTokenRepository.AtualizarAsync(tokenExistente);
        }
    }
}
