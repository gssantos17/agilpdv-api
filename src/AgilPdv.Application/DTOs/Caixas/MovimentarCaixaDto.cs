using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.DTOs.Caixas;

public class MovimentarCaixaDto
{
    public TipoMovimentacaoCaixa Tipo { get; set; }
    public decimal Valor { get; set; }
    public FormaPagamento FormaPagamento { get; set; } = FormaPagamento.Dinheiro;
    public string? Observacao { get; set; }
}
