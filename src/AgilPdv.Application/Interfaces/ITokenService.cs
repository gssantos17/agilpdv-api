namespace AgilPdv.Application.Interfaces;

using AgilPdv.Domain.Enums;

public interface ITokenService
{
    string GerarAccessToken(long usuarioId, string login, string nome, PerfilUsuario perfil);
    string GerarRefreshToken();
}
