using System;

namespace AgilPdv.Application.DTOs.Auth;

public record TokenResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime Expiracao,
    DateTime RefreshTokenExpiracao,
    UsuarioSessaoDto Usuario
);
