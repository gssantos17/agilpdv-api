namespace AgilPdv.Application.DTOs.Usuarios;

public record AlterarSenhaUsuarioDto(
    string SenhaAtual,
    string NovaSenha
);
