using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Vendas;

public class CriarPagamentoVendaDto
{
    public FormaPagamento FormaPagamento { get; set; }
    public decimal Valor { get; set; }
}
