using System;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Financeiro;

public class ContaPagarResponseDto
{
    public long Id { get; set; }
    public long? FornecedorId { get; set; }
    public string? NomeFornecedor { get; set; }
    public long? CaixaId { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public StatusContaPagar Status { get; set; }
    public OrigemPagamento? OrigemPagamento { get; set; }
    public DateTime DataVencimento { get; set; }
    public DateTime? DataPagamento { get; set; }
    public DateTime CriadoEm { get; set; }
}
