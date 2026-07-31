using System;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Financeiro;

public class ContaReceberResponseDto
{
    public long Id { get; set; }
    public long ClienteId { get; set; }
    public string? NomeCliente { get; set; }
    public long? VendaId { get; set; }
    public string Descricao { get; set; } = string.Empty; // <--- Adicionado
    public decimal ValorTotal { get; set; }
    public decimal ValorPago { get; set; }
    public decimal SaldoDevedor => ValorTotal - ValorPago; // <--- Adicionado (propriedade calculada)
    public StatusContaReceber Status { get; set; }
    public DateTime DataVencimento { get; set; }
    public DateTime? DataQuitacao { get; set; }
    public DateTime CriadoEm { get; set; }
}