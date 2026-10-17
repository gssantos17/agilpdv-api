namespace AgilPdv.Application.DTOs.Usuarios;

using AgilPdv.Domain.Enums;

public record AtualizarUsuarioDto(
    string Nome,
    string Login,
    PerfilUsuario Perfil
);
