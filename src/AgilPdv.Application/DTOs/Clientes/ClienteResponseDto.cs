// AgilPdv.Application.DTOs.Clientes/ClienteResponseDto.cs
using System;

namespace AgilPdv.Application.DTOs.Clientes;

public class ClienteResponseDto
{
    public long Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Apelido { get; set; }
    public string? Telefone { get; set; }
    public string? CpfCnpj { get; set; }
    public decimal LimiteCredito { get; set; }
    public decimal SaldoDevedor { get; set; }
    public decimal SaldoDisponivel { get; set; }
    public DateTime CriadoEm { get; set; }
}