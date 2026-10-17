
namespace AgilPdv.Application.DTOs.Usuarios;
using AgilPdv.Domain.Enums;

public record CriarUsuarioDto(
    string Nome,
    string Login,
    string Senha,
    PerfilUsuario Perfil
);
