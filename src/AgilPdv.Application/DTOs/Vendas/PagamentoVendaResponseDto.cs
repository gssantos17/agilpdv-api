using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Vendas;

public class PagamentoVendaResponseDto
{
    public long Id { get; set; }
    public FormaPagamento FormaPagamento { get; set; }
    public string CodigoFormaPagamento { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public decimal ValorBase { get; set; }
    public decimal PercentualAcrescimo { get; set; }
    public decimal ValorAcrescimo { get; set; }
}
