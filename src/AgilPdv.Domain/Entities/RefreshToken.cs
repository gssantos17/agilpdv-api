namespace AgilPdv.Domain.Entities;

using System;

public class RefreshToken
{
    public long Id { get; set; }
    public long UsuarioId { get; set; }
    public string Token { get; set; } = string.Empty;
    public DateTime DataExpiracao { get; set; }
    public bool Revogado { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    public bool EstaAtivo => !Revogado && DateTime.UtcNow <= DataExpiracao;
}
