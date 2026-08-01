namespace AgilPdv.Application.DTOs.Usuarios;
using AgilPdv.Domain.Enums;
using System;

public record UsuarioResponseDto(
    long Id,
    string Nome,
    string Login,
    PerfilUsuario Perfil,
    bool Ativo,
    DateTime CriadoEm
);