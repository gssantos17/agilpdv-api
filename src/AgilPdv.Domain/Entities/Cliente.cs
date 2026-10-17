using System;

namespace AgilPdv.Domain.Entities;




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




    public decimal SaldoDisponivel => Math.Max(0m, LimiteCredito - SaldoDevedor);
}
