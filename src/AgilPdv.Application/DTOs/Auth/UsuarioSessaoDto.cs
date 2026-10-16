namespace AgilPdv.Application.DTOs.Auth;

public record UsuarioSessaoDto(
    long Id,
    string Nome,
    string Login,
    int Perfil
);
