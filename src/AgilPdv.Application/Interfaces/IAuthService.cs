namespace AgilPdv.Application.Interfaces;

using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Auth;

public interface IAuthService
{
    Task<TokenResponseDto> AutenticarAsync(LoginRequestDto dto);
    Task<TokenResponseDto> RenovarTokenAsync(RefreshTokenRequestDto dto);
    Task RevogarTokenAsync(string refreshToken);
}
