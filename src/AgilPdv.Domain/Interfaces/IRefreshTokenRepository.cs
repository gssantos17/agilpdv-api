namespace AgilPdv.Domain.Interfaces;

using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> ObterPorTokenAsync(string token);
    Task CriarAsync(RefreshToken refreshToken);
    Task AtualizarAsync(RefreshToken refreshToken);
}
