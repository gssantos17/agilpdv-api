using System;

namespace AgilPdv.Domain.Entities;

/// <summary>
/// Representa o cadastro de clientes do sistema.
/// </summary>
public class Cliente
{
    public long Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Apelido { get; set; }
    public string? Telefone { get; set; }
    public string? CpfCnpj { get; set; }
    public decimal LimiteCredito { get; set; }
    public decimal SaldoDevedor { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Propriedade calculada do domínio que indica o limite restante para compras no fiado.
    /// </summary>
    public decimal SaldoDisponivel => LimiteCredito - SaldoDevedor;
}