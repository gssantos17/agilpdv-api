using System;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Financeiro;

public class CriarContaPagarDto
{
    public long? FornecedorId { get; set; }
    public long? CaixaId { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public DateTime DataVencimento { get; set; }
    public OrigemPagamento? OrigemPagamento { get; set; }
}
