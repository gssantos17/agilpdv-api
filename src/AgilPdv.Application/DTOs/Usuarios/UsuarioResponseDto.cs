namespace AgilPdv.Application.DTOs.Usuarios;
using System;
using AgilPdv.Domain.Enums;

public record UsuarioResponseDto(
    long Id,
    string Nome,
    string Login,
    PerfilUsuario Perfil,
    bool Ativo,
    DateTime CriadoEm
);
